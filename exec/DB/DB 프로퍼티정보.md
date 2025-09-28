## 📝 테이블 구조 요약

### 🗃️ bank_accounts (사용자의 연결 계좌 정보)

| 컬럼명              | 데이터 타입      | 제약조건                         | 기본값 | 설명        |
| ---------------- | ----------- | ---------------------------- | --- | --------- |
| **id**           | BIGINT      | PK, AUTO_INCREMENT, NOT NULL | -   | 내부 PK     |
| **user_id**      | BIGINT      | NOT NULL                     | -   | 소유 사용자 ID |
| **account_type** | VARCHAR(20) | NOT NULL                     | -   | 계좌 유형     |
| **bank_code**    | VARCHAR(20) | NOT NULL                     | -   | 은행 코드     |
| **account_no**   | VARCHAR(64) | NOT NULL                     | -   | 계좌번호      |

---

### 🗃️ budgets (사용자별 월/주/일 예산 설정)

| 컬럼명                | 데이터 타입        | 제약조건                         | 기본값 | 설명          |
| ------------------ | ------------- | ---------------------------- | --- | ----------- |
| **income_base**    | DECIMAL(14,2) | NOT NULL                     | -   | 월 기준 소득     |
| **month**          | DATE          | NOT NULL                     | -   | 예산 기준 월     |
| **monthly_budget** | DECIMAL(14,2) | NOT NULL                     | -   | 월 예산 총액     |
| **rule_percent**   | DECIMAL(5,2)  | NOT NULL                     | -   | 절약 배분 비율(%) |
| **weekly_budget**  | DECIMAL(38,2) | NOT NULL                     | -   | 주 예산        |
| **y_daily_budget** | DECIMAL(38,2) | NOT NULL                     | -   | 평균 일일 예산    |
| **id**             | BIGINT        | PK, AUTO_INCREMENT, NOT NULL | -   | 내부 PK       |
| **user_id**        | BIGINT        | NOT NULL                     | -   | 사용자 ID      |


---

### 🗃️ buffs (펫에 적용 중인 버프)

| 컬럼명            | 데이터 타입      | 제약조건         | 기본값 | 설명           |
| -------------- | ----------- | ------------ | --- | ------------ |
| **atk**        | INT         | NOT NULL     | -   | 공격력 버프       |
| **crit**       | INT         | NOT NULL     | -   | 치명타 확률/수치 버프 |
| **def**        | INT         | NOT NULL     | -   | 방어력 버프       |
| **hp**         | INT         | NOT NULL     | -   | 체력 버프        |
| **spd**        | INT         | NOT NULL     | -   | 속도 버프        |
| **pet_id**     | BIGINT      | PK, NOT NULL | -   | 대상 펫 ID      |
| **updated_at** | DATETIME(6) | NOT NULL     | -   | 갱신 시각        |


---

### 🗃️ cards (사용자 보유 카드)

| 컬럼명            | 데이터 타입      | 제약조건                         | 기본값 | 설명            |
| -------------- | ----------- | ---------------------------- | --- | ------------- |
| **selected**   | TINYINT     | NOT NULL                     | -   | 카드 연결 여부(0/1) |
| **account_no** | BIGINT      | NOT NULL                     | -   | 연결된 은행 계좌 번호  |
| **id**         | BIGINT      | PK, AUTO_INCREMENT, NOT NULL | -   | 내부 PK         |
| **user_id**    | BIGINT      | NOT NULL                     | -   | 카드 소유 사용자 ID  |
| **cvc**        | VARCHAR(10) | NOT NULL                     | -   | 카드 CVC        |
| **issuer**     | VARCHAR(50) | NOT NULL                     | -   | 카드사/발급사       |
| **card_no**    | VARCHAR(64) | NOT NULL                     | -   | 카드번호          |


---

### 🗃️ category (소비 카테고리)

| 컬럼명          | 데이터 타입      | 제약조건                         | 기본값 | 설명      |
| ------------ | ----------- | ---------------------------- | --- | ------- |
| **id**       | BIGINT      | PK, AUTO_INCREMENT, NOT NULL | -   | 카테고리 ID |
| **category** | VARCHAR(50) | NOT NULL                     | -   | 카테고리명   |


