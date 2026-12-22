using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using MySql.Data.MySqlClient;

namespace label_program
{
    /// <summary>
    /// new_erp(로컬 MySQL, 새 ERP production_* 1:1 미러) 데이터 계층.
    /// 레거시 mc_* 인라인 SQL 을 대체한다. 로컬 읽기/쓰기 + ErpApiClient(새 ERP) 동기화를 한 곳에 모은다.
    ///
    /// 흐름:
    ///  - 동기화(읽기): ErpApiClient.Sync* → new_erp 마스터/작업지시 upsert (필드 1:1, 매핑 없음)
    ///  - 발급(쓰기): new_erp 에 로컬 기록(sync_status='pending') → ErpApiClient.IssueLabelAsync 전송
    ///                → 응답 id 를 erp_stock_item_id/erp_label_id 에 저장, synced. (오프라인이면 pending 유지)
    ///  - 냉동전환/삭제: 로컬 갱신 + API 전송(바코드 멱등)
    /// </summary>
    internal class NewErpRepository
    {
        private readonly string _localConn;   // new_erp MySQL 접속문자열
        private readonly string _comType;     // "1"/"2" (poom/jusik)

        public NewErpRepository(string localConn, string comType)
        {
            _localConn = localConn;
            _comType = comType;
        }

        private MySqlConnection Open()
        {
            var c = new MySqlConnection(_localConn);
            c.Open();
            return c;
        }

        /// <summary>개체번호(trace)로 작업지시(id) + 작업장 + 월령 조회 — 발급 링크 소싱.</summary>
        public bool ResolveWorkOrderByTrace(string traceNumber, string workMethod, out int rawMeatRecordId, out int plantId, out int ageMonths)
        {
            rawMeatRecordId = 0; plantId = 0; ageMonths = 0;
            using (var db = Open())
            // 같은 trace 에 자체생산·제품변환(·냉동변환) 지시서가 함께 있을 수 있다(제품변환 가상 지시서는 투입 짝갈비 trace 공유).
            //   work_method 가 일치하는 지시서를 우선 고른다 — 안 그러면 제품변환 발급이 자체생산 지시서에 붙어 산출물이
            //   자체생산으로 분류된다(POS·지시서 목록 혼입). 일치가 없으면(옛 데이터) 기존대로 아무 지시서나 폴백.
            using (var cmd = new MySqlCommand(@"SELECT d.id, COALESCE(o.plant_id,0), COALESCE(d.months_of_age,0)
                FROM production_order_detail d LEFT JOIN production_order o ON o.id=d.id
                WHERE d.company_id=@co AND d.trace_number=@tr
                ORDER BY (o.work_method=@wm) DESC, d.id DESC LIMIT 1", db))
            {
                cmd.Parameters.AddWithValue("@co", ErpApiClient.ResolveCompanyId(_comType));
                cmd.Parameters.AddWithValue("@tr", traceNumber ?? "");
                cmd.Parameters.AddWithValue("@wm", workMethod ?? "");
                using (var r = cmd.ExecuteReader())
                    if (r.Read()) { rawMeatRecordId = r.GetInt32(0); plantId = r.GetInt32(1); ageMonths = r.GetInt32(2); return true; }
            }
            return false;
        }

        /// <summary>yyyymmdd(또는 이미 ISO) → "yyyy-MM-dd".</summary>
        public static string ToIsoDate(string s)
        {
            if (string.IsNullOrWhiteSpace(s)) return s;
            if (s.Contains("-")) return s;
            if (s.Length == 8) return s.Substring(0, 4) + "-" + s.Substring(4, 2) + "-" + s.Substring(6, 2);
            return s;
        }

        /// <summary>부팅/수동 동기화 — 마스터+제품+작업지시를 순서대로. 레거시 database.CopyData 대체.</summary>
        public static void RunFullSync(string localConn, string comType, string productionDate = null)
        {
            var repo = new NewErpRepository(localConn, comType);
            // 단계별 로그 — 어느 동기화에서 멈추는지(로딩 안 넘어감) 로그로 즉시 짚을 수 있게 한다.
            RepoLog("RunFullSync: masters 시작"); repo.SyncMastersAsync().GetAwaiter().GetResult(); RepoLog("RunFullSync: masters 완료");
            RepoLog("RunFullSync: products 시작"); repo.SyncProductsAsync().GetAwaiter().GetResult(); RepoLog("RunFullSync: products 완료");
            RepoLog("RunFullSync: reportNumbers 시작"); repo.SyncReportNumbersAsync().GetAwaiter().GetResult(); RepoLog("RunFullSync: reportNumbers 완료");
            RepoLog("RunFullSync: ecoCerts 시작"); repo.SyncEcoCertificationsAsync().GetAwaiter().GetResult(); RepoLog("RunFullSync: ecoCerts 완료");
            RepoLog("RunFullSync: commonLabels 시작"); repo.SyncCommonLabelsAsync().GetAwaiter().GetResult(); RepoLog("RunFullSync: commonLabels 완료");
            // 설정 지점(main_setting.part = branch_id: 1 영천 / 2 청주)만 작업지시를 받아온다 — 전 지점 수신 방지.
            //   part 가 없거나 0 이면 null(전 지점). 서버 피드가 branchId 로 필터함.
            int? branchId = repo.ReadSettingBranchId();
            RepoLog($"RunFullSync: workOrders 시작(branchId={(branchId.HasValue ? branchId.ToString() : "null")})");
            repo.SyncWorkOrdersAsync(productionDate, branchId).GetAwaiter().GetResult();
            RepoLog("RunFullSync: workOrders 완료");
            // 마감(04 원료육구입) 캐시 — 생산일별 발급/삭제 차단 판정용. 엔드포인트 미배포(404)·실패해도 앱 실행을
            //   막지 않도록 격리(fail-open: 로컬이 비면 미마감 취급). 원인은 log.txt 로 남긴다.
            RepoLog("RunFullSync: closings 시작");
            try { repo.SyncClosingsAsync(branchId).GetAwaiter().GetResult(); RepoLog("RunFullSync: closings 완료"); }
            catch (Exception ex) { RepoLog($"SyncClosings 실패(무시): {ex.Message}"); }
            // 기본생산 스펙은 부가기능(부위 버튼 회색). 실패(엔드포인트 미배포 404 등)해도 위 필수 동기화·앱 실행을
            //   막지 않도록 맨 뒤 + 개별 격리. 원인은 log.txt 로 남긴다.
            RepoLog("RunFullSync: basicParts 시작");
            try { repo.SyncBasicPartsAsync().GetAwaiter().GetResult(); RepoLog("RunFullSync: basicParts 완료"); }
            catch (Exception ex) { RepoLog($"SyncBasicParts 실패(무시): {ex.Message}"); }
        }

        /// <summary>설정 지점을 서버 branch_id 로 해석. 라벨 설정 part(작업장 코드)와 서버 branch_id 는 체계가 달라
        /// (part "3"=영천, "1"=청주) 직접 쓰면 안 됨 — part→지점명→branch 마스터 id 로 매핑. 매핑 실패 시 null(전 지점).</summary>
        private int? ReadSettingBranchId()
        {
            try
            {
                string part = null;
                using (var db = Open())
                using (var cmd = new MySqlCommand("SELECT part FROM main_setting LIMIT 1", db))
                {
                    var v = cmd.ExecuteScalar();
                    part = (v == null || v == DBNull.Value) ? null : Convert.ToString(v).Trim();
                }
                string branchName = part == "3" ? "영천" : (part == "1" ? "청주" : null);
                if (branchName == null) return null;
                using (var db = Open())
                using (var cmd = new MySqlCommand("SELECT id FROM branch WHERE company_id=@co AND name=@nm LIMIT 1", db))
                {
                    cmd.Parameters.AddWithValue("@co", ErpApiClient.ResolveCompanyId(_comType));
                    cmd.Parameters.AddWithValue("@nm", branchName);
                    var v = cmd.ExecuteScalar();
                    return (v == null || v == DBNull.Value) ? (int?)null : Convert.ToInt32(v);
                }
            }
            catch { return null; }
        }

        /// <summary>부가 동기화 실패 등을 실행폴더 log.txt 에 남긴다(원인 파악용).</summary>
        private static void RepoLog(string msg)
        {
            try
            {
                string p = System.IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "log.txt");
                System.IO.File.AppendAllText(p, $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss}] {msg}\r\n");
            }
            catch { }
        }

