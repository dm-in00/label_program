using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Threading.Tasks;

namespace label_program
{
    /// <summary>
    /// 새 ERP(NestJS) 라벨 장비 API 클라이언트.
    /// 레거시 MySQL(erp/erp2) 직접 접속을 대체한다. 로컬 캐시(local)와 인쇄/폼 로직은 그대로 두고,
    /// (1) 작업지시 동기화(SyncWorkOrders)와 (2) 발급 write-back(IssueLabel)만 이 클라이언트로 보낸다.
    ///
    /// 인증: 로그인 없음 — body.apiKey(LABEL_DEVICE_API_KEY) 자체 인증(출고 스캔/PDA 와 동일 패턴).
    /// 바코드: C# 이 만든 34자리를 그대로 전송 → 서버가 verbatim 저장(포맷 통일).
    /// 이중기록 없음: 한 번의 호출로 새 ERP 한 곳에만 기록.
    /// </summary>
    internal static class ErpApiClient
    {
        // ── 설정 (권장: database_set.xml 에 넣고 Program.cs 부팅 때 SetConfig 로 주입) ──
        // 예) <ErpApi Server="http://192.168.0.10:3001" Key="라벨키" />
        private static string BaseUrl = "http://localhost:3001";
        private static string ApiKey = "dev-label-key-change-me";

        public static void SetConfig(string baseUrl, string apiKey)
        {
            if (!string.IsNullOrWhiteSpace(baseUrl)) BaseUrl = baseUrl.TrimEnd('/');
            if (!string.IsNullOrWhiteSpace(apiKey)) ApiKey = apiKey;
        }

        // com_type(1/2) → 새 ERP company_id. 운영 확정(2026-11-17): 1=poom, 2=jusik.
        //   company_id "poom"  = 주식회사법인 품  (com_type 1)
        //   company_id "jusik" = 농업회사법인 품  (com_type 2)
        // 돈/재고 귀속이 여기서 갈린다 — 매핑 변경 시 이 두 줄만 교체.
        private static readonly Dictionary<string, string> CompanyByComType =
            new Dictionary<string, string>
            {
                { "1", "poom" },   // com_type 1
                { "2", "jusik" }   // com_type 2
            };

        public static string ResolveCompanyId(string comType)
        {
            return CompanyByComType.TryGetValue(comType ?? "", out var id) ? id : "poom";
        }

        private static readonly HttpClient Http =
            new HttpClient { Timeout = TimeSpan.FromSeconds(20) };

        private static readonly JsonSerializerOptions JsonOpts = new JsonSerializerOptions
        {
            PropertyNameCaseInsensitive = true,
            DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
            // 서버(NestJS+pg)는 numeric/decimal 컬럼을 JSON 문자열로 반환한다(예: "minWeightKg":"1.000").
            //   이 옵션이 없으면 decimal?/int? 필드 역직렬화가 예외를 던져 제품·작업지시 동기화가 통째로 중단된다.
            NumberHandling = JsonNumberHandling.AllowReadingFromString
        };

        /// <summary>
        /// 작업지시 동기화 — 라벨 PC 로컬 캐시 적재 + 발급에 쓸 신규 id(RawMeatRecordId) 확보.
        /// productionDate: "yyyy-MM-dd"(선택), branchId: 지점 필터(선택, prod_area 매핑).
        /// </summary>
        public static async Task<List<WorkOrderDto>> SyncWorkOrdersAsync(
            string comType, string productionDate = null, int? branchId = null, int limit = 1000)
        {
            var body = new
            {
                apiKey = ApiKey,
                companyId = ResolveCompanyId(comType),
                productionDate,
                branchId,
                limit
            };
            var text = await PostAsync("/produce/label-device/work-orders", body);
            var parsed = JsonSerializer.Deserialize<WorkOrderResponse>(text, JsonOpts);
            return parsed?.WorkOrders ?? new List<WorkOrderDto>();
        }

