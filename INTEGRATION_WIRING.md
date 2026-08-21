# 라벨 프로그램 → 새 ERP 배선 패치 (적용 가이드)

> 이 문서의 스니펫을 Visual Studio 에서 적용하고 **빌드하며 확인**하세요. 헤드리스에서 컴파일 검증이 안 되므로,
> 각 지점의 정확한 교체 코드를 제공합니다. 전제: `ErpApiClient.cs`(이미 추가됨) + 새 백엔드(`/produce/label-device/*`) 가동.
> 핵심 원칙: **로컬 MySQL 캐시·인쇄·폼은 유지**, `erp`/`erp2` 접속만 API 호출로 교체. 바코드는 C# 34자리 그대로.

## 0) com_type → company_id (확정)
`ErpApiClient.cs` 의 `CompanyByComType`: **1 = poom, 2 = jusik** (그대로 사용).

---

## 1) 설정 주입 — `Program.cs`
`database_set.xml` 에 `<ErpApi Server="http://<서버IP>:3001" Key="<라벨키>"/>` 추가 후, DatabaseConfig 로드 직후 1줄:
```csharp
// database_set.xml 읽은 뒤(로컬/erp 접속 파싱하던 자리 근처)
ErpApiClient.SetConfig(erpApiServer, erpApiKey); // 두 값은 xml 에서 파싱
```

## 2) 로컬 캐시 스키마 — `mc_ordersub` 에 신규 링크 컬럼 추가
발급 시 새 ERP 로 보낼 **작업지시 신규 id·작업장 id** 를 로컬에 실어두기 위해 컬럼 2개 추가.
로컬 캐시 초기화/동기화 코드가 있는 곳(또는 최초 1회 수동 실행)에서:
```sql
ALTER TABLE mc_ordersub ADD COLUMN raw_meat_record_id INT NULL;
ALTER TABLE mc_ordersub ADD COLUMN new_plant_id INT NULL;
```
> MySQL 8.0.29+ 는 `ADD COLUMN IF NOT EXISTS` 지원. 그 이하는 존재여부 확인 후 실행하거나 1회 수동.

## 3) 작업지시 동기화 — `database.cs CopyOrderData()` 교체
기존 `mc_ordermain`/`mc_ordersub` 를 `erp` 에서 복사하던 부분을, 새 API 로 받아 로컬에 upsert.
`CopyOrderData` 를 아래 형태로 대체(핵심만; 기존 헤더/라인 구조 유지하되 신규 id 저장):
```csharp
public static void SyncOrdersFromErp(string local_conn, string comType, string prodArea)
{
    // prodArea(지점) → branchId 필터가 필요하면 매핑; 없으면 null 로 전체
    var workOrders = ErpApiClient
        .SyncWorkOrdersAsync(comType, DateTime.Now.ToString("yyyy-MM-dd"), null)
        .GetAwaiter().GetResult();

    using (var local = new MySqlConnection(local_conn))
    {
        local.Open();
        // 당일분 초기화(기존 CopyOrderData 와 동일 정책)
        new MySqlCommand("DELETE FROM mc_ordersub WHERE om_code LIKE 'WO-%'", local).ExecuteNonQuery();
        new MySqlCommand("DELETE FROM mc_ordermain WHERE om_code LIKE 'WO-%'", local).ExecuteNonQuery();

        foreach (var w in workOrders)
        {
            // 새 모델은 order:detail 1:1 → 로컬은 헤더 1 + 라인 1 로 매핑. om_code 는 신규 id 기반 합성.
            string omCode = "WO-" + w.RawMeatRecordId;
            // mc_ordermain (헤더) — 필요한 컬럼만; 기존 화면이 읽는 필드에 맞춰 채움
            var m = new MySqlCommand(@"INSERT INTO mc_ordermain
                (om_code, om_odate, co_scode, bu_code, fa_code, om_method, prod_area)
                VALUES (@c, @d, @cs, @bu, @fa, @mm, @pa)", local);
            m.Parameters.AddWithValue("@c", omCode);
            m.Parameters.AddWithValue("@d", (w.ProductionDate ?? "").Replace("-", ""));
            m.Parameters.AddWithValue("@cs", w.BuyerCode ?? ""); // co_scode = 거래처(구매자) 코드 → 바코드 co_code2

            m.Parameters.AddWithValue("@bu", w.SlaughterHouse ?? "");
            m.Parameters.AddWithValue("@fa", (object)w.PlantId ?? DBNull.Value);
            m.Parameters.AddWithValue("@mm", w.WorkMethod ?? "");
            m.Parameters.AddWithValue("@pa", (object)w.BranchId ?? DBNull.Value);
            m.ExecuteNonQuery();

            // mc_ordersub (라인) — ★ raw_meat_record_id / new_plant_id 저장이 핵심
            var s = new MySqlCommand(@"INSERT INTO mc_ordersub
                (om_code, os_no, cc_name, os_age, mm_no, raw_meat_record_id, new_plant_id)
                VALUES (@c, '1', @cc, @age, @mm, @rid, @pid)", local);
            s.Parameters.AddWithValue("@c", omCode);
            s.Parameters.AddWithValue("@cc", w.Grade ?? "");
            s.Parameters.AddWithValue("@age", (object)w.MonthsOfAge ?? "0");
            s.Parameters.AddWithValue("@mm", w.TraceNumber ?? "");
            s.Parameters.AddWithValue("@rid", w.RawMeatRecordId);
            s.Parameters.AddWithValue("@pid", (object)w.PlantId ?? DBNull.Value);
            s.ExecuteNonQuery();
        }
    }
}
```
> ⚠️ 화면(Form1/Form3)이 읽는 mc_ordermain/mc_ordersub 컬럼이 더 있으면 위 INSERT 에 함께 채워야 목록이 정상 표시됩니다.
> 기존 CopyOrderData 의 컬럼 목록을 참고해 필요한 필드를 추가하세요.

