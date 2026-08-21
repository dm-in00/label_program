# 라벨 프로그램 ↔ 새 ERP 전수 매핑 감사표

> 목적: 레거시 라벨 프로그램(`mc_*` MySQL)이 ERP와 주고받는 **모든** 테이블·컬럼을 새 ERP(`production_*` Postgres)로
> 어디에 어떻게 대응시키는지 전수 점검. 상태 범례:
> ✅완료 · 🔶발급/동기화에 추가 필요(TODO) · 🟥새 ERP에 없음→로컬 정적 유지 · ❓매핑 확인 필요 · ⬜불필요
>
> 새 ERP 존재 마스터: `branch`(지점) `brand`(브랜드) `plant`(작업장) `product_part`(부위) `product_type`(제품) `slaughter_house`(도축장).
> 원가: `account_product_unit_cost_ledger`·`production_stock_cost`(원가산출). 생산재고: `production_stock`(89컬럼)·`production_label`.

---

## A. 동기화(ERP→로컬) — `database.cs CopyData` 소스 16개

| 레거시 테이블 | 용도 | 새 ERP 대응 | 상태 |
|---|---|---|---|
| `mc_ordermain`/`mc_ordersub` | 작업지시 | `production_order`/`_detail` | ✅ `work-orders` sync (+buyerCode/counterparty) |
| `mc_product` | 제품 | `product_type` | ✅ `products` sync |
| `mc_productpart` | 부위 | `product_part` | ✅ `products` 응답에 partName/부위 포함(별도 불필요) |
| `mc_factory` | 작업장 | `plant` | ✅ `work-orders` 응답 `plantId`(발급도 이 값 사용) |
| `mc_butchery` | 도축장 | `slaughter_house` | ✅ `work-orders` 응답 `slaughterHouse`(텍스트) |
| `mc_productserialnumbersub` | 품목보고번호(sn_number) | `product_report_code`(발급 시) | 🔶 **발급 전송으로 전환** (아래 §C-2) |
| `mc_period` | 유통기한 설정 | 발급 시 산출 | 🔶 **발급 전송(유통기한)** (아래 §C-1) |
| `mc_productclass` | 제품분류 | `product_type`(분류필드) | ❓ 발급에 필요없으면 로컬정적 |
| `mc_place` | 지역/장소 | `branch`(지점) 추정 | ❓ 라벨에서 실제 쓰는지 확인 |
| `mc_manufacturer` | 제조사 | `brand` 추정 | ❓ 인쇄에만 쓰면 로컬정적 |
| `mc_meatdivision` | 부위구분(축종분할) | — | 🟥 로컬 정적(인쇄) |
| `mc_packing` | 포장 | — | 🟥 로컬 정적(인쇄) |
| `mc_custody` | 보관업체 | — | 🟥 로컬 정적(인쇄) |
| `mc_label` | 라벨 설정 | — | 🟥 로컬 정적(`label_setting` 인쇄 레이아웃) |
| `mc_productmaterial` | 원자재 | — | 🟥 로컬 정적 / 라벨 무관 추정 |
| `ba_company` | 거래처 | (없음) | 🔶 `work-orders` `buyerCode`(✅) + 인증 lb_code 는 로컬정적 |
| `ba_dailyend` | 일마감 | — | ⬜ 라벨 발급과 무관(불필요) |
| `manager` | 로그인 계정 | `auth`(로그인 제거) | ⬜ 장비 apiKey 인증이라 불필요 |

**A 요약:** 발급에 필요한 소스(작업지시·제품·부위·작업장·도축장)는 ✅. 품목보고번호·유통기한은 🔶발급 전송으로 전환(§C). 나머지 인쇄용 마스터는 🟥로컬 정적(새 ERP에 대응 테이블 없음). ❓3개는 라벨이 실제 쓰는지 확인 후 정적/삭제.

---

## B. 발급 write — `mc_production` / `mc_productionstock` 컬럼 → 새 ERP

