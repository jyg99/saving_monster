# 🗄️ 데이터베이스 접속 정보

## 📋 MySQL 접속 정보

### 🔌 기본 연결 정보
| 항목 | 값 | 설명 |
|------|----|----|
| **Host** | `my-mysql` | Docker 컨테이너명 |
| **Port** | `3306` | MySQL 포트 |
| **Database** | `jeolyakmon` | 기본 데이터베이스명 |
| **Username** | `root` | 데이터베이스 사용자명 |
| **Password** | `ssafy!#106!` | 데이터베이스 비밀번호 |

---

## 🔗 연결 방법

### 1. Docker 환경 내부 접속 후 DB 접속

```
docker exec -it my-mysql /bin/bash
mysql -u root -p
``` 

### 2. DB로 바로 접속 
```
mysql -h J13C106.p.ssafy.io -P 3306 -u root -p 

```