## 3b) 제품 마스터 동기화 — `database.cs CopyProductData()` 교체
발급 제품 선택 목록(로컬 `mc_product`)을 새 ERP 에서 받아 적재.
```csharp
var products = ErpApiClient.SyncProductsAsync(comType).GetAwaiter().GetResult();
using (var local = new MySqlConnection(local_conn))
{
    local.Open();
    new MySqlCommand("TRUNCATE mc_product", local).ExecuteNonQuery();
    foreach (var p in products)
    {
        var c = new MySqlCommand(@"INSERT INTO mc_product
            (pro_code, pro_name, cu_code, pro_avgweight) VALUES (@code,@name,@st,@avg)", local);
        c.Parameters.AddWithValue("@code", p.ProductTypeCode);
        c.Parameters.AddWithValue("@name", p.Name);
        c.Parameters.AddWithValue("@st", p.StorageType ?? "");
        c.Parameters.AddWithValue("@avg",
            (p.MinWeightKg.HasValue && p.MaxWeightKg.HasValue)
                ? ((p.MinWeightKg.Value + p.MaxWeightKg.Value) / 2m) : (object)DBNull.Value);
        c.ExecuteNonQuery();
    }
}
```
> 화면(제품 목록)이 읽는 mc_product 컬럼이 더 있으면 위 INSERT 에 함께 채우세요(기존 CopyProductData 컬럼 참고).
> 발급 시 서버가 productCode 로 product_type 을 재조회하므로, 로컬은 **선택 표시용**이면 충분합니다.

## 3c) 거래처·인쇄용 마스터 (결정)
- **거래처 코드(바코드 co_code2)**: 새 ERP 는 별도 거래처 마스터가 없다. 대신 작업지시(`work-orders`)
  응답의 **`BuyerCode`/`BuyerName`(production_order.buyer_code)** 를 사용 → 로컬 `mc_ordermain.co_scode`
  자리에 저장하고, 바코드 조합의 `co_code2` 로 쓴다. (동기화 매핑 3)에 `co_scode=w.BuyerCode` 반영)
  - ⚠️ 현재 시드 데이터는 buyer_code 가 비어있음 — **실제 작업지시(생산 등록)에서 구매자 코드가 채워져야**
    바코드가 정상 34자리가 된다.
