#  Jeolyakmon


## 프로젝트 소개

절약을 재미있게! <br/> 절약몬이 재미있는 게임과 함께 절약을 도와줍니다. <br/>

<br/>

## 프로젝트 기간
2025.08.19 ~ 2025.09.29 (6주)

<br/>

## 주요 기능
- **일일 소비 조언 & 주간,월간 리포트**
  - 메인화면에서 캐릭터의 말풍선을 통해 소비 관련 조언 확인
  - 주간 및 월간 카테고리별 소비 비율 확인, AI기반 소비 조언 제공

- **턴제 로그라이크 게임 **
  - 필드를 돌아다니며 몬스터를 처치하고 크리스탈을 획득

- **상점 기프티콘 구매**
  - 크리스탈을 지불하여 기프티콘을 구매
  
- **AI 채팅**
  - 채팅창을 활성화하여 ai와 음성을 통한 대화 기능

- **마이페이지**
  - 누적 절약액과 소비 내역 확인 기능
  
<br/>

## ⭐ 기술 스택

### ⚙️ Backend
- **Spring Boot** (REST API, WebSocket 지원)
- **MySQL** (데이터베이스 관리)
- **Firebase** (계좌 인증 관리)
- **Jenkins, Docker, Nginx** (배포)

### 💻 Frontend
- **Unity** (UIUX, 게임 구현)

### 🤖 AI 
- **gpt-4o-mini** (결제내역 카테고리 분류, 결제내역을 통한 일일 조언, 주간,월간 레포트 생성)
- ** text-embedding-3-small** ( vector db 저장을 위한 문서 임베딩 )
- **whisper1 , gpt-4o-mini, gpt-4o-mini-tts** (음성 대화)

### 🛠 협업 & 기타
- **Git / GitLab Projects** (버전 관리 및 이슈 관리)
- **Jira** (프로젝트 일정 관리)
- **Figma** (UI/UX 디자인)
- **Notion** (문서 관리)

<br/>

## ⭐ 아키텍처
<img src="./docs/assets/images/아키텍처.jpg" alt="아키텍처" width="70%"/>

<br/>

## ⭐ 프로젝트 폴더 구조
### Back-end
<details>
<summary>펼쳐보기</summary>

```plantext
├─.idea
└─jeolyakmon
    ├─gradle
    │  └─wrapper
    └─src
        ├─main
        │  ├─java
        │  │  └─com
        │  │      └─ssafy
        │  │          └─jeolyakmon
        │  │              ├─ai
        │  │              │  ├─controller
        │  │              │  ├─dto
        │  │              │  └─service
        │  │              ├─bankaccount
        │  │              │  ├─dto
        │  │              │  │  ├─Request
        │  │              │  │  └─Response
        │  │              │  ├─repository
        │  │              │  └─service
        │  │              ├─batch
        │  │              │  ├─config
        │  │              │  ├─controller
        │  │              │  └─scheduler
        │  │              ├─budget
        │  │              │  ├─dto
        │  │              │  │  └─response
        │  │              │  └─service
        │  │              ├─card
        │  │              │  ├─controller
        │  │              │  ├─dto
        │  │              │  │  ├─Request
        │  │              │  │  └─Response
        │  │              │  ├─repository
        │  │              │  └─service
        │  │              ├─common
        │  │              │  ├─config
        │  │              │  └─repository
        │  │              ├─config
        │  │              ├─entity
        │  │              ├─pet
        │  │              │  ├─controller
        │  │              │  ├─dto
        │  │              │  ├─exception
        │  │              │  ├─repository
        │  │              │  └─service
        │  │              ├─report
        │  │              │  ├─controller
        │  │              │  ├─dto
        │  │              │  ├─exception
        │  │              │  ├─repository
        │  │              │  ├─service
        │  │              │  └─util
        │  │              ├─secutity
        │  │              │  ├─config
        │  │              │  └─filter
        │  │              ├─shop
        │  │              │  ├─controller
        │  │              │  ├─dto
        │  │              │  ├─error
        │  │              │  ├─repository
        │  │              │  └─service
        │  │              ├─user
        │  │              │  ├─config
        │  │              │  ├─controller
        │  │              │  ├─dto
        │  │              │  ├─exception
        │  │              │  ├─repository
        │  │              │  ├─service
        │  │              │  └─util
        │  │              └─wallet
        │  │                  ├─controller
        │  │                  ├─dto
        │  │                  ├─repository
        │  │                  └─service
        │  └─resources
        └─test
            └─java
                └─com
                    └─ssafy
                        └─jeolyakmon

  ```
