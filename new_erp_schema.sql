-- =====================================================================
-- new_erp — 라벨 PC 로컬 MySQL DB (새 ERP Postgres `meat.*` 스키마 1:1 미러)
-- =====================================================================
-- 목적: 라벨 프로그램을 새 ERP 네이티브(production_*)로 재작성하기 위한 로컬 캐시 스키마.
--   레거시 hanwoo(mc_*) 대신 이 DB 를 사용한다. 컬럼명/타입은 새 ERP 와 동일(1:1) →
--   동기화/전송이 필드 매핑 없이 1:1.
-- 타입 변환: varchar→VARCHAR, integer→INT, bigint→BIGINT, numeric(p,s)→DECIMAL(p,s),
--   date→DATE, time→TIME, timestamptz→DATETIME(UTC 저장), boolean→TINYINT(1),
--   text→TEXT, product_grade_code(enum)→VARCHAR(20).
-- id 정책: 읽기미러(order/detail/product/plant/branch/slaughter)는 ERP 에서 받은 id 그대로(PK, no auto).
--   발급생성(production_stock/label/cost)은 오프라인 발급 위해 AUTO_INCREMENT 로컬 id →
--   동기화 시 ERP id 와 재조정(아래 §재조정 주석).
-- 인쇄용 마스터(새 ERP 에 없음: mc_label/label_setting/packing/custody/… )는 이 DB 에 레거시 그대로 유지.
-- =====================================================================

-- 주의: 별도 DB(USE new_erp) 로 만들지 않는다. 라벨 PC 의 로컬 접속 DB(database_set.xml LocalDatabase,
--   예: hanwoo — 인쇄/레거시 마스터가 이미 있음)에 그대로 생성해 한 DB 로 합친다.
--   앱 시작 시 NewErpRepository.EnsureLocalSchema 가 이 파일을 로컬 DB 에 실행해 없으면 자동 생성한다.

-- ---------------------------------------------------------------------
-- 지점 / 작업장 / 도축장 (마스터, ERP 에서 동기화)
-- ---------------------------------------------------------------------
CREATE TABLE IF NOT EXISTS branch (
  id                    INT           NOT NULL,
  company_id            VARCHAR(36)   NOT NULL,
  name                  VARCHAR(100)  NOT NULL,
  code                  VARCHAR(20)   NULL,
  address               VARCHAR(300)  NULL,
  goodsflow_center_code VARCHAR(20)   NULL,
  sort_order            INT           NOT NULL DEFAULT 0,
  is_active             TINYINT(1)    NOT NULL DEFAULT 1,
  created_at            DATETIME      NULL,
  updated_at            DATETIME      NULL,
  PRIMARY KEY (id)
) ENGINE=InnoDB DEFAULT CHARSET=utf8 COLLATE=utf8_general_ci;

CREATE TABLE IF NOT EXISTS plant (
  id              INT           NOT NULL,
  company_id      VARCHAR(36)   NOT NULL,
  branch_id       INT           NOT NULL,
  name            VARCHAR(200)  NOT NULL,
  business_number VARCHAR(20)   NULL,
  address         VARCHAR(300)  NULL,
  sort_order      INT           NOT NULL DEFAULT 0,
  is_active       TINYINT(1)    NOT NULL DEFAULT 1,
  created_at      DATETIME      NULL,
  updated_at      DATETIME      NULL,
  PRIMARY KEY (id),
  KEY idx_plant_company_branch (company_id, branch_id)
) ENGINE=InnoDB DEFAULT CHARSET=utf8 COLLATE=utf8_general_ci;

CREATE TABLE IF NOT EXISTS slaughter_house (
  id              INT           NOT NULL,
  company_id      VARCHAR(36)   NOT NULL,
  name            VARCHAR(200)  NOT NULL,
  business_number VARCHAR(20)   NULL,
  address         VARCHAR(300)  NULL,
  sort_order      INT           NOT NULL DEFAULT 0,
  is_active       TINYINT(1)    NOT NULL DEFAULT 1,
  created_at      DATETIME      NULL,
  updated_at      DATETIME      NULL,
  PRIMARY KEY (id)
) ENGINE=InnoDB DEFAULT CHARSET=utf8 COLLATE=utf8_general_ci;