- **인쇄용 마스터**(mc_custody/label/packing/meatdivision/productclass, label_setting, 친환경 인증 lb_code):
  새 ERP 에 레거시 대응 필드가 없다 → **로컬 정적 캐시로 유지**(인쇄는 로컬에서 하므로 sync 불필요).
  현재 라벨 PC 에 있는 값을 그대로 두면 된다(변동 드묾). 나중에 새 ERP 로 옮길 필요가 생기면 그때 매핑.

## 4) 데이터 수집 SELECT — `Form1.cs` (~2984, ~3041 두 곳)
발급 직전 로컬에서 부가정보를 읽는 두 SELECT 에 **신규 id/작업장**을 추가로 읽습니다.
`os.cc_name, os.os_age, os.mm_no` 뒤에 `, os.raw_meat_record_id, os.new_plant_id` 추가하고,
reader 블록에 아래 두 줄 추가(메서드 상단에 `int raw_meat_record_id = 0; int new_plant_id = 0;` 선언):
```csharp
raw_meat_record_id = pro_row.IsDBNull(pro_row.GetOrdinal("raw_meat_record_id"))
    ? 0 : pro_row.GetInt32("raw_meat_record_id");
new_plant_id = pro_row.IsDBNull(pro_row.GetOrdinal("new_plant_id"))
    ? 0 : pro_row.GetInt32("new_plant_id");
```

## 5) ★ 발급 write-back — `Form1.cs` 3282~3576 교체 (핵심)
「// 1. A 서버 등록」부터 「// 2. B 서버 등록」 catch 끝(3576)까지 **통째로** 아래로 교체.
바로 위의 `bool erpSuccess/erpSuccess2` 선언(3277~3280)과 아래 「// 3. 로컬 등록」(3578~)은 **그대로 둡니다.**
```csharp
// ── 새 ERP 발급(단일). 레거시 A/B 이중 INSERT 대체. 바코드는 위에서 만든 34자리 그대로 전송 ──
try
{
    var issueResult = ErpApiClient.IssueLabelAsync(new IssueRequest
    {
        ComType            = GlobalVariables.com_type,   // "1"/"2" → poom/jusik
        Barcode            = barcode,                    // 34자리(기존 그대로)
        RawMeatRecordId    = raw_meat_record_id,         // 4)에서 읽은 신규 작업지시 id
        ProductCode        = pro_code,
        WeightKg           = prod_weight,                // 문자/숫자 허용
        ProducedDate       = ToIsoDate(om_date2),        // "yyyy-MM-dd" 로 변환(아래 헬퍼)
        PlantId            = new_plant_id,               // 4)에서 읽은 신규 작업장 id
        ProcessorCompanyId = null,                       // 내부임가공(자매사 가공)이면 그 company_id
        IssuedBy           = GlobalVariables.user_name,
        // ── 발급 시점 스냅샷(레거시 mc_production 값 그대로 전송) ──
        ShelfLifeDays       = int.TryParse(prod_period, out var _p) ? _p : (int?)null,        // prod_period
        ExpirationDate      = ToIsoDate(expiration_date),                                     // prod_expiration_date
        ProductReportCode   = sn_number,                                                      // pro_label_code(품목보고번호)
        ProvisionalUnitCost = decimal.TryParse(prod_punitcost, out var _c) ? _c : (decimal?)null, // 제품마스터 유래 임시원가
        AgeMonths           = int.TryParse(os_age, out var _a) ? _a : (int?)null              // prod_age(월령)
    }).GetAwaiter().GetResult();

    erpSuccess = issueResult != null && issueResult.Success;
    if (!erpSuccess) erpErrorMessage = "issue success=false";
}
catch (Exception ex)
{
    erpSuccess = false;
    erpErrorMessage = ex.ToString();
}
// 단일 서버 — 두 전송 플래그를 같은 값으로(기존 로컬 저장/재전송 로직 그대로 재사용)
erpSuccess2 = erpSuccess;
```
날짜 헬퍼(클래스 아무 곳에 추가). `om_date2` 가 이미 "yyyy-MM-dd" 면 그대로 반환:
```csharp
private static string ToIsoDate(string yyyymmddOrIso)
{
    if (string.IsNullOrWhiteSpace(yyyymmddOrIso)) return yyyymmddOrIso;
    if (yyyymmddOrIso.Contains("-")) return yyyymmddOrIso;           // 이미 ISO
    if (yyyymmddOrIso.Length == 8)                                    // yyyymmdd
        return yyyymmddOrIso.Substring(0,4) + "-" + yyyymmddOrIso.Substring(4,2) + "-" + yyyymmddOrIso.Substring(6,2);
    return yyyymmddOrIso;
}
```
> 이후 「// 3. 로컬 등록」이 `server_transfer_fg = erpSuccess?"Y":"N"`, `..._fg2 = erpSuccess2?"Y":"N"` 로
> 로컬에 남기는 로직은 **변경 없이** 그대로 동작합니다(단일 결과가 두 플래그에 동일 반영).