        /// <summary>
        /// 라벨 발급 — 장비가 만든 34자리 바코드를 그대로 저장. 작업지시(RawMeatRecordId) 링크 필수.
        /// 같은 바코드 재전송 시 서버가 멱등 처리(Deduplicated=true)라 오프라인 재전송이 안전하다.
        /// </summary>
        public static async Task<IssueResultDto> IssueLabelAsync(IssueRequest req)
        {
            if (req.Barcode == null || req.Barcode.Length != 34)
                throw new ArgumentException("barcode must be 34 characters");

            var body = new
            {
                apiKey = ApiKey,
                companyId = ResolveCompanyId(req.ComType),
                barcode = req.Barcode,
                rawMeatRecordId = req.RawMeatRecordId,
                productCode = req.ProductCode,
                weightKg = req.WeightKg,
                producedDate = req.ProducedDate,   // "yyyy-MM-dd"
                plantId = req.PlantId,
                processorCompanyId = req.ProcessorCompanyId, // 내부임가공(자매사 가공) 시만, 아니면 null
                bGradeFlag = req.BGradeFlag,
                byproductFlag = req.ByproductFlag,
                issuedBy = req.IssuedBy,
                // 발급 시점 스냅샷(레거시 mc_production 대응)
                shelfLifeDays = req.ShelfLifeDays,             // prod_period
                expirationDate = req.ExpirationDate,           // prod_expiration_date "yyyy-MM-dd"
                productReportCode = req.ProductReportCode,     // pro_label_code
                provisionalUnitCost = req.ProvisionalUnitCost, // prod_punitcost(제품마스터 유래, 임시)
                ageMonths = req.AgeMonths,                      // prod_age
                counterpartyCode = req.CounterpartyCode,        // co_code(농가 거래처코드)
                carcassNo = req.CarcassNo,                       // prod_dnum(도체번호)
                productionNo = req.ProductionNo,                 // 가공번호(PC번호+생산일+순번) → production_no·source_item_id verbatim
                productionGroup = req.ProductionGroup,            // 가공구분(자체생산/냉동변환/제품변환/임가공) → production_group
                labelType = req.LabelType                        // 무항/일반(comboBox1) → label_type_snapshot (웹앱·변환투입·작업지시서 무항판정)
            };
            var text = await PostAsync("/produce/label-device/issue", body);
            return JsonSerializer.Deserialize<IssueResultDto>(text, JsonOpts);
        }

        /// <summary>제품 마스터 동기화 — 발급 제품 선택 목록. 로컬 mc_product 캐시 적재용. (레거시 CopyProductData 대체)</summary>
        public static async Task<List<ProductDto>> SyncProductsAsync(string comType)
        {
            var body = new { apiKey = ApiKey, companyId = ResolveCompanyId(comType) };
            var text = await PostAsync("/produce/label-device/products", body);
            var parsed = JsonSerializer.Deserialize<ProductsResponse>(text, JsonOpts);
            return parsed?.Products ?? new List<ProductDto>();
        }

        /// <summary>
        /// 중량수정 동기화 — 선택 생산일(producedDate "yyyy-MM-dd")에 생산된 재고 중 중량이 수정된 건의
        /// (바코드, 현재중량)을 받는다. producedDate 는 '달력의 생산/작업일자'(production_stock.produced_date)이며,
        /// 수정 발생일(processing.changed_at)이 아니다 — 서버가 production_stock 과 조인해 판정한다.
        /// </summary>
        public static async Task<List<WeightEditDto>> SyncWeightEditsAsync(string comType, string producedDate)
        {
            var body = new { apiKey = ApiKey, companyId = ResolveCompanyId(comType), producedDate };
            var text = await PostAsync("/produce/label-device/weight-edits", body);
            var parsed = JsonSerializer.Deserialize<WeightEditsResponse>(text, JsonOpts);
            return parsed?.WeightEdits ?? new List<WeightEditDto>();
        }