-- ---------------------------------------------------------------------
-- 제품(부위/상세) 마스터 — ERP 에서 동기화 (발급 제품 선택 원천)
-- ---------------------------------------------------------------------
CREATE TABLE IF NOT EXISTS product_part (
  id                     BIGINT        NOT NULL,
  company_id             VARCHAR(36)   NOT NULL,
  part_name              VARCHAR(120)  NOT NULL,
  carcass_part           VARCHAR(20)   NULL,
  standard_code_korean   VARCHAR(10)   NULL,
  standard_code_imported VARCHAR(10)   NULL,
  standard_code_dairy    VARCHAR(10)   NULL,
  standard_name          VARCHAR(50)   NULL,
  production_quantity    INT           NULL,
  min_weight_kg          DECIMAL(8,3)  NULL,
  max_weight_kg          DECIMAL(8,3)  NULL,
  deduction_weight_kg    DECIMAL(8,3)  NULL,
  usage_code             VARCHAR(30)   NULL,
  part_type              VARCHAR(20)   NULL,
  sort_order             INT           NOT NULL DEFAULT 0,
  is_active              TINYINT(1)    NOT NULL DEFAULT 1,
  memo                   TEXT          NULL,
  part_code              VARCHAR(3)    NOT NULL,
  created_at             DATETIME      NULL,
  updated_at             DATETIME      NULL,
  PRIMARY KEY (id),
  UNIQUE KEY uq_product_part_company_code (company_id, part_code),
  UNIQUE KEY uq_product_part_company_name (company_id, part_name)
) ENGINE=InnoDB DEFAULT CHARSET=utf8 COLLATE=utf8_general_ci;

CREATE TABLE IF NOT EXISTS product_type (
  id                             BIGINT        NOT NULL,
  company_id                     VARCHAR(36)   NOT NULL,
  product_type_code              VARCHAR(30)   NOT NULL,
  name                           VARCHAR(120)  NOT NULL,
  grade_code                     VARCHAR(20)   NULL,  -- ERP: enum product_grade_code
  grade_label                    VARCHAR(50)   NULL,
  storage_type                   VARCHAR(20)   NULL,
  counterpart_product_type_code  VARCHAR(30)   NULL,
  livestock_type                 VARCHAR(20)   NULL,
  livestock_kind                 VARCHAR(20)   NULL,
  age_month_from                 INT           NULL,
  age_month_to                   INT           NULL,
  sort_order                     INT           NOT NULL DEFAULT 0,
  is_active                      TINYINT(1)    NOT NULL DEFAULT 1,
  tax_type                       VARCHAR(16)   NOT NULL,
  memo                           TEXT          NULL,
  production_sub_category        TEXT          NULL,
  primary_label_product_name     TEXT          NULL,
  foodservice_label_product_name TEXT          NULL,
  origin                         TEXT          NULL,
  ingredients                    TEXT          NULL,
  storage_method                 TEXT          NULL,
  packaging_material             TEXT          NULL,
  shelf_life                     TEXT          NULL,
  ad_copy                        TEXT          NULL,
  part_id                        BIGINT        NULL,
  part_code                      VARCHAR(3)    NULL,
  part_name                      VARCHAR(100)  NULL,  -- 로컬 전용: 부위명(product_part.part_name, products sync) — 라벨 성별/부위칸·재고 보강용
  shelf_life_period_code         VARCHAR(30)   NULL,  -- 유통기한 기간 마스터 참조코드(레거시 pe_code)
  latest_unit_cost               DECIMAL(14,2) NULL,  -- 로컬 전용: 발급 임시원가 원천(products sync)
  production_quantity            INT           NULL,  -- 로컬 전용: 생산제한수량(레거시 prop_qty, products sync denormalized)
  deduction_weight_kg            DECIMAL(8,3)  NULL,  -- 로컬 전용: 부위 공제중량(참고, products sync)
  shelf_life_days                INT           NULL,  -- 로컬 전용: 소비기한 일수(레거시 pe_day, products sync denormalized)
  part_type                      VARCHAR(20)   NULL,  -- 로컬 전용: 부위구분 meat/byproduct/... (products sync, 정육·부산물 버튼 필터용)
  created_at                     DATETIME      NULL,
  updated_at                     DATETIME      NULL,
  PRIMARY KEY (id),
  UNIQUE KEY uq_product_type_company_code (company_id, product_type_code),
  KEY idx_product_type_part (part_id)
) ENGINE=InnoDB DEFAULT CHARSET=utf8 COLLATE=utf8_general_ci;