## 6) 재전송(retry) — `Form1.cs` ~4008 이하
`server_transfer_fg='N'` 인 로컬 미전송분을 다시 밀어주던 코드도 `erp`/`erp2` MySQL INSERT 대신
`ErpApiClient.IssueLabelAsync(...)` 로 교체(바코드가 같으면 서버가 멱등 처리 → 중복 없음).
동일한 IssueRequest 매핑을 재사용하세요. (전송 성공 시 로컬 `server_transfer_fg='Y'` 업데이트 유지)

## 7) 냉동전환/삭제 — 백엔드 완료, C# 교체
장비-공개 엔드포인트가 추가됨(바코드 기준·apiKey·멱등). `ErpApiClient` 에 메서드도 있음.

- **냉동전환** `Form1.cs` ~2670–2801 (erp/erp2 `mc_production` UPDATE + `mc_production_conversion` INSERT 이중):
  로컬 갱신은 유지하고, 서버 반영을 아래 단일 호출로 교체.
  ```csharp
  var r = ErpApiClient.ConvertFrozenAsync(GlobalVariables.com_type, barcode).GetAwaiter().GetResult();
  // r.Success / r.ProductionGroup == "냉동변환"
  ```
- **삭제** `Form1.cs` ~2215–2351 (erp/erp2 `prod_delflag`/`prod_rflag=8` UPDATE + `mc_productiondelete` INSERT 이중):
  로컬 갱신 유지 + 서버 반영을 교체(바코드 멱등이라 재전송 안전).
  ```csharp
  var r = ErpApiClient.DeleteLabelAsync(GlobalVariables.com_type, barcode, deleteReason, GlobalVariables.user_name).GetAwaiter().GetResult();
  // r.Deleted 또는 r.AlreadyDeleted
  ```
> 두 동작 모두 로컬 캐시(인쇄/표시)는 기존대로 두고 **erp/erp2 이중 쓰기만** 위 호출로 교체.

---

## 적용 순서(권장)
1) `ErpApiClient.cs` 빌드 확인 → 2) Program.cs 설정 주입 → 3) 로컬 스키마 컬럼 →
4) 동기화 교체 → 5) 데이터수집 SELECT → 6) 발급 교체 → 빌드 →
7) 현장 테스트(작업지시 동기화 목록 확인 → 라벨 1건 발급 → 새 ERP `production_stock/label` 에 바코드·rawMeatRecordId 확인).

## 확인 필요/유의
- **PlantId 원천**: 동기화 응답의 `PlantId` 를 로컬 `new_plant_id` 로 저장해 발급에 사용(위 3·4·5). 만약 작업지시에 plant 가 비면(null) 발급 400 → 작업지시(생산) 쪽 plant 지정 필요.
- **화면 표시 컬럼**: 3)의 mc_ordermain/ordersub INSERT 는 최소 컬럼만 채웠으니, 기존 목록화면이 쓰는 컬럼을 CopyOrderData 원본과 대조해 보강.
- **om_date2 포맷**: 발급 `ProducedDate` 는 "yyyy-MM-dd" 여야 함(ToIsoDate 로 방어).