        /// <summary>
        /// 제품정정 동기화 — 새 ERP(생산현황)에서 '제품오발급 정정 대기'(barcode_reissue_pending=true)로 표시한 건의
        /// (가공번호, 현재바코드, 정정제품코드, 제품명/등급/부위)을 받는다. 라벨 PC 가 가공번호로 로컬 재고를 찾아
        /// 제품코드/바코드를 바꾸고 재생성한 바코드를 UpdateBarcodeAsync 로 되돌려 보낸다(중량수정 동기화와 동일 패턴).
        /// </summary>
        public static async Task<List<ProductEditDto>> SyncProductEditsAsync(string comType, string producedDate)
        {
            var body = new { apiKey = ApiKey, companyId = ResolveCompanyId(comType), producedDate };
            var text = await PostAsync("/produce/label-device/product-edits", body);
            var parsed = JsonSerializer.Deserialize<ProductEditsResponse>(text, JsonOpts);
            return parsed?.ProductEdits ?? new List<ProductEditDto>();
        }

        /// <summary>
        /// 재생성 바코드 되돌림 — 옛 바코드로 production_stock/production_label 의 barcode 를 새 바코드로 바꾸고
        /// barcode_reissue_pending=false 로 정정완료 처리(제품정정 전용). 발급/삭제와 같은 fire-and-forget:
        /// 실패해도 로그만 남기고 다음 건으로 진행한다(재전송은 다음 동기화 때 pending 재조회로 커버).
        /// </summary>
        public static async Task UpdateBarcodeAsync(string comType, string oldBarcode, string newBarcode)
        {
            var body = new { apiKey = ApiKey, companyId = ResolveCompanyId(comType), barcode = oldBarcode, newBarcode };
            await PostAsync("/produce/label-device/update-barcode", body);
        }

        /// <summary>품목보고번호 동기화 — (제품코드,가공장)별 보고번호. 발급 시 조회 원천.</summary>
        public static async Task<List<ReportNumberDto>> SyncReportNumbersAsync(string comType)
        {
            var body = new { apiKey = ApiKey, companyId = ResolveCompanyId(comType) };
            var text = await PostAsync("/produce/label-device/report-numbers", body);
            var parsed = JsonSerializer.Deserialize<ReportNumbersResponse>(text, JsonOpts);
            return parsed?.ReportNumbers ?? new List<ReportNumberDto>();
        }

        /// <summary>무항생·친환경 인증 동기화 — 회사×도축장별 인증정보(인쇄용).</summary>
        public static async Task<List<EcoCertificationDto>> SyncEcoCertificationsAsync(string comType)
        {
            var body = new { apiKey = ApiKey, companyId = ResolveCompanyId(comType) };
            var text = await PostAsync("/produce/label-device/eco-certifications", body);
            var parsed = JsonSerializer.Deserialize<EcoCertificationsResponse>(text, JsonOpts);
            return parsed?.EcoCertifications ?? new List<EcoCertificationDto>();
        }

        /// <summary>공동라벨(무항생/친환경 인증) 동기화 — 회사×농가×지점별 4값(인쇄용).</summary>
        public static async Task<List<CommonLabelDto>> SyncCommonLabelsAsync(string comType)
        {
            var body = new { apiKey = ApiKey, companyId = ResolveCompanyId(comType) };
            var text = await PostAsync("/produce/label-device/common-labels", body);
            var parsed = JsonSerializer.Deserialize<CommonLabelsResponse>(text, JsonOpts);
            return parsed?.CommonLabels ?? new List<CommonLabelDto>();
        }

        /// <summary>생산예약(요청제품) 동기화 — 선택 생산일의 요청 부위+보관형태. 부위 버튼 '일반색' 대상에 합류.</summary>
        public static async Task<List<ReservationDto>> SyncReservationsAsync(string comType, string productionDate)
        {
            var body = new { apiKey = ApiKey, companyId = ResolveCompanyId(comType), productionDate };
            var text = await PostAsync("/produce/label-device/reservations", body);
            var parsed = JsonSerializer.Deserialize<ReservationsResponse>(text, JsonOpts);
            return parsed?.Reservations ?? new List<ReservationDto>();
        }