        /// <summary>
        /// 로컬 미러 스키마 보장 — 실행폴더의 new_erp_schema.sql(CREATE TABLE IF NOT EXISTS)을 로컬 DB에 적용한다.
        /// 테이블이 없으면 만들어 스키마 미적용 PC 에서도 동작하게 한다. 접속 DB(hanwoo 등)에 생성하도록
        /// CREATE DATABASE/USE 구문은 제거하고 실행한다. 파일이 없거나 실패해도 예외를 던지지 않는다(로그만).
        /// </summary>
        public static void EnsureLocalSchema(string localConn)
        {
            try
            {
                string path = System.IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "new_erp_schema.sql");
                if (!System.IO.File.Exists(path)) { RepoLog("new_erp_schema.sql 없음 — 로컬 스키마 보장 건너뜀"); return; }
                string sql = System.IO.File.ReadAllText(path);
                // 별도 DB 로 새지 않도록 CREATE DATABASE / USE 제거 → 접속한 로컬 DB 에 생성.
                sql = System.Text.RegularExpressions.Regex.Replace(sql, "(?is)CREATE DATABASE IF NOT EXISTS[^;]*;", "");
                sql = System.Text.RegularExpressions.Regex.Replace(sql, "(?im)^\\s*USE\\s+[^;]*;\\s*$", "");
                using (var db = new MySqlConnection(localConn))
                {
                    db.Open();
                    using (var cmd = new MySqlCommand(sql, db)) { cmd.ExecuteNonQuery(); }
                    // 기존 PC 보강 — CREATE TABLE IF NOT EXISTS 는 기존 테이블에 새 컬럼을 못 넣으므로 개별 보강.
                    //   MySQL 은 ADD COLUMN IF NOT EXISTS 미지원 → information_schema 로 존재확인 후 ALTER.
                    EnsureColumn(db, "product_type", "part_type", "VARCHAR(20) NULL"); // 정육/부산물 구분(byproduct/meat/...)
                    EnsureColumn(db, "product_type", "part_name", "VARCHAR(100) NULL"); // 부위명(product_part.part_name) — 라벨/재고 보강용
                    EnsureColumn(db, "production_order_detail", "farmer_address", "VARCHAR(300) NULL"); // 농가 실주소(레거시 ba_company.co_addr) — 라벨 입고업체주소
                    // 중량은 DB에서 소수점 2자리만 저장(라벨 2자리 표기). 기존 DECIMAL(10,4) 테이블은 MODIFY 로 한 번 교정(반올림).
                    EnsureColumnScale(db, "production_stock", "weight", 2, "DECIMAL(10,2) NOT NULL DEFAULT 0");
                    // 냉동/제품변환 대상 동기화용 컬럼 — base 스키마(new_erp_schema.sql)엔 있으나, 그 컬럼 추가 전에
                    //   생성된 기존 PC 의 production_stock 엔 없어 SyncConversionProductsAsync upsert 가 조용히 실패했다.
                    //   없으면 변환대상이 로컬에 안 담겨 하단 목록(list_view_set os_type=2)이 빈다 → 개별 보강.
                    EnsureColumn(db, "production_stock", "storage_conversion_type", "VARCHAR(20) NULL"); // 변환유형(냉동변환/제품변환)
                    EnsureColumn(db, "production_stock", "conversion_status", "VARCHAR(20) NULL"); // 변환상태(요청/확정)
                    EnsureColumn(db, "production_stock", "conversion_requested_date", "DATE NULL"); // 변환요청일(list_view_set 조회 축)
                    EnsureColumn(db, "production_stock", "shelf_life_start_date", "DATE NULL"); // 최초생산일 — 라벨 제조일 소스(제품변환은 투입 짝갈비 생산일)
                    EnsureColumn(db, "production_stock", "production_group", "VARCHAR(20) NULL"); // 가공구분(표시/필터 기준)
                    EnsureColumn(db, "production_stock", "gender", "VARCHAR(20) NULL"); // 성별(거세/암) — 동기화분 라벨 성별 표기용(원천 detail 없을 때)
                    EnsureColumn(db, "production_stock", "label_type_snapshot", "VARCHAR(20) NULL"); // 무항/일반 — 작업지시서 목록·인쇄 무항선택 정본(동기화분 '일반' 오판 방지)

                    // 공동라벨 조견표 — 인쇄(PrintExample)가 LEFT JOIN 하므로 동기화 전/실패(ACC 미배포 404)에도
                    //   반드시 존재해야 한다. 여기서 안 만들면 SyncCommonLabelsAsync 가 404 로 CREATE 전에 터져 테이블이 없고,
                    //   인쇄가 'Table common_label_resolved doesn't exist' 로 크래시한다. 빈 테이블이면 인쇄는 공란(정상).
                    using (var clt = new MySqlCommand(
                        @"CREATE TABLE IF NOT EXISTS common_label_resolved (
                            id BIGINT NOT NULL AUTO_INCREMENT, company_id VARCHAR(36) NOT NULL,
                            partner_company_id VARCHAR(36) NULL, branch_id INT NULL,
                            cert_number VARCHAR(200) NULL, cert_item VARCHAR(200) NULL,
                            producer_name VARCHAR(200) NULL, address VARCHAR(300) NULL,
                            PRIMARY KEY (id), KEY idx_common_label_lookup (company_id, partner_company_id, branch_id)
                          ) ENGINE=InnoDB DEFAULT CHARSET=utf8 COLLATE=utf8_general_ci", db))
                    { clt.ExecuteNonQuery(); }

                    // 문자셋 교정 — 서버 기본값(latin1_swedish_ci)으로 생성된 기존 미러 테이블은 한글 저장·비교가
                    //   불가(동기화 'Incorrect string value', 조회 'Illegal mix of collations'). CREATE TABLE IF NOT EXISTS
                    //   는 기존 테이블 문자셋을 못 바꾸므로 utf8(레거시 테이블·커넥션 Charset=utf8 과 동일)로 한 번 변환.
                    foreach (var t in new[] {
                        "branch", "plant", "slaughter_house", "product_part", "product_type",
                        "product_basic_list", "production_reservation", "production_report_number",
                        "production_eco_certification", "production_order_detail", "production_order",
                        "production_stock", "production_label", "production_stock_cost", "production_closing",
                        "common_label_resolved" })
                        EnsureTableCharset(db, t);
                }
                RepoLog("로컬 미러 스키마 보장 완료");
            }
            catch (Exception ex) { RepoLog($"로컬 스키마 보장 실패(무시): {ex.Message}"); }
        }

        /// <summary>컬럼이 없으면 추가(MySQL ADD COLUMN IF NOT EXISTS 미지원 대체). table/column/ddlType 은 코드 상수.</summary>
        private static void EnsureColumn(MySqlConnection db, string table, string column, string ddlType)
        {
            using (var chk = new MySqlCommand(
                "SELECT COUNT(*) FROM information_schema.COLUMNS WHERE TABLE_SCHEMA=DATABASE() AND TABLE_NAME=@t AND COLUMN_NAME=@c", db))
            {
                chk.Parameters.AddWithValue("@t", table);
                chk.Parameters.AddWithValue("@c", column);
                if (Convert.ToInt64(chk.ExecuteScalar()) == 0)
                    using (var alt = new MySqlCommand($"ALTER TABLE {table} ADD COLUMN {column} {ddlType}", db))
                        alt.ExecuteNonQuery();
            }
        }

        /// <summary>DECIMAL 컬럼의 소수자릿수(scale)가 기대와 다르면 MODIFY 로 교정. 같으면 no-op(매 부팅 테이블 재빌드 방지).</summary>
        private static void EnsureColumnScale(MySqlConnection db, string table, string column, int expectedScale, string ddlType)
        {
            using (var chk = new MySqlCommand(
                "SELECT NUMERIC_SCALE FROM information_schema.COLUMNS WHERE TABLE_SCHEMA=DATABASE() AND TABLE_NAME=@t AND COLUMN_NAME=@c", db))
            {
                chk.Parameters.AddWithValue("@t", table);
                chk.Parameters.AddWithValue("@c", column);
                var scale = chk.ExecuteScalar();
                if (scale == null || scale == DBNull.Value) return; // 컬럼 없음 → CREATE 가 처리
                if (Convert.ToInt32(scale) != expectedScale)
                    using (var alt = new MySqlCommand($"ALTER TABLE {table} MODIFY COLUMN {column} {ddlType}", db))
                        alt.ExecuteNonQuery();
            }
        }

        /// <summary>테이블 문자셋이 utf8 계열이 아니면(서버 기본 latin1 로 생성된 기존 미러) utf8/utf8_general_ci 로 변환.
        /// 이미 utf8* 이면 no-op(매 부팅 테이블 재빌드 방지). 테이블이 없으면 CREATE 가 처리하므로 건너뛴다.</summary>
        private static void EnsureTableCharset(MySqlConnection db, string table)
        {
            using (var chk = new MySqlCommand(
                "SELECT TABLE_COLLATION FROM information_schema.TABLES WHERE TABLE_SCHEMA=DATABASE() AND TABLE_NAME=@t", db))
            {
                chk.Parameters.AddWithValue("@t", table);
                var coll = chk.ExecuteScalar();
                if (coll == null || coll == DBNull.Value) return; // 테이블 없음 → CREATE 가 utf8 로 생성
                if (coll.ToString().StartsWith("utf8", StringComparison.OrdinalIgnoreCase)) return; // 이미 utf8 계열
                using (var alt = new MySqlCommand(
                    $"ALTER TABLE {table} CONVERT TO CHARACTER SET utf8 COLLATE utf8_general_ci", db))
                    alt.ExecuteNonQuery();
            }
        }

        /// <summary>날짜 변경 시 중량수정 동기화 — 선택 생산일의 중량 보정건을 새 ERP에서 받아 로컬 반영.</summary>
        public static int RunWeightEditSync(string localConn, string comType, string producedDate)
        {
            var repo = new NewErpRepository(localConn, comType);
            return repo.SyncWeightEditsAsync(producedDate).GetAwaiter().GetResult();
        }

        /// <summary>날짜 변경 시 제품정정 동기화 — 선택 생산일의 '제품오발급 정정 대기'건을 받아 가공번호로 로컬 재고를
        /// 찾아 제품코드/바코드를 재생성하고 새 바코드를 새 ERP 로 되돌려 보낸다(물리 라벨은 작업자가 수동 재출력).</summary>
        public static int RunProductEditSync(string localConn, string comType, string producedDate)
        {
            var repo = new NewErpRepository(localConn, comType);
            return repo.SyncProductEditsAsync(producedDate).GetAwaiter().GetResult();
        }

        /// <summary>날짜 변경 시 생산예약 동기화 — 선택 생산일의 요청제품(부위+보관)을 로컬에 반영(부위 버튼 색 판정용).</summary>
        public static int RunReservationSync(string localConn, string comType, string productionDate)
        {
            var repo = new NewErpRepository(localConn, comType);
            return repo.SyncReservationsAsync(productionDate).GetAwaiter().GetResult();
        }

        // ================= 동기화(읽기): 새 ERP → new_erp =================

        /// <summary>
        /// 중량수정 동기화 — 선택 생산일(producedDate)에 생산된 재고 중 새 ERP에서 중량이 수정된 건을
        /// 바코드로 찾아 로컬 production_stock/production_label 의 중량을 현재(보정)값으로 갱신한다.
        /// (달력의 생산/작업일자 기준 — 서버가 production_stock 과 조인해 판정하므로 수정 발생일과 무관.)
        /// 로컬에 없는 바코드(타 PC 발급분)는 UPDATE 0행으로 무시된다.
        /// </summary>
        public async Task<int> SyncWeightEditsAsync(string producedDate)
        {
            var list = await ErpApiClient.SyncWeightEditsAsync(_comType, ToIsoDate(producedDate));
            var co = ErpApiClient.ResolveCompanyId(_comType);
            int updated = 0;
            using (var db = Open())
            {
                foreach (var w in list)
                {
                    if (string.IsNullOrEmpty(w.Barcode)) continue;
                    Exec(db, "UPDATE production_stock SET weight=@wt, updated_at=NOW() WHERE company_id=@co AND barcode=@bc AND delete_flag=0",
                        p => { p("@wt", w.WeightKg); p("@co", co); p("@bc", w.Barcode); });
                    Exec(db, "UPDATE production_label SET weight=@wt WHERE company_id=@co AND barcode=@bc",
                        p => { p("@wt", w.WeightKg); p("@co", co); p("@bc", w.Barcode); });
                    updated++;
                }
            }
            return updated;
        }

