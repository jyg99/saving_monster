from pydantic_settings import BaseSettings

class Settings(BaseSettings):
    OPENAI_API_KEY: str
    OPENAI_API_BASE: str
    PORT: int = 8001

    class Config:
        env_file = ".env"

settings = Settings()