        /// <summary>기본생산 부위 스펙 동기화 — 회사×지점×등급의 '생산할 부위'+보관형태. 부위 버튼 회색 판정용.</summary>
        public static async Task<List<BasicPartDto>> SyncBasicPartsAsync(string comType)
        {
            var body = new { apiKey = ApiKey, companyId = ResolveCompanyId(comType) };
            var text = await PostAsync("/produce/label-device/basic-parts", body);
            var parsed = JsonSerializer.Deserialize<BasicPartsResponse>(text, JsonOpts);
            return parsed?.BasicParts ?? new List<BasicPartDto>();
        }

        /// <summary>마감 동기화 — posted 된 (지점·카테고리·일자) 목록. 켤 때 받아 로컬 적재→생산일별 차단 판정에 로컬 대조.
        /// category 기본 "04"(원료육구입). branchId=라벨 PC 지점(meat.branch.id).</summary>
        public static async Task<List<ClosingDto>> SyncClosingsAsync(string comType, int? branchId, string category = "04")
        {
            var body = new { apiKey = ApiKey, companyId = ResolveCompanyId(comType), branchId, category };
            var text = await PostAsync("/produce/label-device/closings", body);
            var parsed = JsonSerializer.Deserialize<ClosingsResponse>(text, JsonOpts);
            return parsed?.Closings ?? new List<ClosingDto>();
        }

        /// <summary>마스터(지점/작업장/도축장) 동기화 — new_erp 마스터 채움(인쇄/표시용 이름).</summary>
        public static async Task<MastersDto> SyncMastersAsync(string comType)
        {
            var body = new { apiKey = ApiKey, companyId = ResolveCompanyId(comType) };
            var text = await PostAsync("/produce/label-device/masters", body);
            return JsonSerializer.Deserialize<MastersDto>(text, JsonOpts) ?? new MastersDto();
        }

        /// <summary>냉동전환 — 바코드로 대상 재고를 '냉동변환'으로. productCode 지정 시 바코드는 그대로 두고
        ///   product_code 만 그 값(같은 제품의 냉동 변형)으로 교체. (레거시 mc_production_conversion 대체)</summary>
        public static async Task<ConvertFrozenResultDto> ConvertFrozenAsync(string comType, string barcode, string productCode = null)
        {
            string text;
            try
            {
                var body = new { apiKey = ApiKey, companyId = ResolveCompanyId(comType), barcode, productCode };
                text = await PostAsync("/produce/label-device/convert-frozen", body);
            }
            catch (ErpApiException ex) when (ex.StatusCode == 400 && ex.ResponseBody != null && ex.ResponseBody.Contains("productCode"))
            {
                // ACC 가 아직 productCode 파라미터를 안 받는 배포 상태(whitelist 400) → productCode 빼고 바코드만으로 재시도.
                //   ACC 에 productCode 수용 DTO 가 배포되면 위 경로(productCode 포함)가 그대로 동작한다. 배포 순서 의존 제거.
                var body = new { apiKey = ApiKey, companyId = ResolveCompanyId(comType), barcode };
                text = await PostAsync("/produce/label-device/convert-frozen", body);
            }
            return JsonSerializer.Deserialize<ConvertFrozenResultDto>(text, JsonOpts);
        }

        /// <summary>라벨 삭제(오발급 회수) — 바코드 기준, 멱등. (레거시 delflag + mc_productiondelete 대체)</summary>
        public static async Task<DeleteResultDto> DeleteLabelAsync(string comType, string barcode, string deleteReason = null, string issuedBy = null)
        {
            var body = new { apiKey = ApiKey, companyId = ResolveCompanyId(comType), barcode, deleteReason, issuedBy };
            var text = await PostAsync("/produce/label-device/delete", body);
            return JsonSerializer.Deserialize<DeleteResultDto>(text, JsonOpts);
        }