| 레거시 컬럼 | 뜻 | 새 ERP(`production_stock`/`_label`) | 채우는 주체 |
|---|---|---|---|
| `prod_barcode` | 바코드(34) | `barcode` | ✅ 라벨 전송(verbatim) |
| `pro_code` | 제품코드 | `product_code` | ✅ 라벨 전송 |
| `prod_weight` | 중량 | `weight` | ✅ 라벨 전송 |
| `prod_inum` | 개체번호 | `trace_number` | ✅ 작업지시(rawMeat)에서 |
| `order_mid`/`order_sid` | 작업지시 링크 | `raw_meat_record_id` | ✅ 라벨 전송(신규 id) |
| `co_code` | 소유회사 | `company_id` | ✅ com_type→company |
| `co_code2` | 거래처코드 | (바코드 내부) | ✅ `work-orders.buyerCode` |
| `fa_code` | 작업장 | `plant_id`/`branch_id` | ✅ 라벨 전송(plantId) |
| `prod_date` | 생산일 | `produced_date` | ✅ 라벨 전송 |
| `prod_cate`/`prod_conversion` | 생산/가공 구분 | `production_group` | ✅ 발급/냉동전환 |
| `prod_age` | 월령 | `age_months` | 🔶 작업지시에서 채움(현재 미전송) |
| `pro_label_code` | **품목보고번호** | `product_report_code_snapshot` | 🔶 **발급 전송 추가(TODO)** |
| `prod_period` | **유통기한(일)** | `shelf_life_days_snapshot` | 🔶 **발급 전송 추가(TODO)** |
| `prod_expiration_date` | **유통기한(만료일)** | `expires_at`/`shelf_life_start_date` | 🔶 **발급 전송 추가(TODO)** |
| `prod_punitcost`/`pcost`/`scost` | **원가(임시)** | `production_stock_cost`(임시)+원가산출 | 🔶 **발급 전송(임시원가) 추가(TODO)** — 최종은 원가산출 |
| `prod_labelname` | 라벨명 | `label_type_snapshot`/`product_name` | ❓ 제품마스터로 충분한지 |
| `prod_weightclass`/`prod_cc_name` | 중량구분 | `consignment_weight_class` | ❓ 필요시 발급 전송 |
| `prod_iceflag` | 냉동여부 | `storage_type`/`production_group` | ✅ 냉동전환 |
| `prod_hajaflag` | 하자(B급) | `b_grade_flag` | ✅ 라벨 전송(bGradeFlag) |
| `prod_dnum` | 상세번호 | — | ❓ 라벨 무관 추정 |
| `prod_landr` | 좌우 구분 | — | ❓ 필요시 추가 |
| `prod_area`/`prod_warehouse` | 지점/창고 | `branch_id` | ✅ plant→branch |
| `prod_qty` | 수량 | `quantity`(=1) | ✅ 고정 |
| `prod_delflag`/`prod_rflag` | 삭제/상태 | `deleted_at`/`current_status` | ✅ delete 엔드포인트 |

**B 요약:** 핵심은 다 대응됨. **발급 시점에 추가로 넣어야 하는 것(사용자 확정):**
- 🔶 **유통기한** (`prod_period`→`shelf_life_days_snapshot`, `prod_expiration_date`→`expires_at`)
- 🔶 **품목보고번호** (`pro_label_code`→`product_report_code_snapshot`)
- 🔶 **원가(임시)** (`prod_punitcost` 등→`production_stock_cost` 임시행; 최종은 원가산출이 덮음)
- (부수) `prod_age`(월령) 작업지시에서 채우기.

---

## C. 진행 결과

### C-1. 유통기한·품목보고번호·임시원가·월령 발급 저장 — ✅ 완료(커밋 6b989351, E2E 검증)
- `shelfLifeDays`→`shelf_life_days_snapshot`, `expirationDate`→`expires_at`(+`shelf_life_start_date`=생산일)
- `productReportCode`→`product_report_code_snapshot`, `ageMonths`→`age_months`
- `provisionalUnitCost`→`production_stock_cost`(unit_cost + amount=unit×weight; 원가산출이 최종 덮어씀)
- C# `IssueRequest`/`ErpApiClient` + 가이드 §5 반영.

### C-2. 품목보고번호 원천 — 발급 전송 확정
레거시 `mc_productserialnumbersub`(sn_number) → 새 ERP엔 마스터 없음 → **라벨이 발급 시 sn_number 를 그대로 전송**.

### C-3. ❓ 항목 — 인쇄용 → 로컬 유지 확정(사용자 확정)
`mc_productclass`·`mc_place`·`mc_manufacturer`·`prod_labelname`·`prod_weightclass`·`prod_dnum`·`prod_landr`
= 라벨 **인쇄에 찍히는 값**. 인쇄는 로컬에서 하므로 **로컬 캐시 유지**(새 ERP 저장 불필요). 🟥

### C-4. ⚠️ 임시원가 출처(후속)
임시 단가는 레거시 `mc_product` 에 있던 값 → 지금은 라벨 PC 로컬 mc_product 에서 읽어 전송.
erp 완전 절단 시엔 `products` sync 응답에 **최근 원가(account_product_unit_cost_ledger)** 를 포함해야
라벨이 임시원가를 계속 확보한다(전환 중엔 로컬 mc_product 로 충당 가능).

---

## 결론
- **동기화**: 발급 필수 소스 완료. 인쇄용 마스터는 로컬 유지 확정.
- **발급 write**: 핵심 + 유통기한·품목보고번호·임시원가·월령까지 **레거시 대비 정보 손실 없음**(C-1 완료).
- **남은 후속**: (선택) erp 완전 절단 시 `products` sync 에 원가 포함(C-4).