---

### 🗃️ daily_advice (일일 리포트/조언 텍스트 저장)

| 컬럼명             | 데이터 타입        | 제약조건                         | 기본값 | 설명         |
| --------------- | ------------- | ---------------------------- | --- | ---------- |
| **report_date** | DATE          | NOT NULL                     | -   | 리포트 기준일    |
| **created_at**  | DATETIME(6)   | NOT NULL                     | -   | 생성 시각      |
| **id**          | BIGINT        | PK, AUTO_INCREMENT, NOT NULL | -   | 내부 PK      |
| **user_id**     | BIGINT        | NOT NULL                     | -   | 사용자 ID     |
| **inputs_hash** | VARCHAR(64)   | NOT NULL                     | -   | 입력 파라미터 해시 |
| **text**        | VARCHAR(2000) | NOT NULL                     | -   | 조언/피드백 본문  |


---

### 🗃️ daily_spend (사용자별 일일 지출 집계)

| 컬럼명            | 데이터 타입      | 제약조건                         | 기본값 | 설명                |
| -------------- | ----------- | ---------------------------- | --- | ----------------- |
| **id**         | BIGINT      | PK, AUTO_INCREMENT, NOT NULL | -   | 내부 PK             |
| **amount**     | BIGINT      | NOT NULL                     | -   | 해당 일자 총 지출        |
| **created_at** | DATETIME(6) | NOT NULL                     | -   | 생성 시각             |
| **date**       | DATE        | NOT NULL                     | -   | 집계 일자             |
| **received**   | BIT(1)      | NOT NULL                     | -   | 데이터 수신/확정 여부(0/1) |
| **user_id**    | BIGINT      | NOT NULL                     | -   | 사용자 ID            |


---

### 🗃️ gifticon_instances (기프티콘 개별 발행 인스턴스)

| 컬럼명               | 데이터 타입                                        | 제약조건                         | 기본값  | 설명               |
| ----------------- | --------------------------------------------- | ---------------------------- | ---- | ---------------- |
| **expires_at**    | DATETIME(6)                                   | NULL                         | NULL | 유효기간(만료 시각)      |
| **id**            | BIGINT                                        | PK, AUTO_INCREMENT, NOT NULL | -    | 내부 PK            |
| **issued_at**     | DATETIME(6)                                   | NOT NULL                     | -    | 발행 시각            |
| **product_id**    | BIGINT                                        | NOT NULL                     | -    | 상품 ID            |
| **serial_number** | VARCHAR(255)                                  | NOT NULL                     | -    | 시리얼 번호           |
| **status**        | ENUM('ASSIGNED','AVAILABLE','EXPIRED','USED') | NOT NULL                     | -    | 상태: 할당/가용/만료/사용됨 |


---

### 🗃️ gifticon_inventory (사용자별 기프티콘 보관함)

| 컬럼명             | 데이터 타입 | 제약조건                         | 기본값  | 설명                 |
| --------------- | ------ | ---------------------------- | ---- | ------------------ |
| **id**          | BIGINT | PK, AUTO_INCREMENT, NOT NULL | -    | 내부 PK              |
| **instance_id** | BIGINT | NULL                         | NULL | 보관 중인 기프티콘 인스턴스 ID |
| **user_id**     | BIGINT | NULL                         | NULL | 보유 사용자 ID          |


---

### 🗃️ gifticon_products (기프티콘 상품)

| 컬럼명                  | 데이터 타입       | 제약조건                         | 기본값  | 설명             |
| -------------------- | ------------ | ---------------------------- | ---- | -------------- |
| **active**           | BIT(1)       | NOT NULL                     | -    | 판매/노출 여부(0/1)  |
| **created_at**       | DATETIME(6)  | NOT NULL                     | -    | 등록 시각          |
| **face_value_minor** | BIGINT       | NOT NULL                     | -    | 상품 원가          |
| **id**               | BIGINT       | PK, AUTO_INCREMENT, NOT NULL | -    | 내부 PK          |
| **price_crystal**    | BIGINT       | NOT NULL                     | -    | 인앱 화폐(크리스탈) 가격 |
| **provider_id**      | BIGINT       | NULL                         | NULL | 제공사 ID         |
| **sku**              | VARCHAR(64)  | NOT NULL                     | -    | 내부 SKU 코드      |
| **name**             | VARCHAR(100) | NOT NULL                     | -    | 상품명            |
| **image_url**        | VARCHAR(255) | NULL                         | NULL | 대표 이미지 URL     |


