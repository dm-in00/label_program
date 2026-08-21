# 라벨 프로그램 → new_erp 네이티브 전환 (Option 2 배선표)

> 목표: 레거시 `mc_*`(hanwoo) 대신 **`new_erp`(production_* 미러 MySQL)** 로 동작. 인라인 mc_* SQL 을
> `NewErpRepository` 호출로 치환. 새 ERP 와 1:1 이라 필드 매핑이 사라진다.
> 파일: `new_erp_schema.sql`(로컬 DB 생성) · `ErpApiClient.cs`(새 ERP API) · `NewErpRepository.cs`(데이터 계층).

## 0) 준비
1. 라벨 PC 에서 `new_erp_schema.sql` 실행 → 로컬 `new_erp` DB 생성. 인쇄용 레거시 마스터
   (mc_label/label_setting/packing/custody/…)는 같은 DB 에 **그대로 둔다**(인쇄가 참조).
2. `Program.cs`: `ErpApiClient.SetConfig(server, key)` + `new_erp` 접속문자열 준비.
3. `var repo = new NewErpRepository(newErpConnString, GlobalVariables.com_type);`

## 1) 동기화 — `database.cs CopyData()` 전체 대체
```csharp
await repo.SyncMastersAsync();                                       // branch/plant/slaughter_house
await repo.SyncProductsAsync();                                       // product_type
await repo.SyncWorkOrdersAsync(DateTime.Now.ToString("yyyy-MM-dd")); // production_order(_detail)
```
→ `CopyManagerData`(계정)·`CopyCompanyData`(거래처)·`CopyOrderData` 등 erp 복사 로직 **삭제**.

## 2) 발급 — `Form1.cs` ~3283–3576 (mc_production/stock 이중 INSERT) 대체
바코드(34자리)는 기존대로 만들고, 그 아래 이중쓰기+로컬쓰기 블록 전체를:
```csharp
long labelId = await repo.IssueLabelAsync(new IssueRequest {
    ComType = GlobalVariables.com_type, Barcode = barcode,
    RawMeatRecordId = raw_meat_record_id,   // new_erp production_order_detail.id (동기화로 확보)
    ProductCode = pro_code, WeightKg = prod_weight, ProducedDate = ToIsoDate(om_date2),
    PlantId = new_plant_id, ProcessorCompanyId = null, IssuedBy = GlobalVariables.user_name,
    ShelfLifeDays = int.TryParse(prod_period, out var _p) ? _p : (int?)null,
    ExpirationDate = ToIsoDate(expiration_date), ProductReportCode = sn_number,
    ProvisionalUnitCost = decimal.TryParse(prod_punitcost, out var _c) ? _c : (decimal?)null,
    AgeMonths = int.TryParse(os_age, out var _a) ? _a : (int?)null,
});
```
→ 로컬 기록(new_erp)+새 ERP 전송을 repo 가 한 번에. 오프라인이면 pending 저장(자동 재전송).

## 3) 냉동전환 — `Form1.cs` ~2670–2801 대체
```csharp
await repo.ConvertFrozenAsync(barcode);
```

## 4) 삭제 — `Form1.cs` ~2215–2351 대체
```csharp
await repo.DeleteLabelAsync(barcode, deleteReason, GlobalVariables.user_name);
```

## 5) 재전송 — `Form1.cs` ~4008 이하 대체
```csharp
await repo.PushPendingAsync();   // sync_status='pending' 을 새 ERP 로 재전송(바코드 멱등)
```

## 6) 조회(발급 데이터/작업지시/이력) — new_erp 직접 SELECT 로 교체
- Form1 데이터수집(~2984/3041) `mc_ordermain⨝ordersub` → `production_order⨝production_order_detail`(new_erp).
  - `om_code/os_no` → `production_order_detail.id`(단일). `bu_code/fa_code` → `production_order.plant_id` 등.
  - `pro_label_code`(sn_number) 는 새 ERP 엔 없음 → 발급 시 직접 입력/전송(§2 ProductReportCode).
- Form5 생산이력 `mc_production` → `production_stock`(new_erp). 컬럼: prod_barcode→barcode, pro_code→product_code,
  prod_weight→weight, prod_inum→trace_number, prod_delflag→delete_flag.
- Form3 작업지시 목록 → `production_order(_detail)`.

## 7) 인쇄 — `PrintExample.cs`
`mc_production` + 부가 마스터 8테이블 조인 → **`production_stock`(발급값) + 레거시 인쇄 마스터**(그대로) 조인으로 변경.
50필드 매핑: 대부분 production_stock 컬럼 직결(product_name/part_name/grade_label/weight/trace_number/produced_date/
shelf_life_days_snapshot/product_report_code_snapshot/…). 인증/포장/보관 등은 레거시 인쇄 마스터에서.

## 8) 로그인 — 제거
`loginForm`/`user_list` 의 `hanwoo_account_db.manager` 조회 제거. 장비 apiKey 인증이라 로그인 화면 불필요
(작업자명이 필요하면 로컬 설정/선택 UI 로 대체).

---

## 미결(다음 단계)
- **임시원가**: products sync 가 `latest_unit_cost`(원가원장 최신)를 new_erp product_type 에 저장(구현됨).
  발급 시 이 값을 `provisionalUnitCost` 로 보내면 됨. *현재 원가원장이 비어(원가산출 미실행) null — 데이터 생기면 자동.*
- **id 재조정**: 오프라인 발급은 로컬 AUTO_INCREMENT → 전송 후 `erp_*` 에 ERP id 저장(구현됨). 조회 시 로컬 id 사용.

## 적용 순서
0(스키마/설정) → 1(동기화) → 6(조회 교체) → 2(발급) → 3/4/5(전환/삭제/재전송) → 7(인쇄) → 8(로그인 제거) → 빌드/현장.
