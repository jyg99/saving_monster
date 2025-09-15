from pydantic_settings import BaseSettings

class Settings(BaseSettings):
    OPENAI_API_KEY: str
    OPENAI_API_BASE: str
    PORT: int = 8001

    # === NAVER CLOVA CSR ===
    NCP_CLOVA_API_KEY_ID: str  # X-NCP-APIGW-API-KEY-ID
    NCP_CLOVA_API_KEY: str     # X-NCP-APIGW-API-KEY
    NCP_CLOVA_LANG: str = "Kor"  # Kor|Eng|Jpn|Chn
    NCP_CLOVA_STT_URL: str = "https://naveropenapi.apigw.ntruss.com/recog/v1/stt"

    class Config:
        env_file = ".env"

    class Config:
        env_file = ".env"

settings = Settings()