---

### 🗃️ gifticon_providers (기프티콘 제공사 마스터)

| 컬럼명            | 데이터 타입       | 제약조건                         | 기본값 | 설명    |
| -------------- | ------------ | ---------------------------- | --- | ----- |
| **created_at** | DATETIME(6)  | NOT NULL                     | -   | 등록 시각 |
| **id**         | BIGINT       | PK, AUTO_INCREMENT, NOT NULL | -   | 내부 PK |
| **name**       | VARCHAR(100) | NOT NULL                     | -   | 제공사 명 |


---

### 🗃️ monthly_category_summary (월간 카테고리별 합계 요약)

| 컬럼명                    | 데이터 타입        | 제약조건                         | 기본값 | 설명              |
| ---------------------- | ------------- | ---------------------------- | --- | --------------- |
| **amount**             | DECIMAL(14,2) | NOT NULL                     | -   | 해당 카테고리 월 지출 합계 |
| **category_id**        | BIGINT        | NOT NULL                     | -   | 카테고리 ID         |
| **id**                 | BIGINT        | PK, AUTO_INCREMENT, NOT NULL | -   | 내부 PK           |
| **monthly_summary_id** | BIGINT        | NOT NULL                     | -   | 월간 요약 ID        |


---

### 🗃️ monthly_summary (사용자별 월간 지출 요약)

| 컬럼명             | 데이터 타입        | 제약조건                         | 기본값  | 설명        |
| --------------- | ------------- | ---------------------------- | ---- | --------- |
| **month_start** | DATE          | NOT NULL                     | -    | 해당 월의 시작일 |
| **total**       | DECIMAL(14,2) | NOT NULL                     | -    | 월 지출 총합   |
| **created_at**  | DATETIME(6)   | NOT NULL                     | -    | 생성 시각     |
| **id**          | BIGINT        | PK, AUTO_INCREMENT, NOT NULL | -    | 내부 PK     |
| **user_id**     | BIGINT        | NOT NULL                     | -    | 사용자 ID    |
| **ment**        | VARCHAR(500)  | NULL                         | NULL | 요약 코멘트/멘트 |


---

### 🗃️ pet_stats (펫 능력치)

| 컬럼명            | 데이터 타입      | 제약조건         | 기본값 | 설명    |
| -------------- | ----------- | ------------ | --- | ----- |
| **atk**        | INT         | NOT NULL     | -   | 공격력   |
| **crit**       | INT         | NOT NULL     | -   | 치명타   |
| **def**        | INT         | NOT NULL     | -   | 방어력   |
| **hp**         | INT         | NOT NULL     | -   | 체력    |
| **spd**        | INT         | NOT NULL     | -   | 속도    |
| **pet_id**     | BIGINT      | PK, NOT NULL | -   | 펫 ID  |
| **updated_at** | DATETIME(6) | NOT NULL     | -   | 갱신 시각 |


---

### 🗃️ pets (사용자 보유 펫 정보)

| 컬럼명                   | 데이터 타입      | 제약조건                         | 기본값  | 설명        |
| --------------------- | ----------- | ---------------------------- | ---- | --------- |
| **auras_visual_tier** | INT         | NOT NULL                     | -    | 오라 시각 등급  |
| **stage**             | INT         | NOT NULL                     | -    | 성장 단계/레벨  |
| **created_at**        | DATETIME(6) | NOT NULL                     | -    | 생성 시각     |
| **id**                | BIGINT      | PK, AUTO_INCREMENT, NOT NULL | -    | 내부 PK     |
| **user_id**           | BIGINT      | NOT NULL                     | -    | 소유 사용자 ID |
| **name**              | VARCHAR(50) | NOT NULL                     | -    | 펫 이름      |
| **species**           | VARCHAR(50) | NULL                         | NULL | 종/타입      |