-- 기본생산 부위 스펙(회사×지점×등급의 '생산할 부위' + 기본 보관형태) — ERP product_basic_list 미러.
--   라벨 PC 가 부위 버튼을 지점×등급 스펙과 대조해 '스펙에 없거나 보관형태가 다른' 부위를 회색 처리한다.
--   branch_id NULL = 회사 공통(지점 미지정). 회사분 전체를 삭제 후 재삽입(동기화).
CREATE TABLE IF NOT EXISTS product_basic_list (
  id            BIGINT        NOT NULL AUTO_INCREMENT,
  company_id    VARCHAR(36)   NOT NULL,
  branch_id     INT           NULL,           -- NULL = 회사 공통
  grade         VARCHAR(20)   NOT NULL,       -- 등급(1++(9)…3)
  part_code     VARCHAR(3)    NOT NULL,       -- 부위코드(product_type.part_code 와 대조)
  storage_type  VARCHAR(20)   NOT NULL,       -- chilled / frozen
  PRIMARY KEY (id),
  KEY idx_basic_list_lookup (company_id, grade, branch_id, part_code)
) ENGINE=InnoDB DEFAULT CHARSET=utf8 COLLATE=utf8_general_ci;

-- 생산예약(요청제품, 회사×지점×등급×생산일의 요청 부위+보관형태) — ERP production_reservation 미러.
--   라벨 PC 가 부위 버튼 색을 정할 때 '기본생산 스펙 ∪ 예약'을 일반색 대상으로 삼는다(예약된 보관형태도 일반색).
--   branch_id NULL = 회사 공통. 날짜 바꿀 때 그 생산일분을 삭제 후 재삽입(동기화).
CREATE TABLE IF NOT EXISTS production_reservation (
  id              BIGINT        NOT NULL AUTO_INCREMENT,
  company_id      VARCHAR(36)   NOT NULL,
  branch_id       INT           NULL,          -- NULL = 회사 공통
  production_date DATE          NOT NULL,
  grade           VARCHAR(20)   NOT NULL,
  part_code       VARCHAR(3)    NOT NULL,
  storage_type    VARCHAR(20)   NOT NULL,      -- chilled / frozen
  PRIMARY KEY (id),
  KEY idx_reservation_lookup (company_id, production_date, grade, branch_id, part_code)
) ENGINE=InnoDB DEFAULT CHARSET=utf8 COLLATE=utf8_general_ci;

-- 마감(posted) 캐시 — ERP closing_run 의 posted (지점·카테고리·일자)를 켤 때 받아 적재.
--   생산일별 발급/삭제 차단 판정에 로컬로 대조한다(레거시 ba_dailyend da_cate 대체, 실시간 조회 안 함).
--   회사×카테고리 범위를 삭제 후 재삽입(동기화). branch_id 는 라벨 PC 지점(meat.branch.id).
CREATE TABLE IF NOT EXISTS production_closing (
  id           BIGINT        NOT NULL AUTO_INCREMENT,
  company_id   VARCHAR(36)   NOT NULL,
  branch_id    INT           NULL,
  category     VARCHAR(2)    NOT NULL,       -- 04 원료육구입 등(ERP closing_run.category 와 1:1)
  closing_date DATE          NOT NULL,
  PRIMARY KEY (id),
  KEY idx_closing_lookup (company_id, category, closing_date)
) ENGINE=InnoDB DEFAULT CHARSET=utf8 COLLATE=utf8_general_ci;