        /// <summary>
        /// 변환대상 제품 동기화 — 그날 냉동변환/제품변환 대상(production_stock)을 PC 무관하게 받는다.
        /// 다른 라벨기에서 찍은 제품도 로컬에 upsert 해 변환·인쇄할 수 있게 한다.
        /// conversionType: "냉동변환"/"제품변환", conversionDate: 변환일 "yyyy-MM-dd".
        /// </summary>
        public static async Task<List<ConversionProductDto>> SyncConversionProductsAsync(
            string comType, string conversionType, string conversionDate)
        {
            var body = new
            {
                apiKey = ApiKey,
                companyId = ResolveCompanyId(comType),
                conversionType,
                conversionDate
            };
            var text = await PostAsync("/produce/label-device/conversion-products", body);
            var parsed = JsonSerializer.Deserialize<ConversionProductsResponse>(text, JsonOpts);
            return parsed?.ConversionProducts ?? new List<ConversionProductDto>();
        }

        private static async Task<string> PostAsync(string path, object body)
        {
            var json = JsonSerializer.Serialize(body, JsonOpts);
            using (var content = new StringContent(json, Encoding.UTF8, "application/json"))
            using (var resp = await Http.PostAsync(BaseUrl + path, content).ConfigureAwait(false))
            {
                var text = await resp.Content.ReadAsStringAsync().ConfigureAwait(false);
                if (!resp.IsSuccessStatusCode)
                    throw new ErpApiException((int)resp.StatusCode, text);
                return text;
            }
        }
    }

    /// <summary>ERP API 호출 실패(비 2xx). StatusCode=401 이면 apiKey 문제, 4xx 는 요청/데이터 문제.</summary>
    internal class ErpApiException : Exception
    {
        public int StatusCode { get; }
        public string ResponseBody { get; }
        public ErpApiException(int statusCode, string body)
            : base($"ERP API {statusCode}: {body}")
        {
            StatusCode = statusCode;
            ResponseBody = body;
        }
    }

    // ── 발급 요청(레거시 필드 → 신규 모델 매핑은 호출부에서 채운다) ──
    internal class IssueRequest
    {
        public string ComType { get; set; }          // GlobalVariables.com_type ("1"/"2")
        public string Barcode { get; set; }           // C# 이 만든 34자리(그대로)
        public int RawMeatRecordId { get; set; }      // 동기화로 받은 작업지시 id (WorkOrderDto.RawMeatRecordId)
        public string ProductCode { get; set; }       // pro_code(생산품 코드)
        public string WeightKg { get; set; }          // 중량(문자/숫자 모두 허용)
        public string ProducedDate { get; set; }      // "yyyy-MM-dd"
        public int PlantId { get; set; }              // 동기화 작업지시의 PlantId 사용 권장
        public string ProcessorCompanyId { get; set; } // 내부임가공 아니면 null
        public bool? BGradeFlag { get; set; }
        public bool? ByproductFlag { get; set; }
        public string IssuedBy { get; set; }          // 로그인 없음 — 작업자/장비명 표기(선택)
        // ── 발급 시점 스냅샷(레거시 mc_production 대응) ──
        public int? ShelfLifeDays { get; set; }        // prod_period(유통기한 일수)
        public string ExpirationDate { get; set; }     // prod_expiration_date "yyyy-MM-dd"
        public string ProductReportCode { get; set; }  // pro_label_code(품목보고번호)
        public decimal? ProvisionalUnitCost { get; set; } // prod_punitcost(제품마스터 유래, 임시원가)
        public int? AgeMonths { get; set; }            // prod_age(월령)
        public string CounterpartyCode { get; set; }   // co_code(농가 거래처코드) → counterparty_legacy_code
        public string CarcassNo { get; set; }          // prod_dnum(도체번호) → carcass_no
        public string ProductionNo { get; set; }       // 가공번호 = PC번호+생산일(YYYYMMDD)+그날 발급순번(4자리) → production_no
        public string ProductionGroup { get; set; }    // 가공구분: 자체생산/냉동변환/제품변환/임가공 (작업지시 종류, os_type 유래) → production_group
        public string LabelType { get; set; }           // 무항/일반(comboBox1 선택) → label_type_snapshot
    }

