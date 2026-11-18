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
        public bool ResolveWorkOrderByTrace(string traceNumber, out int rawMeatRecordId, out int plantId, out int ageMonths)
        {
            rawMeatRecordId = 0; plantId = 0; ageMonths = 0;
            using (var db = Open())
            using (var cmd = new MySqlCommand(@"SELECT d.id, COALESCE(o.plant_id,0), COALESCE(d.months_of_age,0)
                FROM production_order_detail d LEFT JOIN production_order o ON o.id=d.id
                WHERE d.company_id=@co AND d.trace_number=@tr LIMIT 1", db))
            {
                cmd.Parameters.AddWithValue("@co", ErpApiClient.ResolveCompanyId(_comType));
                cmd.Parameters.AddWithValue("@tr", traceNumber ?? "");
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
            repo.SyncMastersAsync().GetAwaiter().GetResult();
            repo.SyncProductsAsync().GetAwaiter().GetResult();
            repo.SyncReportNumbersAsync().GetAwaiter().GetResult();
            repo.SyncEcoCertificationsAsync().GetAwaiter().GetResult();
            repo.SyncWorkOrdersAsync(productionDate).GetAwaiter().GetResult();
            // 기본생산 스펙은 부가기능(부위 버튼 회색). 실패(엔드포인트 미배포 404 등)해도 위 필수 동기화·앱 실행을
            //   막지 않도록 맨 뒤 + 개별 격리. 원인은 log.txt 로 남긴다.
            try { repo.SyncBasicPartsAsync().GetAwaiter().GetResult(); }
            catch (Exception ex) { RepoLog($"SyncBasicParts 실패(무시): {ex.Message}"); }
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

        /// <summary>날짜 변경 시 중량수정 동기화 — 선택 생산일의 중량 보정건을 새 ERP에서 받아 로컬 반영.</summary>
        public static int RunWeightEditSync(string localConn, string comType, string producedDate)
        {
            var repo = new NewErpRepository(localConn, comType);
            return repo.SyncWeightEditsAsync(producedDate).GetAwaiter().GetResult();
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
                         grade, gender, product_name, farmer_name, carcass_number, cold_weight, live_weight,
                         marbling, meat_color, texture, maturity, yield_grade, months_of_age, is_eco_friendly,
                         slaughter_date, judge_date)
                        VALUES (@id,@co,@br,@cp,@tr,@sh,@gr,@ge,@pn,@fn,@cn,@cw,@lw,@mb,@mc,@tx,@mt,@yg,@mo,@eco,@sd,@jd)
                        ON DUPLICATE KEY UPDATE company_id=@co, branch_id=@br, counterparty_company_id=@cp,
                         trace_number=@tr, slaughter_house=@sh, grade=@gr, gender=@ge, product_name=@pn,
                         farmer_name=@fn, carcass_number=@cn, cold_weight=@cw, live_weight=@lw, marbling=@mb,
                         meat_color=@mc, texture=@tx, maturity=@mt, yield_grade=@yg, months_of_age=@mo,
                         is_eco_friendly=@eco, slaughter_date=@sd, judge_date=@jd, updated_at=NOW()",
                        p => {
                            p("@id", w.RawMeatRecordId); p("@co", w.CompanyId); p("@br", (object)w.BranchId ?? DBNull.Value);
                            p("@cp", (object)w.CounterpartyCompanyId ?? DBNull.Value); p("@tr", w.TraceNumber);
                            p("@sh", w.SlaughterHouse); p("@gr", w.Grade); p("@ge", w.Gender); p("@pn", w.ProductName);
                            p("@fn", w.FarmerName); p("@cn", w.CarcassNumber); p("@cw", (object)w.ColdWeight ?? DBNull.Value);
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
            using (var db = Open())
            {
                using (var del = new MySqlCommand("DELETE FROM production_report_number WHERE company_id=@co", db))
                { del.Parameters.AddWithValue("@co", co); del.ExecuteNonQuery(); }
                foreach (var r in list)
                    Exec(db, @"INSERT INTO production_report_number
                        (company_id, product_code, plant_id, fa_code, mm_no, report_number)
                        VALUES (@co,@pc,@pl,@fa,@mm,@rn)",
                        p => { p("@co", co); p("@pc", r.ProductCode); p("@pl", (object)r.PlantId ?? DBNull.Value);
                               p("@fa", (object)r.FaCode ?? DBNull.Value); p("@mm", (object)r.MmNo ?? DBNull.Value);
                               p("@rn", r.ReportNumber); });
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
            using (var db = Open())
            {
                using (var del = new MySqlCommand("DELETE FROM production_eco_certification WHERE company_id=@co", db))
                { del.Parameters.AddWithValue("@co", co); del.ExecuteNonQuery(); }
                foreach (var e in list)
                    Exec(db, @"INSERT INTO production_eco_certification
                        (company_id, slaughter_house_id, slaughter_house_name, producer_name, address, cert_number, cert_item)
                        VALUES (@co,@shid,@shnm,@pn,@ad,@cn,@ci)",
                        p => { p("@co", co); p("@shid", (object)e.SlaughterHouseId ?? DBNull.Value);
                               p("@shnm", (object)e.SlaughterHouseName ?? DBNull.Value); p("@pn", (object)e.ProducerName ?? DBNull.Value);
                               p("@ad", (object)e.Address ?? DBNull.Value); p("@cn", (object)e.CertNumber ?? DBNull.Value);
                               p("@ci", (object)e.CertItem ?? DBNull.Value); });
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
                      ) ENGINE=InnoDB", db))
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
                      ) ENGINE=InnoDB", db))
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
                        (id, company_id, product_type_code, name, part_code, grade_code, grade_label, storage_type,
                         livestock_type, livestock_kind, sort_order, is_active, tax_type, latest_unit_cost,
                         production_quantity, deduction_weight_kg, shelf_life_days, part_type)
                        VALUES (@id,@co,@code,@nm,@partcode,@gc,@gl,@st,@lt,@lk,@so,1,'',@uc,@pq,@dw,@sld,@pt)
                        ON DUPLICATE KEY UPDATE name=@nm, part_code=@partcode, grade_code=@gc, grade_label=@gl, storage_type=@st,
                         livestock_type=@lt, livestock_kind=@lk, sort_order=@so, latest_unit_cost=@uc,
                         production_quantity=@pq, deduction_weight_kg=@dw, shelf_life_days=@sld, part_type=@pt, updated_at=NOW()",
                        p => {
                            // ProductDto 엔 id 가 없으니 code 기반 임시 id(음수 해시) — ERP id 는 발급 시 미사용.
                            p("@id", -Math.Abs((_comType + ":" + pr.ProductTypeCode).GetHashCode()));
                            p("@co", ErpApiClient.ResolveCompanyId(_comType)); p("@code", pr.ProductTypeCode);
                            p("@nm", pr.Name); p("@partcode", (object)pr.PartCode ?? DBNull.Value);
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
                    (company_id, source_domain, raw_meat_record_id, production_group, processor_company_id,
                     product_code, barcode, weight, produced_date, plant_id, branch_id, quantity, current_status,
                     shelf_life_days_snapshot, expires_at, product_report_code_snapshot, age_months,
                     counterparty_legacy_code, carcass_no, sync_status)
                    VALUES (@co,'production-label',@rm,@pg,@pc,@prc,@bc,@wt,@pd,@pl,@br,1,'in_stock',@sld,@exp,@rpt,@age,@cpc,@cno,'pending')",
                    p => {
                        p("@co", ErpApiClient.ResolveCompanyId(req.ComType)); p("@rm", req.RawMeatRecordId);
                        p("@pg", "자체생산"); p("@pc", (object)req.ProcessorCompanyId ?? DBNull.Value);
                        p("@prc", req.ProductCode); p("@bc", req.Barcode); p("@wt", req.WeightKg);
                        p("@pd", req.ProducedDate); p("@pl", req.PlantId); p("@br", DBNull.Value);
                        p("@sld", (object)req.ShelfLifeDays ?? DBNull.Value); p("@exp", (object)req.ExpirationDate ?? DBNull.Value);
                        p("@rpt", (object)req.ProductReportCode ?? DBNull.Value); p("@age", (object)req.AgeMonths ?? DBNull.Value);
                        p("@cpc", (object)req.CounterpartyCode ?? DBNull.Value); p("@cno", (object)req.CarcassNo ?? DBNull.Value);
                    });
                localLabelId = ExecReturnId(db, tx, @"INSERT INTO production_label
                    (company_id, stock_item_id, raw_meat_record_id, production_group, processor_company_id,
                     product_code, barcode, weight, produced_date, issued_by, issued_at, sync_status)
                    VALUES (@co,@si,@rm,@pg,@pc,@prc,@bc,@wt,@pd,@ib,NOW(),'pending')",
                    p => {
                        p("@co", ErpApiClient.ResolveCompanyId(req.ComType)); p("@si", localStockId); p("@rm", req.RawMeatRecordId);
                        p("@pg", "자체생산"); p("@pc", (object)req.ProcessorCompanyId ?? DBNull.Value);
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
                    MarkSynced(localStockId, localLabelId, res.StockItemId, res.LabelId);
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

        /// <summary>냉동전환 — 로컬 갱신 + 새 ERP 전송(바코드 기준).</summary>
        public async Task ConvertFrozenAsync(string barcode)
        {
            using (var db = Open())
                Exec(db, "UPDATE production_stock SET production_group='냉동변환', storage_type='frozen', updated_at=NOW() WHERE barcode=@bc",
                    p => p("@bc", barcode));
            try { await ErpApiClient.ConvertFrozenAsync(_comType, barcode); }
            catch (ErpApiException _ex) { RepoLog($"냉동전환 전송 실패: barcode={barcode} status={_ex.StatusCode} body={_ex.ResponseBody}"); }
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