-- 품목보고번호(제품×가공장) — ERP 에서 동기화. 발급 시 (product_code, plant_id)로 조회.
CREATE TABLE IF NOT EXISTS production_report_number (
  id            BIGINT        NOT NULL AUTO_INCREMENT,
  company_id    VARCHAR(36)   NOT NULL,
  product_code  VARCHAR(30)   NOT NULL,
  plant_id      INT           NULL,
  fa_code       VARCHAR(4)    NULL,
  mm_no         INT           NULL,
  report_number VARCHAR(20)   NOT NULL,
  created_at    DATETIME      NULL,
  updated_at    DATETIME      NULL,
  PRIMARY KEY (id),
  KEY idx_report_number_lookup (company_id, product_code, plant_id)
) ENGINE=InnoDB DEFAULT CHARSET=utf8 COLLATE=utf8_general_ci;

-- 무항생·친환경 인증(레거시 ba_company⨝mc_label). 회사×도축장별. 인쇄 시 도축장명으로 매칭.
CREATE TABLE IF NOT EXISTS production_eco_certification (
  id                   BIGINT        NOT NULL AUTO_INCREMENT,
  company_id           VARCHAR(36)   NOT NULL,
  slaughter_house_id   INT           NULL,
  slaughter_house_name VARCHAR(100)  NULL,  -- 매칭·표시용(ERP join 결과)
  producer_name        VARCHAR(200)  NULL,
  address              VARCHAR(300)  NULL,
  cert_number          VARCHAR(100)  NULL,
  cert_item            VARCHAR(200)  NULL,
  created_at           DATETIME      NULL,
  updated_at           DATETIME      NULL,
  PRIMARY KEY (id),
  KEY idx_eco_cert_lookup (company_id, slaughter_house_name)
) ENGINE=InnoDB DEFAULT CHARSET=utf8 COLLATE=utf8_general_ci;

-- ---------------------------------------------------------------------
-- 작업지시(원육 1두 = detail, 헤더 = order 1:1) — ERP 에서 동기화
-- ---------------------------------------------------------------------
CREATE TABLE IF NOT EXISTS production_order_detail (
  id                      INT           NOT NULL,
  company_id              VARCHAR(36)   NOT NULL,
  branch_id               INT           NOT NULL,
  principal_company_id    VARCHAR(36)   NULL,
  counterparty_company_id VARCHAR(36)   NULL,
  trace_number            VARCHAR(50)   NULL,
  slaughter_house         VARCHAR(100)  NULL,
  slaughter_date          DATE          NULL,
  judge_date              DATE          NULL,
  received_date           DATE          NULL,
  record_date             DATE          NULL,
  grade                   VARCHAR(20)   NULL,
  cold_weight             DECIMAL(10,2) NULL,
  gender                  VARCHAR(10)   NULL,
  product_name            VARCHAR(100)  NULL,
  status                  VARCHAR(20)   NULL,
  label_printed           TINYINT(1)    NULL,
  memo                    TEXT          NULL,
  farmer_name             VARCHAR(200)  NULL,
  farmer_address          VARCHAR(300)  NULL,          -- 로컬 전용: 농가 실주소(legacy ba_company.co_addr 보강) — 라벨 입고업체주소
  carcass_number          VARCHAR(50)   NULL,
  live_weight             DECIMAL(10,2) NULL,
  marbling                VARCHAR(20)   NULL,
  meat_color              VARCHAR(20)   NULL,
  fat_color               VARCHAR(20)   NULL,
  texture                 VARCHAR(20)   NULL,
  maturity                VARCHAR(20)   NULL,
  quality_grade           VARCHAR(20)   NULL,
  back_fat_thickness      DECIMAL(10,2) NULL,
  loin_area               DECIMAL(10,2) NULL,
  yield_index             DECIMAL(10,2) NULL,
  grade_correction        VARCHAR(20)   NULL,
  yield_grade             VARCHAR(20)   NULL,
  defect                  VARCHAR(100)  NULL,
  months_of_age           INT           NULL,
  carcass_unit_price      DECIMAL(12,2) NULL,
  carcass_rate            DECIMAL(10,2) NULL,
  source                  VARCHAR(20)   NOT NULL DEFAULT 'excel',
  bar_code                VARCHAR(50)   NULL,
  img_path                VARCHAR(500)  NULL,
  image_name              VARCHAR(255)  NULL,
  optional_abatt_code     VARCHAR(32)   NULL,
  optional_far_reg_no     VARCHAR(32)   NULL,
  optional_address_nm     VARCHAR(100)  NULL,
  optional_address        VARCHAR(255)  NULL,
  is_eco_friendly         TINYINT(1)    NOT NULL DEFAULT 0,
  created_at              DATETIME      NULL,
  updated_at              DATETIME      NULL,
  PRIMARY KEY (id),
  KEY idx_pod_company_trace (company_id, trace_number)
) ENGINE=InnoDB DEFAULT CHARSET=utf8 COLLATE=utf8_general_ci;