</details>

### Front-end
<details>
<summary>펼쳐보기</summary>

```plantext
└─jeolyakmon
    ├─Assets
    │  ├─Animation
    │  │  ├─monster
    │  │  │  ├─FlyingEye
    │  │  │  ├─golem
    │  │  │  ├─Mushroom
    │  │  │  ├─orc
    │  │  │  ├─Skeleton
    │  │  │  └─Soldier
    │  │  ├─pet
    │  │  ├─player
    │  │  └─soul
    │  ├─Assets
    │  │  ├─background
    │  │  ├─battle
    │  │  │  ├─Monster
    │  │  │  │  ├─Flying eye
    │  │  │  │  ├─Goblin
    │  │  │  │  ├─Mushroom
    │  │  │  │  ├─Skeleton
    │  │  │  │  ├─slime
    │  │  │  │  └─undead
    │  │  │  ├─SFX
    │  │  │  └─VFX
    │  │  │      ├─magicVFX
    │  │  │      └─playerHitVFX
    │  │  │          └─Frames
    │  │  ├─BGM
    │  │  ├─button
    │  │  ├─etc
    │  │  │  ├─button
    │  │  │  └─Frames
    │  │  ├─Fonts
    │  │  ├─nav
    │  │  ├─pet
    │  │  │  └─cat mage
    │  │  │      └─1
    │  │  ├─pet_move
    │  │  ├─PixelArtTopDown
    │  │  │  └─Extra
    │  │  ├─shop
    │  │  │  ├─crystalshop
    │  │  │  └─goldshop
    │  │  ├─Tiles
    │  │  ├─Tiny RPG Character Asset Pack v1.03 -Free Soldier&Orc
    │  │  │  ├─Arrow(Projectile)
    │  │  │  ├─Aseprite file
    │  │  │  └─Characters(100x100)
    │  │  │      ├─Orc
    │  │  │      │  ├─Orc
    │  │  │      │  │  └─Shadow sprites
    │  │  │      │  ├─Orc with shadows
    │  │  │      │  └─Orc(Split Effects)
    │  │  │      └─Soldier
    │  │  │          ├─Arrow(projectile)
    │  │  │          ├─Soldier
    │  │  │          │  └─Shadow sprites
    │  │  │          ├─Soldier with shadows
    │  │  │          └─Soldier(Split Effects)
    │  │  └─UISFX
    │  │      └─BGM
    │  ├─Editor Default Resources
    │  │  └─Firebase
    │  ├─ExternalDependencyManager
    │  │  └─Editor
    │  │      └─1.2.186
    │  ├─Firebase
    │  │  ├─Editor
    │  │  ├─m2repository
    │  │  │  └─com
    │  │  │      └─google
    │  │  │          └─firebase
    │  │  │              ├─firebase-app-unity
    │  │  │              │  └─13.2.0
    │  │  │              └─firebase-auth-unity
    │  │  │                  └─13.2.0
    │  │  └─Plugins
    │  │      ├─iOS
    │  │      └─x86_64
    │  ├─GeneratedLocalRepo
    │  │  └─Firebase
    │  │      └─m2repository
    │  │          └─com
    │  │              └─google
    │  │                  └─firebase
    │  │                      ├─firebase-app-unity
    │  │                      │  └─13.2.0
    │  │                      └─firebase-auth-unity
    │  │                          └─13.2.0
    │  ├─NuGet
    │  │  ├─Editor
    │  │  └─Resources
    │  ├─Packages
    │  │  └─BouncyCastle.Cryptography.2.6.2
    │  │      └─lib
    │  │          └─netstandard2.0
    │  ├─Plugins
    │  │  ├─Android
    │  │  │  └─FirebaseApp.androidlib
    │  │  │      └─res
    │  │  │          └─values
    │  │  ├─Demigiant
    │  │  │  ├─DemiLib
    │  │  │  │  └─Core
    │  │  │  │      └─Editor
    │  │  │  │          └─Imgs
    │  │  │  │              └─project
    │  │  │  ├─DOTween
    │  │  │  │  ├─Editor
    │  │  │  │  │  └─Imgs
    │  │  │  │  └─Modules
    │  │  │  ├─DOTweenPro
    │  │  │  │  └─Editor
    │  │  │  └─DOTweenPro Examples
    │  │  │      └─Examples Assets
    │  │  ├─iOS
    │  │  │  └─Firebase
    │  │  └─tvOS
    │  │      └─Firebase
    │  ├─Prefab
    │  │  ├─Monster
    │  │  ├─Report
    │  │  └─Shop
    │  ├─Resources
    │  ├─Scenes
    │  ├─Scripts
    │  │  ├─Battle
    │  │  │  ├─MonsterStats
    │  │  │  └─Test
    │  │  ├─Common
    │  │  │  └─Config
    │  │  ├─CrystalShop
    │  │  ├─DailyTip
    │  │  ├─Data
    │  │  ├─DTO
    │  │  ├─Firebase
    │  │  ├─Home
    │  │  ├─Mail
    │  │  ├─Main
    │  │  ├─MypageReport
    │  │  ├─PetCreation
    │  │  ├─Signup
    │  │  ├─Test
    │  │  ├─UI
    │  │  └─VoiceChat
    │  ├─Settings
    │  ├─ShaderGraph
    │  ├─StreamingAssets
    │  ├─TextMesh Pro
    │  │  ├─Fonts
    │  │  ├─Resources
    │  │  │  ├─Fonts & Materials
    │  │  │  ├─Sprite Assets
    │  │  │  └─Style Sheets
    │  │  ├─Shaders
    │  │  └─Sprites
    │  ├─TutorialInfo
    │  │  ├─Icons
    │  │  └─Scripts
    │  │      └─Editor
    │  ├─UIToolkit
    │  │  ├─Sprites
    │  │  │  ├─Buttons
    │  │  │  ├─Cards
    │  │  │  ├─Etc
    │  │  │  ├─Headers
    │  │  │  ├─Inputs
    │  │  │  └─Pet
    │  │  │      └─cat mage
    │  │  ├─UnityThemes
    │  │  ├─USS
    │  │  └─UXML
    │  └─_Recovery
    ├─Packages
    ├─ProjectSettings
    └─UIElementsSchema

```
</details>