    // ── 응답 DTO (camelCase JSON ↔ PascalCase, PropertyNameCaseInsensitive) ──
    internal class WorkOrderResponse
    {
        public bool Success { get; set; }
        public List<WorkOrderDto> WorkOrders { get; set; }
    }

    internal class ConversionProductsResponse
    {
        public bool Success { get; set; }
        public List<ConversionProductDto> ConversionProducts { get; set; }
    }

    /// <summary>변환대상 제품 1행 — ACC production_stock 에서 내려온 그날 변환 대상. 로컬 upsert 키=ErpStockItemId.</summary>
    internal class ConversionProductDto
    {
        public long ErpStockItemId { get; set; }
        public string Barcode { get; set; }
        public string ProductCode { get; set; }
        public string ProductName { get; set; }
        public decimal Weight { get; set; }
        public string TraceNumber { get; set; }
        public string ProducedDate { get; set; }          // "yyyy-MM-dd"
        public string ShelfLifeStartDate { get; set; }     // 최초생산일 "yyyy-MM-dd" — 라벨 제조일로 찍음(제품변환 산출물은 투입 짝갈비 생산일이라 ProducedDate(찍은날)와 다름)
        public string CarcassNumber { get; set; }
        public int? BranchId { get; set; }
        public int? PlantId { get; set; }
        public string StorageConversionType { get; set; }  // 냉동변환/제품변환
        public string ConversionStatus { get; set; }
        public string ConversionRequestedDate { get; set; }
        public int BGradeFlag { get; set; }
        public string ProductionNo { get; set; }
        // 라벨 인쇄 필드(동기화분도 라벨에 비지 않게) — ACC production_stock 스냅샷.
        public string GradeLabel { get; set; }
        public string CarcassNo { get; set; }
        public int? AgeMonths { get; set; }
        public string ProductReportCode { get; set; }
        public string CounterpartyLegacyCode { get; set; }
        public int? RawMeatRecordId { get; set; }
        public string StorageType { get; set; }
        public string ExpiresAt { get; set; }               // "yyyy-MM-dd"
        public string Gender { get; set; }                  // 거세/암/수 → 라벨 거세/암소/수소
        public string LabelTypeSnapshot { get; set; }       // 무항/일반 — 작업지시서 목록·인쇄 무항선택 정본(미동기화 시 '일반' 오판)
    }

    internal class WorkOrderDto
    {
        public int RawMeatRecordId { get; set; }   // ★ 발급 시 IssueRequest.RawMeatRecordId 로 되돌려 보냄
        public string CompanyId { get; set; }
        public string TraceNumber { get; set; }
        public string CarcassNumber { get; set; }
        public string ProductName { get; set; }
        public string Grade { get; set; }
        public string Gender { get; set; }
        public string FarmerName { get; set; }
        public string FarmerAddress { get; set; }          // 농가 실주소(legacy ba_company.co_addr) → 라벨 입고업체주소
        public string BuyerCode { get; set; }              // ★ 바코드 co_code2 원천
        public string BuyerName { get; set; }
        public string CounterpartyCompanyId { get; set; }
        public string SlaughterHouse { get; set; }
        public decimal? ColdWeight { get; set; }
        public decimal? LiveWeight { get; set; }
        public int? MonthsOfAge { get; set; }
        public string YieldGrade { get; set; }
        public string Marbling { get; set; }
        public string MeatColor { get; set; }
        public string Texture { get; set; }
        public string Maturity { get; set; }
        public bool IsEcoFriendly { get; set; }
        public string SlaughterDate { get; set; }
        public string JudgeDate { get; set; }
        public string ProductionDate { get; set; }
        public string WorkMethod { get; set; }
        public string WorkSpec { get; set; }
        public string OrderStatus { get; set; }
        public int? BranchId { get; set; }
        public int? PlantId { get; set; }
    }