        /// <summary>
        /// 제품정정 동기화 — 새 ERP(생산현황)에서 '제품오발급 정정 대기'로 표시한 건을 받아, 가공번호(production_no)로
        /// 로컬 production_stock 행을 찾아 제품코드를 정정하고 바코드를 재생성한 뒤 재생성 바코드를 새 ERP 로 되돌려 보낸다.
        ///
        /// 바코드 재생성은 Form1 발급식을 그대로 복제한다:
        ///   barcode = pc_no + "0" + om_date(yyMMdd) + co_code2 + 새제품코드 + prod_weight2 + prod_num + flag
        ///   · pc_no      = main_setting.pc_no
        ///   · co_code2   = 재고행 counterparty_legacy_code (길이 4면 "0000000" 접두, 아니면 그대로)
        ///   · prod_weight2 = ((int)Math.Floor(weight*10)).ToString("D4") + "0"
        ///   · prod_num   = (produced_date, 새제품코드) 재고 수(삭제포함) + 1, "D4"
        ///   · flag       = com_type=="2" ? "1" : "0"
        /// 가공번호(production_no)는 절대 바꾸지 않는다 — 제품코드/바코드만 변경.
        /// 바코드 이미지(PNG)는 선생성하지 않는다: 재출력 경로(Form1)에 `if(!File.Exists) GenerateBarcode(barcode)` 지연생성
        /// 가드가 있어 작업자가 수동 재출력할 때 지연 생성된다(zxing 코드 중복 회피).
        /// </summary>
        public async Task<int> SyncProductEditsAsync(string producedDate)
        {
            var list = await ErpApiClient.SyncProductEditsAsync(_comType, ToIsoDate(producedDate));
            var co = ErpApiClient.ResolveCompanyId(_comType);
            string flag = (_comType == "2") ? "1" : "0";
            int updated = 0;

            // pc_no 는 PC당 1개(main_setting) — 루프 밖에서 한 번만 읽는다.
            string pcNo = "";
            using (var db = Open())
            using (var cmd = new MySqlCommand("SELECT pc_no FROM main_setting LIMIT 1", db))
            {
                var v = cmd.ExecuteScalar();
                pcNo = (v == null || v == DBNull.Value) ? "" : Convert.ToString(v).Trim();
            }

            using (var db = Open())
            {
                foreach (var e in list)
                {
                    if (string.IsNullOrEmpty(e.Barcode) || string.IsNullOrEmpty(e.NewProductCode)) continue;

                    // 건별 격리 — 한 건의 DB 오류(예: uq_stock_barcode 충돌: 같은 배치 내 (생산일,새제품코드) 중복 정정으로
                    //   prod_num 이 같아질 때)가 나머지 정정을 통째로 중단시키지 않도록 건별 try/catch. 실패건은 다음 동기화 때
                    //   서버가 여전히 pending 으로 재조회하므로 재처리된다(멱등 재시도).
                    try
                    {
                    // a. 가공번호로 로컬 재고행 조회(회사격리·미삭제). 없으면 타 PC 발급분 → 건너뜀(로그).
                    long rowId = 0; string coCode = null; decimal weight = 0m; string producedIso = null;
                    using (var cmd = new MySqlCommand(
                        @"SELECT id, counterparty_legacy_code, weight, DATE_FORMAT(produced_date,'%Y-%m-%d')
                          FROM production_stock WHERE company_id=@co AND production_no=@pno AND delete_flag=0 LIMIT 1", db))
                    {
                        cmd.Parameters.AddWithValue("@co", co);
                        cmd.Parameters.AddWithValue("@pno", e.ProductionNo ?? "");
                        using (var r = cmd.ExecuteReader())
                        {
                            if (r.Read())
                            {
                                rowId = r.GetInt64(0);
                                coCode = r.IsDBNull(1) ? "" : r.GetString(1);
                                weight = r.IsDBNull(2) ? 0m : r.GetDecimal(2);
                                producedIso = r.IsDBNull(3) ? null : r.GetString(3);
                            }
                        }
                    }
                    if (rowId == 0)
                    {
                        RepoLog($"제품정정 로컬 재고 없음(건너뜀): productionNo={e.ProductionNo} barcode={e.Barcode}");
                        continue;
                    }

                    // b. 새 바코드 재생성 — Form1 발급식 복제. 가공번호(production_no)는 불변.
                    string omDate = string.IsNullOrEmpty(producedIso)
                        ? "" : DateTime.Parse(producedIso).ToString("yyMMdd");
                    string coCode2 = (coCode != null && coCode.Length == 4) ? ("0000000" + coCode) : (coCode ?? "");
                    int weightResult = (int)Math.Floor((double)weight * 10);
                    string prodWeight2 = weightResult.ToString("D4") + "0";

                    // prod_num = (produced_date, 새 제품코드) 재고 수(삭제 포함) + 1 — Form1 발급 순번과 동일 정책.
                    string prodNum = "";
                    using (var cnt = new MySqlCommand(
                        "SELECT count(*) FROM production_stock WHERE produced_date=@pd AND product_code=@pc", db))
                    {
                        cnt.Parameters.AddWithValue("@pd", (object)producedIso ?? DBNull.Value);
                        cnt.Parameters.AddWithValue("@pc", e.NewProductCode);
                        long seq = Convert.ToInt64(cnt.ExecuteScalar()) + 1;
                        prodNum = seq.ToString("D4");
                    }

                    string newBarcode = pcNo + "0" + omDate + coCode2 + e.NewProductCode + prodWeight2 + prodNum + flag;
                    string oldBarcode = e.Barcode;

                    // c. 로컬 반영 — 제품코드/바코드/제품명·등급·부위 + 발급식 보강(새 제품코드로 product_type 재유도).
                    //    발급(IssueLabelAsync) 과 동일한 product_type 조인으로 등급/보관/월령 등 파생필드를 갱신한다.
                    //    (정정은 '다른 제품'으로의 교체라 COALESCE 가 아닌 무조건 덮어쓰기 — pt 값이 없으면 NULL 로 비운다.)
                    Exec(db, @"UPDATE production_stock s
                        LEFT JOIN product_type pt ON pt.company_id=s.company_id AND pt.product_type_code=@npc
                        SET s.product_code     = @npc,
                            s.barcode          = @nbc,
                            s.product_name     = @pname,
                            s.grade_label      = @glabel,
                            s.part_name        = @pname2,
                            s.grade_code       = pt.grade_code,
                            s.livestock_type   = pt.livestock_type,
                            s.livestock_kind   = pt.livestock_kind,
                            s.age_month_from   = pt.age_month_from,
                            s.age_month_to     = pt.age_month_to,
                            s.storage_type     = pt.storage_type,
                            s.updated_at       = NOW()
                        WHERE s.id=@id AND s.company_id=@co",
                        p => { p("@npc", e.NewProductCode); p("@nbc", newBarcode);
                               p("@pname", (object)e.ProductName ?? DBNull.Value);
                               p("@glabel", (object)e.GradeLabel ?? DBNull.Value);
                               p("@pname2", (object)e.PartName ?? DBNull.Value);
                               p("@id", rowId); p("@co", co); });
                    Exec(db, @"UPDATE production_label SET product_code=@npc, barcode=@nbc
                        WHERE company_id=@co AND barcode=@obc",
                        p => { p("@npc", e.NewProductCode); p("@nbc", newBarcode); p("@co", co); p("@obc", oldBarcode); });

                    // d. 재생성 바코드 되돌림(+ pending 해제). fire-and-forget: 실패해도 로그만, 다음 건 진행.
                    try { await ErpApiClient.UpdateBarcodeAsync(_comType, oldBarcode, newBarcode); }
                    catch (ErpApiException _ex) { RepoLog($"제품정정 바코드 되돌림 실패: productionNo={e.ProductionNo} old={oldBarcode} new={newBarcode} status={_ex.StatusCode} body={_ex.ResponseBody}"); }
                    catch (Exception _ex2) { RepoLog($"제품정정 바코드 되돌림 실패(기타): productionNo={e.ProductionNo} {_ex2.Message}"); }

                    updated++;
                    }
                    catch (Exception _peEx)
                    {
                        // 이 건만 실패 로그 후 다음 정정으로 진행(배치 중단 방지). 다음 동기화에서 재시도됨.
                        RepoLog($"제품정정 처리 실패(건너뜀): productionNo={e.ProductionNo} barcode={e.Barcode} newProductCode={e.NewProductCode} {_peEx.Message}");
                    }
                }
            }
            return updated;
        }

        /// <summary>작업지시 동기화 — (회사, 생산일) 범위를 교체 후 production_order + production_order_detail upsert.
        /// 서버가 취소분을 제외해 주므로 범위를 비우고 다시 채워야 로컬에 취소/삭제된 지시서가 남지 않는다.</summary>
        public async Task<int> SyncWorkOrdersAsync(string productionDate = null, int? branchId = null)
        {
            var list = await ErpApiClient.SyncWorkOrdersAsync(_comType, productionDate, branchId);
            using (var db = Open())
            using (var tx = db.BeginTransaction())
            {
                // 서버는 취소(cancelled) 지시서를 제외해 반환한다. UPSERT만 하면 취소/삭제된 지시서가 로컬에 남아
                //   Form3 목록·개수에 계속 뜬다 → 동기화하는 (회사, 생산일) 범위를 먼저 비우고 다시 채운다(예약 동기화와 동일 패턴).
                //   productionDate 가 없으면 범위를 특정 못 해 삭제를 건너뛴다(UPSERT만; 현재 호출부는 전부 날짜 지정).
                //   주의: 서버 응답은 날짜당 limit(기본 1000)으로 상한 — 한 생산일 지시서가 1000건을 넘으면 초과분은 로컬에 안 남는다(실무상 발생 안 함).
                if (!string.IsNullOrWhiteSpace(productionDate))
                {
                    using (var del = new MySqlCommand(
                        "DELETE o, d FROM production_order o JOIN production_order_detail d ON d.id=o.id " +
                        "WHERE d.company_id=@co AND o.production_date=@pd", db, tx))
                    {
                        del.Parameters.AddWithValue("@co", ErpApiClient.ResolveCompanyId(_comType));
                        del.Parameters.AddWithValue("@pd", ToIsoDate(productionDate));
                        del.ExecuteNonQuery();
                    }
                }
                foreach (var w in list)
                {
                    // detail(1두)
                    Exec(db, @"INSERT INTO production_order_detail
                        (id, company_id, branch_id, counterparty_company_id, trace_number, slaughter_house,
                         grade, gender, product_name, farmer_name, farmer_address, carcass_number, cold_weight, live_weight,
                         marbling, meat_color, texture, maturity, yield_grade, months_of_age, is_eco_friendly,
                         slaughter_date, judge_date)
                        VALUES (@id,@co,@br,@cp,@tr,@sh,@gr,@ge,@pn,@fn,@fa,@cn,@cw,@lw,@mb,@mc,@tx,@mt,@yg,@mo,@eco,@sd,@jd)
                        ON DUPLICATE KEY UPDATE company_id=@co, branch_id=@br, counterparty_company_id=@cp,
                         trace_number=@tr, slaughter_house=@sh, grade=@gr, gender=@ge, product_name=@pn,
                         farmer_name=@fn, farmer_address=@fa, carcass_number=@cn, cold_weight=@cw, live_weight=@lw, marbling=@mb,
                         meat_color=@mc, texture=@tx, maturity=@mt, yield_grade=@yg, months_of_age=@mo,
                         is_eco_friendly=@eco, slaughter_date=@sd, judge_date=@jd, updated_at=NOW()",
                        p => {
                            p("@id", w.RawMeatRecordId); p("@co", w.CompanyId); p("@br", (object)w.BranchId ?? DBNull.Value);
                            p("@cp", (object)w.CounterpartyCompanyId ?? DBNull.Value); p("@tr", w.TraceNumber);
                            p("@sh", w.SlaughterHouse); p("@gr", w.Grade); p("@ge", w.Gender); p("@pn", w.ProductName);
                            p("@fn", w.FarmerName); p("@fa", (object)w.FarmerAddress ?? DBNull.Value); p("@cn", w.CarcassNumber); p("@cw", (object)w.ColdWeight ?? DBNull.Value);
                            p("@lw", (object)w.LiveWeight ?? DBNull.Value); p("@mb", w.Marbling); p("@mc", w.MeatColor);
                            p("@tx", w.Texture); p("@mt", w.Maturity); p("@yg", w.YieldGrade);
                            p("@mo", (object)w.MonthsOfAge ?? DBNull.Value); p("@eco", w.IsEcoFriendly ? 1 : 0);
                            p("@sd", (object)w.SlaughterDate ?? DBNull.Value); p("@jd", (object)w.JudgeDate ?? DBNull.Value);
                        }, tx);
                    // order(헤더, 1:1)
                    Exec(db, @"INSERT INTO production_order
                        (id, work_method, plant_id, branch_id, production_date, buyer_code, buyer_name, work_spec, order_status)
                        VALUES (@id,@wm,@pl,@br,@pd,@bc,@bn,@ws,@os)
                        ON DUPLICATE KEY UPDATE work_method=@wm, plant_id=@pl, branch_id=@br, production_date=@pd,
                         buyer_code=@bc, buyer_name=@bn, work_spec=@ws, order_status=@os, updated_at=NOW()",
                        p => {
                            p("@id", w.RawMeatRecordId); p("@wm", w.WorkMethod); p("@pl", (object)w.PlantId ?? DBNull.Value);
                            p("@br", (object)w.BranchId ?? DBNull.Value); p("@pd", (object)w.ProductionDate ?? DBNull.Value);
                            p("@bc", w.BuyerCode); p("@bn", w.BuyerName); p("@ws", w.WorkSpec); p("@os", w.OrderStatus);
                        }, tx);
                }
                tx.Commit();
            }
            return list.Count;
        }

        /// <summary>마감 동기화 — ERP posted (지점·카테고리·일자)를 로컬 production_closing 으로 교체(회사×카테고리 삭제 후 삽입).
        /// 라벨 PC 가 켤 때 받아 적재하고, 생산일별 발급/삭제 차단 판정에 로컬로 대조한다(실시간 조회 안 함).
        /// category 기본 "04"(원료육구입). 취소(reversed) 마감은 서버가 제외하므로 로컬엔 posted 만 남는다.</summary>
        public async Task<int> SyncClosingsAsync(int? branchId, string category = "04")
        {
            // 지점 미해석(null)이면 서버가 전지점 마감을 반환 → Form1 의 지점무관 조회가 타지점 마감으로 오차단한다.
            //   라벨 PC 는 단일지점이므로 지점을 모르면 마감 캐시를 비워 fail-open(미마감 취급)으로 둔다(과차단 방지).
            var list = branchId == null
                ? new List<ClosingDto>()
                : await ErpApiClient.SyncClosingsAsync(_comType, branchId, category);
            var co = ErpApiClient.ResolveCompanyId(_comType);
            using (var db = Open())
            {
                // 로컬 미러 테이블이 없을 수 있음(스키마 미적용 PC) — 없으면 생성.
                using (var ct = new MySqlCommand(
                    @"CREATE TABLE IF NOT EXISTS production_closing (
                        id BIGINT NOT NULL AUTO_INCREMENT, company_id VARCHAR(36) NOT NULL,
                        branch_id INT NULL, category VARCHAR(2) NOT NULL, closing_date DATE NOT NULL,
                        PRIMARY KEY (id), KEY idx_closing_lookup (company_id, category, closing_date)
                      ) ENGINE=InnoDB DEFAULT CHARSET=utf8 COLLATE=utf8_general_ci", db))
                { ct.ExecuteNonQuery(); }

                // 서버는 posted 만 반환(취소분 제외). 회사×카테고리 범위를 비우고 다시 채워야 취소된 날짜가 로컬에 안 남는다.
                using (var tx = db.BeginTransaction())
                {
                    using (var del = new MySqlCommand(
                        "DELETE FROM production_closing WHERE company_id=@co AND category=@cat", db, tx))
                    { del.Parameters.AddWithValue("@co", co); del.Parameters.AddWithValue("@cat", category); del.ExecuteNonQuery(); }
                    foreach (var c in list)
                        Exec(db, @"INSERT INTO production_closing (company_id, branch_id, category, closing_date)
                            VALUES (@co,@br,@cat,@cd)",
                            p => { p("@co", co); p("@br", (object)c.BranchId ?? DBNull.Value);
                                   p("@cat", string.IsNullOrEmpty(c.Category) ? category : c.Category);
                                   p("@cd", c.ClosingDate); }, tx);
                    tx.Commit();
                }
            }
            return list.Count;
        }

        /// <summary>마스터(지점/작업장/도축장) 동기화 — branch/plant/slaughter_house upsert(인쇄/표시용).</summary>
        public async Task SyncMastersAsync()
        {
            var m = await ErpApiClient.SyncMastersAsync(_comType);
            using (var db = Open())
            {
                foreach (var b in m.Branches)
                    Exec(db, @"INSERT INTO branch (id, company_id, name, code, address, goodsflow_center_code, sort_order, is_active)
                        VALUES (@id,@co,@nm,@cd,@ad,@gf,@so,@ac)
                        ON DUPLICATE KEY UPDATE company_id=@co, name=@nm, code=@cd, address=@ad,
                         goodsflow_center_code=@gf, sort_order=@so, is_active=@ac, updated_at=NOW()",
                        p => { p("@id", b.Id); p("@co", b.CompanyId); p("@nm", b.Name); p("@cd", (object)b.Code ?? DBNull.Value);
                               p("@ad", (object)b.Address ?? DBNull.Value); p("@gf", (object)b.GoodsflowCenterCode ?? DBNull.Value);
                               p("@so", b.SortOrder); p("@ac", b.IsActive ? 1 : 0); });
                foreach (var pl in m.Plants)
                    Exec(db, @"INSERT INTO plant (id, company_id, branch_id, name, business_number, address, sort_order, is_active)
                        VALUES (@id,@co,@br,@nm,@bn,@ad,@so,@ac)
                        ON DUPLICATE KEY UPDATE company_id=@co, branch_id=@br, name=@nm, business_number=@bn,
                         address=@ad, sort_order=@so, is_active=@ac, updated_at=NOW()",
                        p => { p("@id", pl.Id); p("@co", pl.CompanyId); p("@br", pl.BranchId); p("@nm", pl.Name);
                               p("@bn", (object)pl.BusinessNumber ?? DBNull.Value); p("@ad", (object)pl.Address ?? DBNull.Value);
                               p("@so", pl.SortOrder); p("@ac", pl.IsActive ? 1 : 0); });
                foreach (var sh in m.SlaughterHouses)
                    Exec(db, @"INSERT INTO slaughter_house (id, company_id, name, business_number, address, sort_order, is_active)
                        VALUES (@id,@co,@nm,@bn,@ad,@so,@ac)
                        ON DUPLICATE KEY UPDATE company_id=@co, name=@nm, business_number=@bn, address=@ad,
                         sort_order=@so, is_active=@ac, updated_at=NOW()",
                        p => { p("@id", sh.Id); p("@co", sh.CompanyId); p("@nm", sh.Name);
                               p("@bn", (object)sh.BusinessNumber ?? DBNull.Value); p("@ad", (object)sh.Address ?? DBNull.Value);
                               p("@so", sh.SortOrder); p("@ac", sh.IsActive ? 1 : 0); });
            }
        }

        /// <summary>품목보고번호 동기화 — production_report_number 교체(회사분 삭제 후 삽입).</summary>
        public async Task SyncReportNumbersAsync()
        {
            var list = await ErpApiClient.SyncReportNumbersAsync(_comType);
            var co = ErpApiClient.ResolveCompanyId(_comType);
            // 트랜잭션으로 묶음 — 품목보고번호는 수천~1만여 건이라, autocommit 한 건씩 넣으면 커밋마다 디스크 fsync 가
            //   생겨 느린 라벨 PC 에서 시작 동기화가 수 분~수십 분 멈춘 듯 보인다. products 동기화와 같은 단일 커밋.
            using (var db = Open())
            using (var tx = db.BeginTransaction())
            {
                using (var del = new MySqlCommand("DELETE FROM production_report_number WHERE company_id=@co", db, tx))
                { del.Parameters.AddWithValue("@co", co); del.ExecuteNonQuery(); }
                foreach (var r in list)
                    Exec(db, @"INSERT INTO production_report_number
                        (company_id, product_code, plant_id, fa_code, mm_no, report_number)
                        VALUES (@co,@pc,@pl,@fa,@mm,@rn)",
                        p => { p("@co", co); p("@pc", r.ProductCode); p("@pl", (object)r.PlantId ?? DBNull.Value);
                               p("@fa", (object)r.FaCode ?? DBNull.Value); p("@mm", (object)r.MmNo ?? DBNull.Value);
                               p("@rn", r.ReportNumber); }, tx);
                tx.Commit();
            }
        }

        /// <summary>발급 시 품목보고번호 조회 — (제품코드,가공장). 가공장 전용 우선, 없으면 공통(null).</summary>
        public string ResolveReportNumber(string productCode, int plantId)
        {
            using (var db = Open())
            using (var cmd = new MySqlCommand(@"SELECT report_number FROM production_report_number
                WHERE company_id=@co AND product_code=@pc AND (plant_id=@pl OR plant_id IS NULL)
                ORDER BY (plant_id=@pl) DESC LIMIT 1", db))
            {
                cmd.Parameters.AddWithValue("@co", ErpApiClient.ResolveCompanyId(_comType));
                cmd.Parameters.AddWithValue("@pc", productCode ?? "");
                cmd.Parameters.AddWithValue("@pl", plantId);
                var v = cmd.ExecuteScalar();
                return v == null || v == DBNull.Value ? "" : v.ToString();
            }
        }

        /// <summary>무항생·친환경 인증 동기화 — production_eco_certification 교체(회사분 삭제 후 삽입).</summary>
        public async Task SyncEcoCertificationsAsync()
        {
            var list = await ErpApiClient.SyncEcoCertificationsAsync(_comType);
            var co = ErpApiClient.ResolveCompanyId(_comType);
            // reportNumbers 와 같은 이유로 단일 트랜잭션(인증 건수는 적지만 같은 autocommit fsync 지연 패턴 예방).
            using (var db = Open())
            using (var tx = db.BeginTransaction())
            {
                using (var del = new MySqlCommand("DELETE FROM production_eco_certification WHERE company_id=@co", db, tx))
                { del.Parameters.AddWithValue("@co", co); del.ExecuteNonQuery(); }
                foreach (var e in list)
                    Exec(db, @"INSERT INTO production_eco_certification
                        (company_id, slaughter_house_id, slaughter_house_name, producer_name, address, cert_number, cert_item)
                        VALUES (@co,@shid,@shnm,@pn,@ad,@cn,@ci)",
                        p => { p("@co", co); p("@shid", (object)e.SlaughterHouseId ?? DBNull.Value);
                               p("@shnm", (object)e.SlaughterHouseName ?? DBNull.Value); p("@pn", (object)e.ProducerName ?? DBNull.Value);
                               p("@ad", (object)e.Address ?? DBNull.Value); p("@cn", (object)e.CertNumber ?? DBNull.Value);
                               p("@ci", (object)e.CertItem ?? DBNull.Value); }, tx);
                tx.Commit();
            }
        }

        /// <summary>공동라벨(무항생/친환경 인증) 동기화 — common_label_resolved 교체(회사분 삭제 후 삽입).
        /// 회사×농가(partner_company_id)×지점(branch_id)별 4값. 인쇄 때 아이템 농가코드+지점으로 조인.
        /// collation 은 production_stock(utf8_general_ci)과 맞춰 조인 시 'Illegal mix of collations' 를 피한다.</summary>
        public async Task SyncCommonLabelsAsync()
        {
            List<CommonLabelDto> list;
            try { list = await ErpApiClient.SyncCommonLabelsAsync(_comType); }
            catch (ErpApiException _ex) when (_ex.StatusCode == 404)
            {
                // ACC 가 common-labels 엔드포인트 미배포(C# 가 백엔드보다 앞선 과도기). 전체 RunFullSync 가
                //   죽어 장비가 안 뜨는 것을 막기 위해 건너뛴다(기존 로컬 common_label_resolved 유지). ACC 배포 후 다음 동기화에 채워짐.
                RepoLog("SyncCommonLabels: ACC 404(엔드포인트 미배포) — 건너뜀");
                return;
            }
            var co = ErpApiClient.ResolveCompanyId(_comType);
            using (var db = Open())
            {
                // 로컬 미러 테이블이 없을 수 있음(스키마 미적용 PC) — 없으면 생성(production_closing 패턴).
                using (var ct = new MySqlCommand(
                    @"CREATE TABLE IF NOT EXISTS common_label_resolved (
                        id BIGINT NOT NULL AUTO_INCREMENT, company_id VARCHAR(36) NOT NULL,
                        partner_company_id VARCHAR(36) NULL, branch_id INT NULL,
                        cert_number VARCHAR(200) NULL, cert_item VARCHAR(200) NULL,
                        producer_name VARCHAR(200) NULL, address VARCHAR(300) NULL,
                        PRIMARY KEY (id), KEY idx_common_label_lookup (company_id, partner_company_id, branch_id)
                      ) ENGINE=InnoDB DEFAULT CHARSET=utf8 COLLATE=utf8_general_ci", db))
                { ct.ExecuteNonQuery(); }

                using (var tx = db.BeginTransaction())
                {
                    using (var del = new MySqlCommand("DELETE FROM common_label_resolved WHERE company_id=@co", db, tx))
                    { del.Parameters.AddWithValue("@co", co); del.ExecuteNonQuery(); }
                    foreach (var e in list)
                        Exec(db, @"INSERT INTO common_label_resolved
                            (company_id, partner_company_id, branch_id, cert_number, cert_item, producer_name, address)
                            VALUES (@co,@pc,@br,@cn,@ci,@pn,@ad)",
                            p => { p("@co", co); p("@pc", (object)e.PartnerCompanyId ?? DBNull.Value);
                                   p("@br", e.BranchId); p("@cn", (object)e.CertNumber ?? DBNull.Value);
                                   p("@ci", (object)e.CertItem ?? DBNull.Value); p("@pn", (object)e.ProducerName ?? DBNull.Value);
                                   p("@ad", (object)e.Address ?? DBNull.Value); }, tx);
                    tx.Commit();
                }
            }
        }

        /// <summary>
        /// 인쇄 시 무항생 인증 조회 — 도축장명 우선 매칭, 없으면 회사 공통(도축장 미지정). 미존재면 null.
        /// </summary>
        public EcoCertificationDto ResolveEcoCertification(string slaughterHouseName)
        {
            using (var db = Open())
            using (var cmd = new MySqlCommand(@"SELECT slaughter_house_id, slaughter_house_name, producer_name, address, cert_number, cert_item
                FROM production_eco_certification
                WHERE company_id=@co AND (slaughter_house_name=@sh OR slaughter_house_id IS NULL)
                ORDER BY (slaughter_house_name=@sh) DESC LIMIT 1", db))
            {
                cmd.Parameters.AddWithValue("@co", ErpApiClient.ResolveCompanyId(_comType));
                cmd.Parameters.AddWithValue("@sh", slaughterHouseName ?? "");
                using (var r = cmd.ExecuteReader())
                {
                    if (!r.Read()) return null;
                    return new EcoCertificationDto {
                        SlaughterHouseId = r.IsDBNull(0) ? (int?)null : r.GetInt32(0),
                        SlaughterHouseName = r.IsDBNull(1) ? null : r.GetString(1),
                        ProducerName = r.IsDBNull(2) ? null : r.GetString(2),
                        Address = r.IsDBNull(3) ? null : r.GetString(3),
                        CertNumber = r.IsDBNull(4) ? null : r.GetString(4),
                        CertItem = r.IsDBNull(5) ? null : r.GetString(5) };
                }
            }
        }

        /// <summary>
        /// 발급 제품 기초정보 로드 — 레거시 mc_product(단가)·mc_productpart(생산제한)·mc_period(소비기한일수) 조인 대체.
        /// product_type(회사×제품코드) 에서 단가/생산제한/소비기한일수, production_stock 에서 (생산일×제품×개체) 이미 생산수를 읽는다.
        /// 제품이 new_erp 에 없으면 false(호출부에서 "제품이 조회되지 않습니다" 처리).
        /// </summary>
        public bool LoadProductBasics(string productCode, string producedDate, string traceNumber,
            out string unitCost, out int prodQtyLimit, out int producedCount, out int shelfLifeDays)
        {
            unitCost = ""; prodQtyLimit = 0; producedCount = 0; shelfLifeDays = 0;
            var co = ErpApiClient.ResolveCompanyId(_comType);
            var pd = ToIsoDate(producedDate);
            using (var db = Open())
            {
                using (var cmd = new MySqlCommand(@"SELECT latest_unit_cost, production_quantity, shelf_life_days
                    FROM product_type WHERE company_id=@co AND product_type_code=@pc LIMIT 1", db))
                {
                    cmd.Parameters.AddWithValue("@co", co);
                    cmd.Parameters.AddWithValue("@pc", productCode ?? "");
                    using (var r = cmd.ExecuteReader())
                    {
                        if (!r.Read()) return false; // 제품 미존재
                        unitCost = r.IsDBNull(0) ? "0" : Convert.ToString(r.GetDecimal(0));
                        prodQtyLimit = r.IsDBNull(1) ? 0 : r.GetInt32(1);
                        shelfLifeDays = r.IsDBNull(2) ? 0 : r.GetInt32(2);
                    }
                }
                using (var cmd = new MySqlCommand(@"SELECT COUNT(*) FROM production_stock
                    WHERE company_id=@co AND produced_date=@pd AND product_code=@pc
                      AND (@tr='' OR trace_number=@tr) AND delete_flag=0", db))
                {
                    cmd.Parameters.AddWithValue("@co", co);
                    cmd.Parameters.AddWithValue("@pd", pd);
                    cmd.Parameters.AddWithValue("@pc", productCode ?? "");
                    cmd.Parameters.AddWithValue("@tr", traceNumber ?? "");
                    producedCount = Convert.ToInt32(cmd.ExecuteScalar());
                }
            }
            return true;
        }

        /// <summary>
        /// 기본생산 부위 스펙 동기화 — 회사×지점×등급의 '생산할 부위'+보관형태를 로컬 product_basic_list 로 교체(회사분 삭제 후 삽입).
        /// 라벨 화면이 부위 버튼을 지점×등급 스펙과 대조해 '스펙에 없거나 보관형태가 다른' 부위를 회색 처리하는 데 쓴다.
        /// </summary>
        public async Task<int> SyncBasicPartsAsync()
        {
            var list = await ErpApiClient.SyncBasicPartsAsync(_comType);
            var co = ErpApiClient.ResolveCompanyId(_comType);
            using (var db = Open())
            {
                // 로컬 미러 테이블이 없을 수 있음(스키마 미적용 PC) — 없으면 생성해 크래시/로딩정지 방지.
                using (var ct = new MySqlCommand(
                    @"CREATE TABLE IF NOT EXISTS product_basic_list (
                        id BIGINT NOT NULL AUTO_INCREMENT, company_id VARCHAR(36) NOT NULL,
                        branch_id INT NULL, grade VARCHAR(20) NOT NULL, part_code VARCHAR(3) NOT NULL,
                        storage_type VARCHAR(20) NOT NULL, PRIMARY KEY (id),
                        KEY idx_basic_list_lookup (company_id, grade, branch_id, part_code)
                      ) ENGINE=InnoDB DEFAULT CHARSET=utf8 COLLATE=utf8_general_ci", db))
                { ct.ExecuteNonQuery(); }

                // 삭제+삽입을 한 트랜잭션으로 — 수천 건도 커밋 1회라 빠르다(건별 autocommit 방지).
                using (var tx = db.BeginTransaction())
                {
                    using (var del = new MySqlCommand("DELETE FROM product_basic_list WHERE company_id=@co", db, tx))
                    { del.Parameters.AddWithValue("@co", co); del.ExecuteNonQuery(); }
                    foreach (var b in list)
                        Exec(db, @"INSERT INTO product_basic_list (company_id, branch_id, grade, part_code, storage_type)
                            VALUES (@co,@br,@gr,@pc,@st)",
                            p => { p("@co", co); p("@br", (object)b.BranchId ?? DBNull.Value);
                                   p("@gr", b.Grade); p("@pc", b.PartCode); p("@st", b.StorageType); }, tx);
                    tx.Commit();
                }
            }
            return list.Count;
        }

        /// <summary>
        /// 생산예약(요청제품) 동기화 — 선택 생산일의 예약(부위+보관형태)을 로컬 production_reservation 으로 교체
        /// (회사×그 생산일분 삭제 후 삽입). 라벨 화면이 '기본생산 스펙 ∪ 예약'을 일반색 대상으로 삼는다.
        /// </summary>
        public async Task<int> SyncReservationsAsync(string productionDate)
        {
            var iso = ToIsoDate(productionDate);
            var list = await ErpApiClient.SyncReservationsAsync(_comType, iso);
            var co = ErpApiClient.ResolveCompanyId(_comType);
            using (var db = Open())
            {
                // 로컬 미러 테이블이 없을 수 있음(스키마 미적용 PC) — 없으면 생성.
                using (var ct = new MySqlCommand(
                    @"CREATE TABLE IF NOT EXISTS production_reservation (
                        id BIGINT NOT NULL AUTO_INCREMENT, company_id VARCHAR(36) NOT NULL,
                        branch_id INT NULL, production_date DATE NOT NULL, grade VARCHAR(20) NOT NULL,
                        part_code VARCHAR(3) NOT NULL, storage_type VARCHAR(20) NOT NULL, PRIMARY KEY (id),
                        KEY idx_reservation_lookup (company_id, production_date, grade, branch_id, part_code)
                      ) ENGINE=InnoDB DEFAULT CHARSET=utf8 COLLATE=utf8_general_ci", db))
                { ct.ExecuteNonQuery(); }

                using (var tx = db.BeginTransaction())
                {
                    using (var del = new MySqlCommand(
                        "DELETE FROM production_reservation WHERE company_id=@co AND production_date=@pd", db, tx))
                    { del.Parameters.AddWithValue("@co", co); del.Parameters.AddWithValue("@pd", iso); del.ExecuteNonQuery(); }
                    foreach (var r in list)
                        Exec(db, @"INSERT INTO production_reservation (company_id, branch_id, production_date, grade, part_code, storage_type)
                            VALUES (@co,@br,@pd,@gr,@pc,@st)",
                            p => { p("@co", co); p("@br", (object)r.BranchId ?? DBNull.Value); p("@pd", iso);
                                   p("@gr", r.Grade); p("@pc", r.PartCode); p("@st", r.StorageType); }, tx);
                    tx.Commit();
                }
            }
            return list.Count;
        }

        /// <summary>제품 마스터 동기화 — 회사분 교체 후 product_type 삽입(발급 선택 목록). 서버에서 삭제/비활성된
        /// 제품이 로컬에 남아 계속 선택되지 않도록 회사분을 비우고 다시 채운다(보고번호/기본부위 동기화와 동일).</summary>
        public async Task<int> SyncProductsAsync()
        {
            var list = await ErpApiClient.SyncProductsAsync(_comType);
            var co = ErpApiClient.ResolveCompanyId(_comType);
            using (var db = Open())
            using (var tx = db.BeginTransaction())
            {
                // product_type 은 로컬 캐시라 FK 없음 — 회사분 삭제 안전. 제품 피드는 전체 집합을 반환한다.
                using (var del = new MySqlCommand("DELETE FROM product_type WHERE company_id=@co", db, tx))
                { del.Parameters.AddWithValue("@co", co); del.ExecuteNonQuery(); }
                foreach (var pr in list)
                {
                    Exec(db, @"INSERT INTO product_type
                        (id, company_id, product_type_code, name, primary_label_product_name, part_code, part_name, grade_code, grade_label, storage_type,
                         livestock_type, livestock_kind, sort_order, is_active, tax_type, latest_unit_cost,
                         production_quantity, deduction_weight_kg, shelf_life_days, part_type)
                        VALUES (@id,@co,@code,@nm,@plname,@partcode,@partname,@gc,@gl,@st,@lt,@lk,@so,1,'',@uc,@pq,@dw,@sld,@pt)
                        ON DUPLICATE KEY UPDATE name=@nm, primary_label_product_name=@plname, part_code=@partcode, part_name=@partname, grade_code=@gc, grade_label=@gl, storage_type=@st,
                         livestock_type=@lt, livestock_kind=@lk, sort_order=@so, latest_unit_cost=@uc,
                         production_quantity=@pq, deduction_weight_kg=@dw, shelf_life_days=@sld, part_type=@pt, updated_at=NOW()",
                        p => {
                            // ProductDto 엔 id 가 없으니 code 기반 임시 id(음수 해시) — ERP id 는 발급 시 미사용.
                            p("@id", -Math.Abs((_comType + ":" + pr.ProductTypeCode).GetHashCode()));
                            p("@co", ErpApiClient.ResolveCompanyId(_comType)); p("@code", pr.ProductTypeCode);
                            p("@nm", pr.Name); p("@plname", (object)pr.PrimaryLabelProductName ?? DBNull.Value); p("@partcode", (object)pr.PartCode ?? DBNull.Value);
                            p("@partname", (object)pr.PartName ?? DBNull.Value); // 부위명(product_part.part_name) — 라벨 성별/부위칸·production_stock.part_name 보강용
                            p("@gc", pr.GradeCode); p("@gl", pr.GradeLabel); p("@st", pr.StorageType);
                            p("@lt", pr.LivestockType); p("@lk", pr.LivestockKind); p("@so", (object)pr.SortOrder ?? 0);
                            p("@uc", (object)pr.LatestUnitCost ?? DBNull.Value);
                            p("@pq", (object)pr.ProductionQuantity ?? DBNull.Value);
                            p("@dw", (object)pr.DeductionWeightKg ?? DBNull.Value);
                            p("@sld", (object)pr.ShelfLifeDays ?? DBNull.Value);
                            p("@pt", (object)pr.PartType ?? DBNull.Value);
                        }, tx);
                }
                tx.Commit();
            }
            return list.Count;
        }

        // ================= 발급(쓰기): new_erp 로컬 → 새 ERP =================

        /// <summary>
        /// 라벨 발급 — 로컬 new_erp 에 먼저 기록(pending)하고 새 ERP 로 전송. 성공 시 erp id 저장·synced.
        /// 오프라인/실패면 pending 유지(나중에 PushPendingAsync 로 재전송, 바코드 멱등).
        /// </summary>
        public async Task<long> IssueLabelAsync(IssueRequest req)
        {
            long localStockId, localLabelId;
            using (var db = Open())
            using (var tx = db.BeginTransaction())
            {
                localStockId = ExecReturnId(db, tx, @"INSERT INTO production_stock
                    (company_id, source_domain, source_item_id, raw_meat_record_id, trace_number, production_no, production_group, processor_company_id,
                     product_code, barcode, weight, produced_date, plant_id, branch_id, quantity, current_status,
                     shelf_life_days_snapshot, expires_at, product_report_code_snapshot, age_months,
                     counterparty_legacy_code, carcass_no, b_grade_flag, byproduct_flag, memo, sync_status)
                    VALUES (@co,'production-label',@pno,@rm,
                     (select trace_number from production_order_detail where id=@rm limit 1),@pno,@pg,@pc,@prc,@bc,@wt,@pd,@pl,
                     (select branch_id from plant where id=@pl limit 1),1,'in_stock',@sld,@exp,@rpt,@age,@cpc,@cno,@bg,@bf,'production label issue','pending')",
                    p => {
                        p("@co", ErpApiClient.ResolveCompanyId(req.ComType)); p("@rm", req.RawMeatRecordId);
                        p("@pno", (object)req.ProductionNo ?? DBNull.Value); // 가공번호
                        p("@pg", string.IsNullOrEmpty(req.ProductionGroup) ? "자체생산" : req.ProductionGroup); p("@pc", (object)req.ProcessorCompanyId ?? DBNull.Value);
                        p("@prc", req.ProductCode); p("@bc", req.Barcode); p("@wt", req.WeightKg);
                        p("@pd", req.ProducedDate); p("@pl", req.PlantId); // branch_id 는 plant 에서 조회(위 서브쿼리)
                        p("@sld", (object)req.ShelfLifeDays ?? DBNull.Value); p("@exp", (object)req.ExpirationDate ?? DBNull.Value);
                        p("@rpt", (object)req.ProductReportCode ?? DBNull.Value); p("@age", (object)req.AgeMonths ?? DBNull.Value);
                        p("@cpc", (object)req.CounterpartyCode ?? DBNull.Value); p("@cno", (object)req.CarcassNo ?? DBNull.Value);
                        p("@bg", (req.BGradeFlag == true) ? 1 : 0);   // B급(하자) 플래그 — ERP 와 동일하게 로컬에도 기록
                        p("@bf", (req.ByproductFlag == true) ? 1 : 0); // 부산물 플래그
                    });
                // ERP 발급과 동일하게 로컬 행도 마스터에서 보강 — 제품마스터(product_type)·작업지시 상세(production_order_detail).
                //   레거시/신규ERP 처럼 품목명·등급·보관·월령·육질등급 등 NULL 칼럼을 채운다(라벨/목록 완전성).
                Exec(db, @"UPDATE production_stock s
                    LEFT JOIN product_type pt ON pt.company_id=s.company_id AND pt.product_type_code=s.product_code
                    LEFT JOIN production_order_detail d ON d.id=s.raw_meat_record_id
                    SET s.product_name     = COALESCE(s.product_name, pt.name),
                        s.grade_code       = COALESCE(s.grade_code, pt.grade_code),
                        s.grade_label      = COALESCE(s.grade_label, pt.grade_label),
                        s.livestock_type   = COALESCE(s.livestock_type, pt.livestock_type),
                        s.livestock_kind   = COALESCE(s.livestock_kind, pt.livestock_kind),
                        s.age_month_from   = COALESCE(s.age_month_from, pt.age_month_from),
                        s.age_month_to     = COALESCE(s.age_month_to, pt.age_month_to),
                        s.storage_type     = COALESCE(s.storage_type, pt.storage_type),
                        s.part_name        = COALESCE(s.part_name, pt.part_name),
                        s.yield_grade      = COALESCE(s.yield_grade, d.yield_grade),
                        s.maturity_grade   = COALESCE(s.maturity_grade, d.maturity),
                        s.meat_color_grade = COALESCE(s.meat_color_grade, d.meat_color),
                        s.texture_grade    = COALESCE(s.texture_grade, d.texture),
                        s.carcass_number   = COALESCE(s.carcass_number, d.carcass_number)
                    WHERE s.id=@id",
                    p => { p("@id", localStockId); }, tx);
                localLabelId = ExecReturnId(db, tx, @"INSERT INTO production_label
                    (company_id, stock_item_id, raw_meat_record_id, production_group, processor_company_id,
                     product_code, barcode, weight, produced_date, issued_by, issued_at, sync_status)
                    VALUES (@co,@si,@rm,@pg,@pc,@prc,@bc,@wt,@pd,@ib,NOW(),'pending')",
                    p => {
                        p("@co", ErpApiClient.ResolveCompanyId(req.ComType)); p("@si", localStockId); p("@rm", req.RawMeatRecordId);
                        p("@pg", string.IsNullOrEmpty(req.ProductionGroup) ? "자체생산" : req.ProductionGroup); p("@pc", (object)req.ProcessorCompanyId ?? DBNull.Value);
                        p("@prc", req.ProductCode); p("@bc", req.Barcode); p("@wt", req.WeightKg);
                        p("@pd", req.ProducedDate); p("@ib", (object)req.IssuedBy ?? DBNull.Value);
                    });
                if (req.ProvisionalUnitCost.HasValue)
                    Exec(db, @"INSERT INTO production_stock_cost (company_id, stock_item_id, production_unit_cost, production_amount)
                        VALUES (@co,@si,@uc,@amt) ON DUPLICATE KEY UPDATE production_unit_cost=@uc, production_amount=@amt",
                        p => { p("@co", ErpApiClient.ResolveCompanyId(req.ComType)); p("@si", localStockId);
                               p("@uc", req.ProvisionalUnitCost.Value);
                               p("@amt", req.ProvisionalUnitCost.Value * (decimal.TryParse(req.WeightKg, out var w) ? w : 0m)); }, tx);
                tx.Commit();
            }

            // 새 ERP 전송 → 성공 시 erp id 저장/synced.
            try
            {
                var res = await ErpApiClient.IssueLabelAsync(req);
                if (res != null && res.Success)
                {
                    MarkSynced(localStockId, localLabelId, res.StockItemId, res.LabelId);
                    // 최초생산일(라벨 제조일) — 서버가 계산한 값을 로컬 미러 행에 반영. 제품변환 산출물은 투입 짝갈비 생산일이라
                    //   produced_date(찍은날)와 다르다. 인쇄(PrintExample)가 제조일=COALESCE(shelf_life_start_date, produced_date)로 읽는다.
                    //   비어오면(멱등 재발급 등) 건드리지 않는다.
                    if (!string.IsNullOrWhiteSpace(res.ShelfLifeStartDate))
                    {
                        string _sls = res.ShelfLifeStartDate.Length >= 10 ? res.ShelfLifeStartDate.Substring(0, 10) : res.ShelfLifeStartDate;
                        using (var db2 = Open())
                            Exec(db2, "UPDATE production_stock SET shelf_life_start_date=@sls WHERE id=@id",
                                add => { add("@sls", _sls); add("@id", localStockId); });
                    }
                }
            }
            catch (ErpApiException _ex)
            {
                // 오프라인/실패 — pending 유지, PushPendingAsync 로 재시도. 4xx(400/404 등)는 재시도해도
                //   계속 실패하는 영구오류이므로 상태코드를 함께 남겨 반복 실패가 log.txt 에 드러나게 한다.
                RepoLog($"발급 전송 실패(pending 유지): barcode={req.Barcode} status={_ex.StatusCode} body={_ex.ResponseBody}");
            }
            return localLabelId;
        }

        /// <summary>미전송(pending) 발급분을 새 ERP 로 재전송(오프라인 복구). 바코드 멱등이라 안전.</summary>
        public async Task PushPendingAsync()
        {
            var pending = new List<(long stockId, long labelId, IssueRequest req)>();
            // ★ 현재 회사(com_type)의 pending 만 재전송한다. 회사 필터가 없으면 오프라인 중 발급한 타회사 pending 을
            //   사용자가 회사 전환 후 현재 회사로 잘못 재전송(교차회사 오귀속)하게 된다.
            var currentCompany = ErpApiClient.ResolveCompanyId(_comType);
            using (var db = Open())
            using (var cmd = new MySqlCommand(@"SELECT s.id, l.id, s.barcode, s.raw_meat_record_id, s.product_code,
                        s.weight, DATE_FORMAT(s.produced_date,'%Y-%m-%d'), s.plant_id, s.processor_company_id,
                        s.shelf_life_days_snapshot, DATE_FORMAT(s.expires_at,'%Y-%m-%d'), s.product_report_code_snapshot, s.age_months,
                        s.counterparty_legacy_code, s.carcass_no
                    FROM production_stock s JOIN production_label l ON l.stock_item_id=s.id
                    WHERE s.sync_status='pending' AND s.company_id=@co", db))
            {
                cmd.Parameters.AddWithValue("@co", currentCompany);
                using (var r = cmd.ExecuteReader())
                    while (r.Read())
                        pending.Add((r.GetInt64(0), r.GetInt64(1), new IssueRequest {
                            ComType=_comType, Barcode=r.GetString(2), RawMeatRecordId=r.GetInt32(3), ProductCode=r.GetString(4),
                            WeightKg=r.GetDecimal(5).ToString(), ProducedDate=r.IsDBNull(6)?null:r.GetString(6),
                            PlantId=r.IsDBNull(7)?0:r.GetInt32(7), ProcessorCompanyId=r.IsDBNull(8)?null:r.GetString(8),
                            ShelfLifeDays=r.IsDBNull(9)?(int?)null:r.GetInt32(9), ExpirationDate=r.IsDBNull(10)?null:r.GetString(10),
                            ProductReportCode=r.IsDBNull(11)?null:r.GetString(11), AgeMonths=r.IsDBNull(12)?(int?)null:r.GetInt32(12),
                            CounterpartyCode=r.IsDBNull(13)?null:r.GetString(13), CarcassNo=r.IsDBNull(14)?null:r.GetString(14) }));
            }

            foreach (var it in pending)
                try {
                    var res = await ErpApiClient.IssueLabelAsync(it.req);
                    if (res != null && res.Success) MarkSynced(it.stockId, it.labelId, res.StockItemId, res.LabelId);
                } catch (ErpApiException _ex) { RepoLog($"발급 재전송 실패: barcode={it.req.Barcode} status={_ex.StatusCode} body={_ex.ResponseBody}"); }

            // 삭제 pending 재전송(오프라인 중 삭제된 라벨) — 레거시 mc_productiondelete 재시도 대응
            var delPending = new List<(string barcode, string reason, string by)>();
            using (var db = Open())
            using (var cmd = new MySqlCommand(@"SELECT barcode, delete_reason, deleted_by
                    FROM production_label WHERE sync_status='delete_pending' AND company_id=@co", db))
            {
                cmd.Parameters.AddWithValue("@co", currentCompany);
                using (var r = cmd.ExecuteReader())
                    while (r.Read())
                        delPending.Add((r.GetString(0), r.IsDBNull(1) ? null : r.GetString(1), r.IsDBNull(2) ? null : r.GetString(2)));
            }

            foreach (var d in delPending)
                try {
                    await ErpApiClient.DeleteLabelAsync(_comType, d.barcode, d.reason, d.by);
                    MarkDeleteSynced(d.barcode);
                } catch (ErpApiException _ex) { RepoLog($"삭제 재전송 실패: barcode={d.barcode} status={_ex.StatusCode} body={_ex.ResponseBody}"); }
        }

        /// <summary>냉동전환 — 로컬 갱신 + 새 ERP 전송(바코드 기준). productCode 지정 시 바코드는 그대로 두고
        ///   product_code 만 그 값(같은 제품의 냉동 변형)으로 교체. 빈값이면 기존 코드 유지(COALESCE/NULLIF).</summary>
        public async Task ConvertFrozenAsync(string barcode, string productCode = null)
        {
            using (var db = Open())
                Exec(db, "UPDATE production_stock SET production_group='냉동변환', storage_type='frozen', product_code=COALESCE(NULLIF(@pc,''), product_code), updated_at=NOW() WHERE barcode=@bc",
                    p => { p("@bc", barcode); p("@pc", (object)productCode ?? DBNull.Value); });
            try { await ErpApiClient.ConvertFrozenAsync(_comType, barcode, productCode); }
            catch (ErpApiException _ex) { RepoLog($"냉동전환 전송 실패: barcode={barcode} status={_ex.StatusCode} body={_ex.ResponseBody}"); }
        }

        /// <summary>변환대상 제품 동기화 — ACC에서 그날 냉동변환/제품변환 대상을 받아 로컬 production_stock 에 upsert.
        ///   타 PC 에서 발급돼 로컬에 없던 제품도 변환·인쇄할 수 있게 한다(로컬은 그 PC 발급분만 있었음).
        ///   production_group=변환유형으로 표시(목록 필터 기준). 변환 전이라 storage_type 은 삽입 시 'chilled'.
        ///   기존 로컬행(그 PC 발급분)은 변환유형만 표시 갱신, 없던 건 ACC 값으로 삽입(erp_stock_item_id 기준 멱등).</summary>
        public async Task<int> SyncConversionProductsAsync(string conversionType, string conversionDate)
        {
            var list = await ErpApiClient.SyncConversionProductsAsync(_comType, conversionType, conversionDate);
            int n = 0;
            using (var db = Open())
            using (var tx = db.BeginTransaction())
            {
                foreach (var row in list)
                {
                    // expires_at 은 ACC 가 timestamptz('2027-01-28 00:00:00+09')로 줄 수 있어 MySQL DATETIME 이 거부
                    //   ("Incorrect datetime value" → 동기화 트랜잭션 전체 롤백). 날짜(YYYY-MM-DD) 10자리만 취해 넣는다.
                    string _expClean = (row.ExpiresAt != null && row.ExpiresAt.Length >= 10) ? row.ExpiresAt.Substring(0, 10) : row.ExpiresAt;
                    // 최초생산일 — 라벨 제조일 소스. 서버가 'YYYY-MM-DD'(to_char)로 주지만 혹시 모를 tz 꼬리 방지로 10자리만.
                    string _slsClean = (row.ShelfLifeStartDate != null && row.ShelfLifeStartDate.Length >= 10) ? row.ShelfLifeStartDate.Substring(0, 10) : row.ShelfLifeStartDate;
                    // 이미 로컬에 있으면(그 PC 발급분 등) 변환대상 표식만 갱신. production_group 은 건드리지 않는다
                    //   (변환 전 대상은 '자체생산'; '냉동변환'은 실제 냉동 버튼으로 변환 완료됐을 때만 들어가야 '완료' 판정이 맞다).
                    // product_code 도 ACC 현재값으로 갱신 — 냉동변환 확정 시 바코드는 그대로 두고 product_code 만 냉동 변형으로
                    //   바뀌므로(서버), 로컬도 따라가야 제품코드/품명이 변환 후 값으로 보인다. 빈값이면 기존 유지(COALESCE/NULLIF).
                    // product_code + 라벨 인쇄 필드(등급/도체/개월령/품목보고번호/업체코드/개체링크/보관/유통기한)도 ACC 현재값으로 갱신.
                    //   동기화분(타 PC 발급)도 라벨에 비지 않게. 빈값/NULL 이면 COALESCE 로 기존 유지(지우지 않음).
                    Exec(db, @"UPDATE production_stock
                               SET product_code=COALESCE(NULLIF(@pc,''), product_code),
                                   storage_conversion_type=@sct, conversion_status=@cs,
                                   conversion_requested_date=@crd,
                                   shelf_life_start_date=COALESCE(NULLIF(@sls,''), shelf_life_start_date),
                                   grade_label=COALESCE(NULLIF(@gl,''), grade_label),
                                   carcass_no=COALESCE(NULLIF(@cno,''), carcass_no),
                                   age_months=COALESCE(@am, age_months),
                                   product_report_code_snapshot=COALESCE(NULLIF(@prc,''), product_report_code_snapshot),
                                   counterparty_legacy_code=COALESCE(NULLIF(@cplc,''), counterparty_legacy_code),
                                   raw_meat_record_id=COALESCE(@rmr, raw_meat_record_id),
                                   storage_type=COALESCE(NULLIF(@st,''), storage_type),
                                   expires_at=COALESCE(NULLIF(@exp,''), expires_at),
                                   gender=COALESCE(NULLIF(@gd,''), gender),
                                   label_type_snapshot=COALESCE(NULLIF(@lts,''), label_type_snapshot),
                                   updated_at=NOW()
                               WHERE erp_stock_item_id=@erp", add =>
                    {
                        add("@pc", (object)row.ProductCode ?? DBNull.Value);
                        add("@sct", (object)row.StorageConversionType ?? DBNull.Value);
                        add("@cs", (object)row.ConversionStatus ?? DBNull.Value);
                        add("@crd", (object)row.ConversionRequestedDate ?? DBNull.Value);
                        add("@sls", (object)_slsClean ?? DBNull.Value);
                        add("@gl", (object)row.GradeLabel ?? DBNull.Value);
                        add("@cno", (object)row.CarcassNo ?? DBNull.Value);
                        add("@am", (object)row.AgeMonths ?? DBNull.Value);
                        add("@prc", (object)row.ProductReportCode ?? DBNull.Value);
                        add("@cplc", (object)row.CounterpartyLegacyCode ?? DBNull.Value);
                        add("@rmr", (object)row.RawMeatRecordId ?? DBNull.Value);
                        add("@st", (object)row.StorageType ?? DBNull.Value);
                        add("@exp", (object)_expClean ?? DBNull.Value);
                        add("@gd", (object)row.Gender ?? DBNull.Value);
                        add("@lts", (object)row.LabelTypeSnapshot ?? DBNull.Value);
                        add("@erp", row.ErpStockItemId);
                    }, tx);

                    // 없으면 ACC 값으로 삽입(변환 전 냉장).
                    Exec(db, @"INSERT INTO production_stock
                               (erp_stock_item_id, company_id, barcode, product_code, product_name, weight, trace_number,
                                produced_date, carcass_number, branch_id, plant_id, production_group, storage_type,
                                storage_conversion_type, conversion_status, conversion_requested_date, shelf_life_start_date, b_grade_flag,
                                production_no, grade_label, carcass_no, age_months, product_report_code_snapshot,
                                counterparty_legacy_code, raw_meat_record_id, expires_at, gender, label_type_snapshot,
                                delete_flag, quantity, sync_status, source_domain, created_at, updated_at)
                               SELECT @erp, @co, @bc, @pc, @pn, @wt, @tr, @pd, @cn, @br, @pl, @pg, COALESCE(NULLIF(@st,''),'chilled'),
                                      @sct, @cs, @crd, NULLIF(@sls,''), @bg, @pno, @gl, @cno, @am, @prc, @cplc, @rmr, NULLIF(@exp,''), @gd, @lts,
                                      0, 0, 'synced', 'production', NOW(), NOW()
                               FROM DUAL
                               WHERE NOT EXISTS (SELECT 1 FROM production_stock WHERE erp_stock_item_id=@erp)", add =>
                    {
                        add("@erp", row.ErpStockItemId);
                        add("@co", ErpApiClient.ResolveCompanyId(_comType));
                        add("@bc", (object)row.Barcode ?? DBNull.Value);
                        add("@pc", row.ProductCode);
                        add("@pn", (object)row.ProductName ?? DBNull.Value);
                        add("@wt", row.Weight);
                        add("@tr", (object)row.TraceNumber ?? DBNull.Value);
                        add("@pd", (object)row.ProducedDate ?? DBNull.Value);
                        add("@cn", (object)row.CarcassNumber ?? DBNull.Value);
                        add("@br", (object)(row.BranchId ?? 0));
                        add("@pl", (object)row.PlantId ?? DBNull.Value);
                        // 냉동변환 대상은 변환 전 원본이라 '자체생산'(냉동 버튼 때 '냉동변환'으로 바뀌며 '완료' 판정됨).
                        //   제품변환은 이미 산출된 제품이라 '제품변환'으로 넣어야 하단 목록(os_type=3, production_group='제품변환')에 뜬다.
                        add("@pg", conversionType == "제품변환" ? "제품변환" : "자체생산");
                        add("@st", (object)row.StorageType ?? DBNull.Value);
                        add("@sct", (object)row.StorageConversionType ?? DBNull.Value);
                        add("@cs", (object)row.ConversionStatus ?? DBNull.Value);
                        add("@crd", (object)row.ConversionRequestedDate ?? DBNull.Value);
                        add("@sls", (object)_slsClean ?? DBNull.Value);
                        add("@bg", row.BGradeFlag);
                        add("@pno", (object)row.ProductionNo ?? DBNull.Value);
                        // 라벨 인쇄 필드 — ACC 스냅샷.
                        add("@gl", (object)row.GradeLabel ?? DBNull.Value);
                        add("@cno", (object)row.CarcassNo ?? DBNull.Value);
                        add("@am", (object)row.AgeMonths ?? DBNull.Value);
                        add("@prc", (object)row.ProductReportCode ?? DBNull.Value);
                        add("@cplc", (object)row.CounterpartyLegacyCode ?? DBNull.Value);
                        add("@rmr", (object)row.RawMeatRecordId ?? DBNull.Value);
                        add("@exp", (object)_expClean ?? DBNull.Value);
                        add("@gd", (object)row.Gender ?? DBNull.Value);
                        add("@lts", (object)row.LabelTypeSnapshot ?? DBNull.Value);
                    }, tx);
                    n++;
                }
                tx.Commit();
            }
            return n;
        }

        /// <summary>라벨 삭제 — 로컬 소프트삭제 + 새 ERP 전송.</summary>
        public async Task DeleteLabelAsync(string barcode, string reason, string issuedBy)
        {
            using (var db = Open())
            {
                Exec(db, "UPDATE production_label SET deleted_at=NOW(), deleted_by=@by, delete_reason=@rs WHERE barcode=@bc AND deleted_at IS NULL",
                    p => { p("@bc", barcode); p("@by", (object)issuedBy ?? DBNull.Value); p("@rs", (object)reason ?? DBNull.Value); });
                Exec(db, "UPDATE production_stock SET current_status='disposed', delete_flag=1, updated_at=NOW() WHERE barcode=@bc",
                    p => p("@bc", barcode));
            }
            try
            {
                await ErpApiClient.DeleteLabelAsync(_comType, barcode, reason, issuedBy);
                MarkDeleteSynced(barcode);
            }
            catch (ErpApiException _ex)
            {
                // 오프라인/실패 — delete_pending 표시(레거시 server_transfer_fg='N' 대응). PushPendingAsync 로 재전송.
                RepoLog($"삭제 전송 실패(delete_pending 표시): barcode={barcode} status={_ex.StatusCode} body={_ex.ResponseBody}");
                using (var db = Open())
                    Exec(db, "UPDATE production_label SET sync_status='delete_pending' WHERE barcode=@bc", p => p("@bc", barcode));
            }
        }

        private void MarkDeleteSynced(string barcode)
        {
            using (var db = Open())
                Exec(db, "UPDATE production_label SET sync_status='synced' WHERE barcode=@bc", p => p("@bc", barcode));
        }

        // ================= 내부 헬퍼 =================

        private void MarkSynced(long localStockId, long localLabelId, int erpStockId, int erpLabelId)
        {
            using (var db = Open())
            {
                Exec(db, "UPDATE production_stock SET erp_stock_item_id=@e, sync_status='synced' WHERE id=@id",
                    p => { p("@e", erpStockId); p("@id", localStockId); });
                Exec(db, "UPDATE production_label SET erp_label_id=@e, sync_status='synced' WHERE id=@id",
                    p => { p("@e", erpLabelId); p("@id", localLabelId); });
            }
        }

        private static void Exec(MySqlConnection db, string sql, Action<Action<string, object>> bind, MySqlTransaction tx = null)
        {
            using (var cmd = new MySqlCommand(sql, db, tx))
            {
                bind((k, v) => cmd.Parameters.AddWithValue(k, v));
                cmd.ExecuteNonQuery();
            }
        }

        private static long ExecReturnId(MySqlConnection db, MySqlTransaction tx, string sql, Action<Action<string, object>> bind)
        {
            using (var cmd = new MySqlCommand(sql, db, tx))
            {
                bind((k, v) => cmd.Parameters.AddWithValue(k, v));
                cmd.ExecuteNonQuery();
                return cmd.LastInsertedId;
            }
        }
    }
}