<br/>


## 팀원 소개
권시온-BE,팀장
구인완-BE,AI,팀원
김민지-BE, 팀원
양정현-FE, 팀원
임정원-FE, 팀원
정용균-FE, 팀원
<br/>

##  화면 구성

### 회원가입 & 로그인
<img src="./docs/assets/images/회원가입_입력.png" alt="랜딩페이지" width="70%"/>

<img src="./docs/assets/images/회원가입_계좌인증.png" alt="랜딩페이지" width="70%"/>


### 메인화면
-  일일 조언 기능
- 음성채팅 기능
- 전투/메인화면/상점/리포트/마이페이지 버튼
- 우편함 기능

<img src="./docs/assets/images/메인화면.png" alt="갤러리" width="70%"/>

### 채팅
<img src="./docs/assets/images/채팅.png" alt="채팅" width="70%"/>

### 전투
<img src="./docs/assets/images/전투.png" alt="천체" width="70%"/>

### 상점
- 게임 내 전투 관련 아이템을 구매할 수 있는 골드 상점
- 현실에서 사용 가능한 기프티콘을 구매할 수 있는 크리스탈 상점

### 소비 리포트
- 주간/월간 소비 리포트 조회  
<img src="./docs/assets/images/리포트.png" alt="일정" width="70%"/>

### 마이 페이지
- 어제 소비 내역 조회
- 지금까지 절약한 금액 조회
<img src="./docs/assets/images/마이페이지.png" alt="일정" width="70%"/>