---

### 🗃️ purchases (인앱 구매/상점 결제 이력)

| 컬럼명            | 데이터 타입      | 제약조건                         | 기본값  | 설명        |
| -------------- | ----------- | ---------------------------- | ---- | --------- |
| **qty**        | INT         | NOT NULL                     | -    | 구매 수량     |
| **created_at** | DATETIME(6) | NOT NULL                     | -    | 구매 시각     |
| **id**         | BIGINT      | PK, AUTO_INCREMENT, NOT NULL | -    | 내부 PK     |
| **item_id**    | BIGINT      | NULL                         | NULL | 구매 아이템 ID |
| **user_id**    | BIGINT      | NOT NULL                     | -    | 사용자 ID    |


---

### 🗃️ stat_shop_items (스탯 상점 아이템)

| 컬럼명            | 데이터 타입      | 제약조건         | 기본값  | 설명                             |
| -------------- | ----------- | ------------ | ---- | ------------------------------ |
| **value**      | INT         | NULL         | NULL | 증가/적용값                         |
| **id**         | BIGINT      | PK, NOT NULL | -    | 아이템 ID                         |
| **price_cash** | BIGINT      | NOT NULL     | -    | 현금/게임캐시 가격                     |
| **stat_type**  | VARCHAR(10) | NULL         | NULL | 능력치 타입(예: ATK/DEF/HP/CRIT/SPD) |


---

### 🗃️ transaction_income_raw (원천 수입/입금 원시 트랜잭션)

| 컬럼명               | 데이터 타입       | 제약조건                         | 기본값  | 설명                |
| ----------------- | ------------ | ---------------------------- | ---- | ----------------- |
| **id**            | BIGINT       | PK, AUTO_INCREMENT, NOT NULL | -    | 내부 PK             |
| **amount**        | BIGINT       | NOT NULL                     | -    | 입금/수입 금액          |
| **merchant_name** | VARCHAR(255) | NOT NULL                     | -    | 입금 주체/설명          |
| **spend_date**    | DATE         | NOT NULL                     | -    | 거래 일자             |
| **spend_time**    | DATETIME(6)  | NOT NULL                     | -    | 거래 시각             |
| **trans_id**      | VARCHAR(64)  | NULL                         | NULL | SSAFY 금융망 트랜잭션 ID |
| **user_id**       | BIGINT       | NOT NULL                     | -    | 사용자 ID            |
| **banck_no**      | BIGINT       | NOT NULL                     | -    | 계좌번호              |


---

### 🗃️ transactions_raw (카드/지출 원시 트랜잭션)

| 컬럼명               | 데이터 타입       | 제약조건                         | 기본값  | 설명                |
| ----------------- | ------------ | ---------------------------- | ---- | ----------------- |
| **spend_date**    | DATE         | NOT NULL                     | -    | 결제/지출 일자          |
| **amount**        | BIGINT       | NULL                         | NULL | 결제 금액             |
| **card_id**       | BIGINT       | NOT NULL                     | -    | 카드 ID             |
| **id**            | BIGINT       | PK, AUTO_INCREMENT, NOT NULL | -    | 내부 PK             |
| **spend_time**    | DATETIME(6)  | NOT NULL                     | -    | 결제 시각             |
| **user_id**       | BIGINT       | NOT NULL                     | -    | 사용자 ID            |
| **cat_type**      | VARCHAR(255) | NOT NULL                     | -    | 카테고리 타입           |
| **merchant_name** | VARCHAR(255) | NOT NULL                     | -    | 가맹점명              |
| **trans_id**      | VARCHAR(64)  | NULL                         | NULL | SSAFY 금융망 트랜잭션 ID |


---

### 🗃️ user_device (사용자–기기 바인딩(공개키 등록/관리))