    internal class IssueResultDto
    {
        public bool Success { get; set; }
        public int LabelId { get; set; }
        public int StockItemId { get; set; }
        public string Barcode { get; set; }
        public bool Deduplicated { get; set; }   // true = 같은 바코드가 이미 있어 재발급 없이 기존 건
        public string ShelfLifeStartDate { get; set; } // 최초생산일 "yyyy-MM-dd" — 라벨 제조일. 로컬 미러 행에 반영(제품변환 산출물은 투입 짝갈비 생산일). 멱등재발급 시 비어옴
    }

    internal class ProductsResponse
    {
        public bool Success { get; set; }
        public List<ProductDto> Products { get; set; }
    }

    internal class WeightEditsResponse
    {
        public bool Success { get; set; }
        public List<WeightEditDto> WeightEdits { get; set; } = new List<WeightEditDto>();
    }
    internal class WeightEditDto
    {
        public string Barcode { get; set; }
        public decimal WeightKg { get; set; }   // 현재(최신 보정) 중량
        public string ProducedDate { get; set; } // "yyyy-MM-dd"
    }

    internal class ProductEditsResponse
    {
        public bool Success { get; set; }
        public List<ProductEditDto> ProductEdits { get; set; } = new List<ProductEditDto>();
    }
    internal class ProductEditDto
    {
        public string ProductionNo { get; set; }    // 가공번호 — 로컬 재고 조회 키(불변)
        public string Barcode { get; set; }          // 현재(옛) 바코드 — 되돌림 매칭 키
        public string NewProductCode { get; set; }   // 정정된 제품코드(새 바코드 재생성 원천)
        public string ProductName { get; set; }      // 정정 제품명(라벨 표기)
        public string GradeLabel { get; set; }       // 정정 등급 라벨
        public string PartName { get; set; }         // 정정 부위명
    }

    internal class ReportNumbersResponse
    {
        public bool Success { get; set; }
        public List<ReportNumberDto> ReportNumbers { get; set; } = new List<ReportNumberDto>();
    }
    internal class ReportNumberDto
    {
        public string ProductCode { get; set; }
        public int? PlantId { get; set; }
        public string FaCode { get; set; }
        public int? MmNo { get; set; }
        public string ReportNumber { get; set; }
    }
    internal class EcoCertificationsResponse
    {
        public bool Success { get; set; }
        public List<EcoCertificationDto> EcoCertifications { get; set; } = new List<EcoCertificationDto>();
    }
    internal class EcoCertificationDto
    {
        public int? SlaughterHouseId { get; set; }
        public string SlaughterHouseName { get; set; }
        public string ProducerName { get; set; }
        public string Address { get; set; }
        public string CertNumber { get; set; }
        public string CertItem { get; set; }
    }
    internal class CommonLabelsResponse
    {
        public bool Success { get; set; }
        public List<CommonLabelDto> CommonLabels { get; set; } = new List<CommonLabelDto>();
    }
    // 공동라벨(무항생/친환경 인증) — 회사×농가(PartnerCompanyId)×지점(BranchId)별 4값.
    internal class CommonLabelDto
    {
        public string PartnerCompanyId { get; set; }
        public int BranchId { get; set; }
        public string CertNumber { get; set; }   // 인증번호(category 1)
        public string CertItem { get; set; }     // 인증품목(category 2)
        public string ProducerName { get; set; } // 생산자(category 3)
        public string Address { get; set; }      // 주소(category 4)
    }

