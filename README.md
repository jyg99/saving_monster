## 커밋컨벤션

### 종류

1. **feat:** 새로운 기능 개발
2. **design**: 디자인 변경
3. **fix**: 버그 수정
4. **refactor**: 코드 리팩토링
5. **docs**: 문서 업데이트
6. **release**: 새로운 제품 출시 준비
7. **test**: 테스트 관련 변경
8. **chore**: 빌드 작업, 패키지 매니저 설정 등
9. **style**: 코드 스타일 변경 (포맷팅, 세미콜론 누락 등)
10. **perf**: 성능 개선

<br>

<h2>작업의 작은 단위로 커밋을 한다

<aside>

- {종류}: {커밋내용}
- ex. feature: {내용}
</aside>

<div>
커밋메세지는 무조건 한글로 상대방이 이해가능하면서 간결하게 작성
</div>


<h1> 브랜치

<br>

<div> develop

<br>

- 개발과정에서 병합하며 작업하는 브랜치
- **develop 브랜치는 절대 건들지 말 것**

**분류**

1. be
2. fe

<aside>
💡

{브랜치종류}/{분류}/{테스크번호-이름}

- ex) feature/be/1-login-api, feature/be/72-entity-mapping
- 기능 이름은 직관적이고 명확하게 작성할 것
</aside>

## 브랜치 규칙

- **자신이 작업 할 브랜치에서 작업 후 작업이 완료되면 develop 브랜치에 병합을 한다.**

**권장하는 방식**

1. 자신의 작업 브랜치 생성하기
    - `git checkout -b {브랜치이름}`  ex) git checkout -b feature/example
2. 자신의 작업이 완료됐을 경우
    1. `develop` 브랜치로 이동해 로컬 `develop`을 최신상태로 만들어준다.
        1. `git checkout develop`
        2. `git pull origin develop`
    2. 자신이 작업한 브랜치도 이동해 develop의 최신상태를 자신의 로컬 작업 브랜치에 반영해준다
        1. `git checkout {작업 브랜치}`
        2. `git merge develop`  → **충돌이 발생한 경우 팀원들과 같이 해결한다!**
3. merge까지 완료됐다면 MR를 날린다.

# MR 템플릿

```html
## PR 유형
- [ ] 기능 추가
- [ ] 기능 삭제
- [ ] 버그 수정
- [ ] 리팩토링
- [ ] 의존성, 환경 변수, 빌드 관련 코드 업데이트

## 작업 내용 및 변경 사항

## 참고사항
- 없으면 삭제
```

# MR

<br>

<img src="./Img/MR.png">

<br>

- 위와 같이 작성해주시면 됩니다.

<br>

<img src="./Img/MR2.png">

<br>

- 위와 같이 설정해주시면 됩니다

<br>

<img src="./Img/MR3.png">

- 위와 같이 체크해주세요