| 컬럼명                | 데이터 타입       | 제약조건                         | 기본값  | 설명                 |
| ------------------ | ------------ | ---------------------------- | ---- | ------------------ |
| **revoked**        | BIT(1)       | NOT NULL                     | -    | 폐기/철회 여부(0/1)      |
| **id**             | BIGINT       | PK, AUTO_INCREMENT, NOT NULL | -    | 내부 PK              |
| **last_used_at**   | DATETIME(6)  | NULL                         | NULL | 마지막 사용 시각          |
| **registered_at**  | DATETIME(6)  | NOT NULL                     | -    | 등록 시각              |
| **user_id**        | BIGINT       | NOT NULL                     | -    | 사용자 ID             |
| **device_id**      | VARCHAR(100) | NOT NULL                     | -    | 클라이언트 단말 식별자       |
| **public_key_pem** | TINYTEXT     | NOT NULL                     | -    | 등록된 공개키(PEM, SPKI) |
| **credential_id**  | VARCHAR(60)  | NULL                         | NULL | 기기 자격증명 ID         |


---

### 🗃️ users (앱 사용자 기본 정보)

| 컬럼명              | 데이터 타입         | 제약조건                         | 기본값  | 설명                  |
| ---------------- | -------------- | ---------------------------- | ---- | ------------------- |
| **created_at**   | DATETIME(6)    | NOT NULL                     | -    | 가입 시각               |
| **id**           | BIGINT         | PK, AUTO_INCREMENT, NOT NULL | -    | 내부 PK               |
| **total_saving** | BIGINT         | DEFAULT '0'                  | '0'  | 누적 절약/저축 금액         |
| **public_id**    | VARCHAR(26)    | NOT NULL                     | -    | 외부 노출용 공개 식별자       |
| **user_key**     | VARCHAR(40)    | NULL                         | NULL | SSAFY 금융망 API 사용자 키 |
| **name**         | VARCHAR(100)   | NOT NULL                     | -    | 사용자 이름              |
| **phone_enc**    | VARBINARY(512) | NOT NULL                     | -    | 전화번호 암호문            |


---

### 🗃️ wallets (사용자 지갑(인앱 화폐/게임 캐시))

| 컬럼명            | 데이터 타입      | 제약조건         | 기본값 | 설명             |
| -------------- | ----------- | ------------ | --- | -------------- |
| **crystal**    | BIGINT      | NOT NULL     | -   | 크리스탈 잔액(인앱 화폐) |
| **game_cash**  | BIGINT      | NOT NULL     | -   | 게임 캐시 잔액       |
| **updated_at** | DATETIME(6) | NOT NULL     | -   | 갱신 시각          |
| **user_id**    | BIGINT      | PK, NOT NULL | -   | 사용자 ID         |


---

### 🗃️ weekly_category_summary (주간 카테고리별 합계 요약)

| 컬럼명                   | 데이터 타입        | 제약조건                         | 기본값 | 설명            |
| --------------------- | ------------- | ---------------------------- | --- | ------------- |
| **amount**            | DECIMAL(14,2) | NOT NULL                     | -   | 주간 카테고리 지출 합계 |
| **category_id**       | BIGINT        | NOT NULL                     | -   | 카테고리 ID       |
| **id**                | BIGINT        | PK, AUTO_INCREMENT, NOT NULL | -   | 내부 PK         |
| **weekly_summary_id** | BIGINT        | NOT NULL                     | -   | 주간 요약 ID      |


---

### 🗃️ weekly_summary (사용자별 주간 지출 요약)

| 컬럼명            | 데이터 타입        | 제약조건                         | 기본값  | 설명        |
| -------------- | ------------- | ---------------------------- | ---- | --------- |
| **total**      | DECIMAL(14,2) | NOT NULL                     | -    | 주간 지출 총합  |
| **week_start** | DATE          | NOT NULL                     | -    | 해당 주 시작일  |
| **created_at** | DATETIME(6)   | NOT NULL                     | -    | 생성 시각     |
| **id**         | BIGINT        | PK, AUTO_INCREMENT, NOT NULL | -    | 내부 PK     |
| **user_id**    | BIGINT        | NOT NULL                     | -    | 사용자 ID    |
| **ment**       | VARCHAR(500)  | NULL                         | NULL | 요약 코멘트/멘트 |


---

## 🔢 Enum 타입 정의

### gifticon_instances.status

* `ASSIGNED` : 사용자에게 할당됨
* `AVAILABLE` : 가용(미할당)
* `EXPIRED` : 만료
* `USED` : 사용됨