CREATE TABLE IF NOT EXISTS production_order (
  id                 INT           NOT NULL,  -- = production_order_detail.id (1:1)
  work_method        VARCHAR(20)   NULL,
  branch_id          INT           NULL,
  plant_id           INT           NULL,
  brand_id           INT           NULL,
  slaughter_house_id INT           NULL,
  production_date    DATE          NULL,
  shipper_name       VARCHAR(200)  NULL,
  buyer_code         VARCHAR(50)   NULL,
  buyer_name         VARCHAR(200)  NULL,
  work_spec          VARCHAR(100)  NULL,
  order_status       VARCHAR(20)   NULL,
  produce_type       VARCHAR(20)   NOT NULL DEFAULT 'normal',
  created_at         DATETIME      NULL,
  updated_at         DATETIME      NULL,
  PRIMARY KEY (id),
  KEY idx_po_date_branch (production_date, branch_id)
) ENGINE=InnoDB DEFAULT CHARSET=utf8 COLLATE=utf8_general_ci;

-- ---------------------------------------------------------------------
-- 생산재고 / 라벨 / 원가 — 라벨 발급이 생성(오프라인 → 동기화)
-- ※ id 재조정: 오프라인 발급 시 로컬 AUTO_INCREMENT id 로 만들고, 동기화(issue API 응답)에서
--   받은 ERP 의 stock_item_id/label_id 를 아래 erp_* 컬럼에 저장해 매칭한다.
--   (erp_stock_item_id / erp_label_id 는 ERP 에 없는 로컬 전용 보조 컬럼)
-- ---------------------------------------------------------------------
CREATE TABLE IF NOT EXISTS production_stock (
  id                              BIGINT        NOT NULL AUTO_INCREMENT,
  erp_stock_item_id               BIGINT        NULL,   -- 로컬 전용: 동기화 후 ERP id
  sync_status                     VARCHAR(20)   NOT NULL DEFAULT 'pending', -- 로컬 전용: pending/synced/failed
  company_id                      VARCHAR(36)   NOT NULL,
  source_domain                   VARCHAR(20)   NOT NULL DEFAULT 'production',
  source_item_id                  BIGINT        NULL,
  source_product_code             VARCHAR(30)   NULL,
  source_weight                   DECIMAL(10,4) NULL,
  external_purchase_amount        DECIMAL(14,2) NULL,
  raw_meat_record_id              INT           NULL,
  production_no                   VARCHAR(50)   NULL,
  trace_number                    VARCHAR(50)   NULL,
  bundle_trace_number             VARCHAR(20)   NULL,
  cost_group_id                   VARCHAR(6)    NULL,
  production_group                VARCHAR(20)   NULL,
  processor_company_id            VARCHAR(36)   NULL,
  product_code                    VARCHAR(30)   NOT NULL,
  barcode                         VARCHAR(50)   NULL,
  product_name                    VARCHAR(120)  NULL,
  part_name                       VARCHAR(120)  NULL,
  grade_code                      VARCHAR(20)   NULL,
  grade_label                     VARCHAR(50)   NULL,
  livestock_type                  VARCHAR(20)   NULL,
  livestock_kind                  VARCHAR(20)   NULL,
  age_month_from                  INT           NULL,
  age_month_to                    INT           NULL,
  storage_type                    VARCHAR(20)   NULL,
  standard_code                   VARCHAR(10)   NULL,
  standard_name                   VARCHAR(50)   NULL,
  produced_date                   DATE          NULL,
  produced_time                   TIME          NULL,
  production_category_code        VARCHAR(20)   NULL,
  counterparty_legacy_code        VARCHAR(50)   NULL,
  quantity                        INT           NOT NULL DEFAULT 0,
  weight                          DECIMAL(10,2) NOT NULL DEFAULT 0,  -- 중량: 소수점 2자리 고정(라벨 표기 2자리)
  delete_flag                     INT           NOT NULL DEFAULT 0,
  slaughter_house_legacy_code     VARCHAR(50)   NULL,
  plant_legacy_code               VARCHAR(50)   NULL,
  manufacturer_legacy_no          VARCHAR(50)   NULL,
  area_legacy_code                VARCHAR(50)   NULL,
  warehouse_legacy_code           VARCHAR(50)   NULL,
  storage_conversion_type         VARCHAR(20)   NULL,
  conversion_requested_date       DATE          NULL,
  conversion_status               VARCHAR(20)   NULL,
  defect_flag                     INT           NOT NULL DEFAULT 0,
  sales_unit_price_snapshot       DECIMAL(12,2) NULL,
  sales_amount_snapshot           DECIMAL(14,2) NULL,
  carcass_no                      VARCHAR(50)   NULL,
  product_report_code_snapshot    VARCHAR(50)   NULL,
  label_type_snapshot             VARCHAR(100)  NULL,
  shelf_life_days_snapshot        INT           NULL,
  shelf_life_start_date           DATE          NULL,
  age_months                      INT           NULL,
  yield_grade                     VARCHAR(20)   NULL,
  maturity_grade                  VARCHAR(20)   NULL,
  meat_color_grade                VARCHAR(20)   NULL,
  texture_grade                   VARCHAR(20)   NULL,
  carcass_number                  VARCHAR(50)   NULL,
  side_type                       VARCHAR(20)   NULL,
  production_status               VARCHAR(30)   NULL,
  consignment_weight_class        VARCHAR(30)   NULL,
  consignment_company_legacy_code VARCHAR(50)   NULL,
  work_order_legacy_id            VARCHAR(50)   NULL,
  work_order_item_legacy_id       VARCHAR(50)   NULL,
  total_label_flag                INT           NOT NULL DEFAULT 0,
  discount_target_flag            INT           NOT NULL DEFAULT 0,
  b_grade_flag                    INT           NOT NULL DEFAULT 0,
  duplicate_barcode_flag          INT           NOT NULL DEFAULT 0,
  byproduct_flag                  INT           NOT NULL DEFAULT 0,
  frozen_conversion_pending_flag  INT           NOT NULL DEFAULT 0,
  processed_product_flag          INT           NOT NULL DEFAULT 0,
  warehouse_name                  VARCHAR(120)  NULL,
  location_name                   VARCHAR(120)  NULL,
  branch_code                     INT           NULL,
  plant_id                        INT           NULL,
  branch_id                       INT           NOT NULL,
  allocation_domain               VARCHAR(20)   NULL,
  allocation_order_id             BIGINT        NULL,
  allocation_item_id              BIGINT        NULL,
  allocation_status               VARCHAR(30)   NULL,
  dispatch_order_item_id          BIGINT        NULL,
  mall_order_item_id              BIGINT        NULL,
  current_status                  VARCHAR(20)   NULL,
  stocked_at                      DATETIME      NULL,
  allocated_at                    DATETIME      NULL,
  allocation_released_at          DATETIME      NULL,
  dispatched_at                   DATETIME      NULL,
  expires_at                      DATETIME      NULL,
  memo                            TEXT          NULL,
  created_at                      DATETIME      NULL,
  updated_at                      DATETIME      NULL,
  PRIMARY KEY (id),
  UNIQUE KEY uq_stock_barcode (company_id, barcode),
  KEY idx_stock_sync (sync_status),
  KEY idx_stock_raw_meat (company_id, raw_meat_record_id),
  KEY idx_stock_erp (erp_stock_item_id)
) ENGINE=InnoDB DEFAULT CHARSET=utf8 COLLATE=utf8_general_ci;