    internal class MastersDto
    {
        public bool Success { get; set; }
        public List<BranchDto> Branches { get; set; } = new List<BranchDto>();
        public List<PlantDto> Plants { get; set; } = new List<PlantDto>();
        public List<SlaughterHouseDto> SlaughterHouses { get; set; } = new List<SlaughterHouseDto>();
    }
    internal class BranchDto {
        public int Id { get; set; } public string CompanyId { get; set; } public string Name { get; set; }
        public string Code { get; set; } public string Address { get; set; }
        public string GoodsflowCenterCode { get; set; } public int SortOrder { get; set; } public bool IsActive { get; set; }
    }
    internal class PlantDto {
        public int Id { get; set; } public string CompanyId { get; set; } public int BranchId { get; set; }
        public string Name { get; set; } public string BusinessNumber { get; set; } public string Address { get; set; }
        public int SortOrder { get; set; } public bool IsActive { get; set; }
    }
    internal class SlaughterHouseDto {
        public int Id { get; set; } public string CompanyId { get; set; } public string Name { get; set; }
        public string BusinessNumber { get; set; } public string Address { get; set; }
        public int SortOrder { get; set; } public bool IsActive { get; set; }
    }

    internal class ProductDto
    {
        public string ProductTypeCode { get; set; }   // pro_code
        public string Name { get; set; }               // pro_name
        public string PrimaryLabelProductName { get; set; } // 라벨 표기용 짧은 제품명(버튼 표시). 없으면 Name 폴백
        public string PartCode { get; set; }           // 부위코드(기본생산 스펙 대조용)
        public string PartName { get; set; }
        public string GradeCode { get; set; }
        public string GradeLabel { get; set; }
        public string LivestockType { get; set; }
        public string LivestockKind { get; set; }
        public string StorageType { get; set; }
        public string PartType { get; set; }        // 부위구분: meat(정육)/byproduct(부산물)/carcass/processed/wip/loss. 정육·부산물 버튼 필터용
        public string StandardCode { get; set; }
        public string StandardName { get; set; }
        public decimal? MinWeightKg { get; set; }
        public decimal? MaxWeightKg { get; set; }
        public int? ProductionQuantity { get; set; }
        public decimal? DeductionWeightKg { get; set; } // 부위 공제중량(현재 라벨 중량계산엔 미적용, 참고용)
        public int? ShelfLifeDays { get; set; }         // 소비기한 일수(유통기한 기간 마스터). 미지정이면 null
        public int? SortOrder { get; set; }
        public decimal? LatestUnitCost { get; set; }  // 발급 임시원가 원천(원가 미적재면 null)
    }

    internal class BasicPartsResponse
    {
        public bool Success { get; set; }
        public List<BasicPartDto> BasicParts { get; set; } = new List<BasicPartDto>();
    }
    internal class BasicPartDto
    {
        public int? BranchId { get; set; }     // null = 회사 공통
        public string Grade { get; set; }
        public string PartCode { get; set; }
        public string StorageType { get; set; } // chilled / frozen
    }

    internal class ReservationsResponse
    {
        public bool Success { get; set; }
        public List<ReservationDto> Reservations { get; set; } = new List<ReservationDto>();
    }
    internal class ReservationDto
    {
        public int? BranchId { get; set; }     // null = 회사 공통
        public string Grade { get; set; }
        public string PartCode { get; set; }
        public string StorageType { get; set; } // chilled / frozen
    }

    internal class ClosingsResponse
    {
        public bool Success { get; set; }
        public List<ClosingDto> Closings { get; set; } = new List<ClosingDto>();
    }
    internal class ClosingDto
    {
        public string Category { get; set; }      // "04" 등
        public int? BranchId { get; set; }         // meat.branch.id
        public string ClosingDate { get; set; }    // "yyyy-MM-dd"
    }

    internal class ConvertFrozenResultDto
    {
        public bool Success { get; set; }
        public string Barcode { get; set; }
        public int StockItemId { get; set; }
        public string ProductionGroup { get; set; }  // "냉동변환"
    }

    internal class DeleteResultDto
    {
        public bool Success { get; set; }
        public string Barcode { get; set; }
        public bool Deleted { get; set; }
        public bool AlreadyDeleted { get; set; }     // true = 이미 없거나 삭제됨(멱등)
    }
}
