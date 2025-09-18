from typing import List, Optional, Dict
from datetime import date, timedelta
from pydantic import BaseModel
from fastapi import APIRouter
import json, logging

from openai import OpenAI
from app.core.config import settings

router = APIRouter()
logger = logging.getLogger("uvicorn.error")
client = OpenAI(api_key=settings.OPENAI_API_KEY, base_url=settings.OPENAI_API_BASE)

# ===== 입력/출력 모델 =====
class Period(BaseModel):
    startDate: date
    endDate: date

class Meta(BaseModel):
    userName: Optional[str] = "user"
    date: date
    currency: str = "KRW"

class Budget(BaseModel):
    monthlyBudget: Optional[int] = None
    monthToDateSpend: Optional[int] = None

class Tip(BaseModel):
    date: date
    text: str

class DailySpendItem(BaseModel):
    date: date
    category: str
    amount: int

class WeeklySpendItem(BaseModel):
    category: str
    total: int

class WeeklyBriefReq(BaseModel):
    period: Period
    meta: Meta
    budget: Optional[Budget] = None
    tips: List[Tip] = []
    dailySpend: List[DailySpendItem] = []
    weeklySpend: List[WeeklySpendItem] = []

class WeeklyBriefRes(BaseModel):
    summary: str  # 한 개의 문자열(두 문장 내외 권장)

# ===== 내부 유틸 (플래그/룰 없음: 덤프만 전달) =====
def _daterange(a: date, b: date):
    d = a
    while d <= b:
        yield d
        d += timedelta(days=1)

def _mk_compact_dump(req: WeeklyBriefReq) -> str:
    """모델에 그대로 줄 간결한 데이터 덤프(키워드 플래그/룰 없음)."""
    lines: List[str] = []
    u = req.meta.userName or "user"
    lines.append(f"[RANGE] {req.period.startDate} ~ {req.period.endDate} (user={u})")

    # 예산(있으면)
    if req.budget:
        mb = req.budget.monthlyBudget
        mtd = req.budget.monthToDateSpend
        lines.append("[BUDGET]")
        if mb is not None:  lines.append(f"- monthlyBudget:{mb}")
        if mtd is not None: lines.append(f"- monthToDateSpend:{mtd}")

    # 주간 합계(큰 순)
    lines.append("[WEEKLY_TOTALS]")
    ws = sorted(req.weeklySpend, key=lambda x: int(x.total or 0), reverse=True)
    for w in ws:
        lines.append(f"- {w.category}:{int(w.total or 0)}")

    # 일별 합(날짜별로 카테고리 합쳐 한 줄)
    lines.append("[DAILY_SPEND]")
    day_map: Dict[date, Dict[str, int]] = {}
    for it in req.dailySpend:
        day_map.setdefault(it.date, {})
        day_map[it.date][it.category] = day_map[it.date].get(it.category, 0) + int(it.amount or 0)
    for d in _daterange(req.period.startDate, req.period.endDate):
        cats = day_map.get(d)
        if not cats:
            lines.append(f"- {d}: (no spend)")
        else:
            cats_str = ", ".join([f"{k}:{v}" for k, v in sorted(cats.items(), key=lambda kv: kv[1], reverse=True)])
            lines.append(f"- {d}: {cats_str}")

    # 일일 조언 원문(최대 20개)
    if req.tips:
        lines.append("[TIPS]")
        for t in req.tips[:20]:
            lines.append(f"- {t.date}: {t.text}")

    # 출력 지시(포맷은 단일 문자열)
    lines.append("[GUIDE]")
    lines.append("- 위 데이터만 근거로 일주일 전체의 소비 추세를 요약한다.")
    lines.append("- 어떤 요일/카테고리에서 소비가 집중되었는지, 어떤 항목이 예산 초과에 기여했는지 간단히 짚어준다.")
    lines.append("- 마지막에는 개선 방향(예: 특정 요일/항목을 줄이는 방법)을 1~2문장으로 제안한다.")
    lines.append("- 총 길이 80~180자 권장, 과장/이모지/추측 금지.")
    lines.append("전체는 2~3문장으로 구성된 한 단락, 80~200자 권장.")
    lines.append("자산관리 컨설턴트의 분석+캐릭터처럼 다정한 반말 톤.")
    return "\n".join(lines)

def _prompt_messages(dump: str) -> list[dict]:
    SYS = (
        "[role] 너는 자산관리 컨설턴트다. 다만 말투는 게임 마스코트처럼 다정한 반말.\n"
        "[style]\n"
        "- 데이터 사실만 근거로 간결하게 말해. 과장/이모지/사과 금지.\n"
        "[format]\n"
        '- JSON 하나만 출력: {"summary":"두 문장 내외의 한 단락"}\n'
        "- 총 80~180자 권장, 문장은 1~3문장 이내.\n"
        "- 데이터에 없는 사실은 추정하지 말 것.\n"
    )
    return [
        {"role": "system", "content": SYS},
        {"role": "user", "content": dump},
    ]

def _try_llm(messages: list[dict]) -> str:
    resp = client.chat.completions.create(
        model="gpt-4o-mini",
        temperature=0.6,
        response_format={"type": "json_object"},
        max_tokens=256,
        messages=messages,
    )
    raw = (resp.choices[0].message.content or "").strip()
    try:
        obj = json.loads(raw)
        text = str(obj.get("summary", "")).strip()
    except Exception:
        # 혹시 JSON이 아니면 전체를 한 문단으로 간주
        text = raw
    return text  # 가공/필터/길이조정/이모지제거/폴백 없음

@router.post("/insights/weekly-brief", response_model=WeeklyBriefRes)
def insights_weekly_brief(req: WeeklyBriefReq):
    dump = _mk_compact_dump(req)
    logger.info("===== WEEKLY_BRIEF PROMPT =====\n%s\n==============================", dump)

    # 한 번 호출해서 그대로 반환
    text = _try_llm(_prompt_messages(dump))
    return WeeklyBriefRes(summary=text)