CREATE TABLE IF NOT EXISTS production_label (
  id                   BIGINT        NOT NULL AUTO_INCREMENT,
  erp_label_id         BIGINT        NULL,   -- 로컬 전용: 동기화 후 ERP id
  sync_status          VARCHAR(20)   NOT NULL DEFAULT 'pending',
  company_id           VARCHAR(36)   NOT NULL,
  stock_item_id        BIGINT        NOT NULL,  -- 로컬 production_stock.id 참조
  raw_meat_record_id   INT           NULL,
  trace_number         VARCHAR(50)   NULL,
  bundle_trace_number  VARCHAR(20)   NULL,
  cost_group_id        VARCHAR(6)    NULL,
  production_group     VARCHAR(20)   NULL,
  processor_company_id VARCHAR(36)   NULL,
  product_code         VARCHAR(30)   NOT NULL,
  barcode              VARCHAR(50)   NOT NULL,
  product_name         VARCHAR(120)  NULL,
  part_name            VARCHAR(120)  NULL,
  grade_label          VARCHAR(50)   NULL,
  livestock_kind       VARCHAR(20)   NULL,
  standard_code        VARCHAR(10)   NULL,
  standard_name        VARCHAR(50)   NULL,
  weight               DECIMAL(10,4) NOT NULL DEFAULT 0,
  produced_date        DATE          NULL,
  issued_by            VARCHAR(36)   NULL,
  issued_at            DATETIME      NULL,
  deleted_at           DATETIME      NULL,
  deleted_by           VARCHAR(36)   NULL,
  delete_reason        TEXT          NULL,
  b_grade_flag         INT           NOT NULL DEFAULT 0,
  created_at           DATETIME      NULL,
  updated_at           DATETIME      NULL,
  PRIMARY KEY (id),
  KEY idx_label_stock (stock_item_id),
  KEY idx_label_barcode (company_id, barcode),
  KEY idx_label_sync (sync_status)
) ENGINE=InnoDB DEFAULT CHARSET=utf8 COLLATE=utf8_general_ci;

CREATE TABLE IF NOT EXISTS production_stock_cost (
  id                   BIGINT        NOT NULL AUTO_INCREMENT,
  company_id           VARCHAR(36)   NOT NULL,
  stock_item_id        BIGINT        NOT NULL,  -- 로컬 production_stock.id 참조
  production_unit_cost DECIMAL(12,2) NULL,
  production_amount    DECIMAL(14,2) NULL,
  created_at           DATETIME      NULL,
  updated_at           DATETIME      NULL,
  PRIMARY KEY (id),
  UNIQUE KEY uq_stock_cost (company_id, stock_item_id)
) ENGINE=InnoDB DEFAULT CHARSET=utf8 COLLATE=utf8_general_ci;

-- =====================================================================
-- 참고
--  - 인쇄용 마스터(mc_label / label_setting / mc_packing / mc_custody / mc_meatdivision /
--    mc_productclass / mc_place / mc_manufacturer …)는 새 ERP 에 대응 없음 →
--    이 new_erp DB 에 **기존 레거시 테이블 그대로** 두고 인쇄 로직이 계속 참조.
--  - trading_company(자매사 표시명) 등 필요 마스터는 동기화 대상에 추가 가능.
--  - grade_code 는 ERP 에서 enum(product_grade_code) — 여기선 VARCHAR(20). 값은 동일 문자열.
--  - 동기화 방향: (읽기) ERP → new_erp 는 device sync API(work-orders/products) 응답을 이 테이블에 upsert.
--    (쓰기) new_erp 발급분(sync_status='pending')을 device issue API 로 전송 → 응답 id 를 erp_* 에 저장, synced.
-- =====================================================================
