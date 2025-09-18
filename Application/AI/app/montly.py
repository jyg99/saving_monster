# app/api/insights_monthly.py (요점만 발췌: 변경/추가 분)
from typing import List, Optional, Dict, Tuple
from datetime import date
from pydantic import BaseModel
from fastapi import APIRouter, HTTPException
import json, logging
from openai import OpenAI
from app.core.config import settings

router = APIRouter()
logger = logging.getLogger("uvicorn.error")
client = OpenAI(api_key=settings.OPENAI_API_KEY, base_url=settings.OPENAI_API_BASE)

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

class WeeklySpendItem(BaseModel):
    category: str
    total: int

class MonthlyWeek(BaseModel):
    period: Period
    weeklySpend: List[WeeklySpendItem] = []
    weeklyTips: Optional[str] = None

class MonthlyBriefReq(BaseModel):
    period: Period
    meta: Meta
    budget: Optional[Budget] = None
    weekly: List[MonthlyWeek] = []


class MonthlyBriefRes(BaseModel):
    summary: str   # 2~4문장, 120~300자 권장

def _aggregate_monthly(weeks: List[MonthlyWeek]) -> Tuple[Dict[str, int], List[int]]:
    cat_totals: Dict[str, int] = {}
    week_totals: List[int] = []
    for wk in weeks:
        wsum = 0
        for item in wk.weeklySpend:
            cat_totals[item.category] = cat_totals.get(item.category, 0) + int(item.total or 0)
            wsum += int(item.total or 0)
        week_totals.append(wsum)
    return cat_totals, week_totals

def _topn(d: Dict[str, int], n: int = 3):
    return sorted(d.items(), key=lambda kv: kv[1], reverse=True)[:n]

def _mk_month_dump(req: MonthlyBriefReq) -> str:
    u = req.meta.userName or "user"
    lines: List[str] = []
    lines.append(f"[RANGE] {req.period.startDate} ~ {req.period.endDate} (user={u})")

    if req.budget:
        mb = req.budget.monthlyBudget
        mtd = req.budget.monthToDateSpend
        lines.append("[BUDGET]")
        if mb is not None:  lines.append(f"- monthlyBudget:{mb}")
        if mtd is not None: lines.append(f"- monthToDateSpend:{mtd}")
        if (mb is not None) and (mtd is not None):
            delta = mtd - mb
            status = "OVER" if delta > 0 else "UNDER"
            lines.append(f"- budgetStatus:{status}, delta:{delta}")

    month_cat_totals, week_totals = _aggregate_monthly(req.weekly)
    lines.append("[WEEK_SPLITS]")
    for i, wk in enumerate(req.weekly, start=1):
        wsum = sum(x.total for x in wk.weeklySpend)
        top2 = _topn({x.category: x.total for x in wk.weeklySpend}, 2)
        tops = ", ".join([f"{c}:{v}" for c, v in top2]) if top2 else "(none)"
        lines.append(f"- W{i} {wk.period.startDate}~{wk.period.endDate} total:{wsum} top:{tops}")

    lines.append("[MONTH_TOTALS]")
    for c, v in sorted(month_cat_totals.items(), key=lambda kv: kv[1], reverse=True):
        lines.append(f"- {c}:{v}")

    if len(week_totals) >= 2:
        lines.append("[WEEKLY_TREND]")
        for i in range(1, len(week_totals)):
            diff = week_totals[i] - week_totals[i-1]
            lines.append(f"- W{i}->{i+1}: diff:{diff}")

    tips = [wk.weeklyTips for wk in req.weekly if wk.weeklyTips]
    if tips:
        lines.append("[WEEKLY_TIPS]")
        for i, t in enumerate(tips, start=1):
            lines.append(f"- W{i}: {t}")


    lines.append("[GUIDE]")
    lines.append("- 월간 소비 패턴을 한 문단(2~4문장, 160~320자)으로 요약한다.")
    lines.append("- 지출 집중 카테고리, 주차 추세, 예산 초과/미달 여부를 간결히 포함한다.")
    lines.append("- 마지막에 다음 달 개선 방향과 유지할 장점을 한 문장으로 제안한다.")
    lines.append("- 이모지/사과/추측/과장 금지, 다정한 반말.")
    lines.append('- JSON 하나만 출력: {"summary":"한 문단 텍스트"}')
    return "\n".join(lines)

def _prompt_messages_month(dump: str) -> list[dict]:
    SYS = (
        "[role] 너는 자산관리 컨설턴트이며, 말투는 게임 마스코트처럼 다정한 반말.\n"
        "[style] 데이터 사실만 근거로 간결하게. 이모지/사과/추측/과장 금지.\n"
        '[format] JSON만 출력: {"summary":"한 문단(2~4문장, 120~300자)"}\n'
        "데이터에 없는 사실은 말하지 마.\n"
    )
    return [
        {"role": "system", "content": SYS},
        {"role": "user", "content": dump},
    ]

def _try_llm_month(messages: list[dict]) -> str:
    resp = client.chat.completions.create(
        model="gpt-4o-mini",
        temperature=0.4,
        response_format={"type": "json_object"},
        max_tokens=360,
        messages=messages,
    )
    raw = (resp.choices[0].message.content or "").strip()
    try:
        obj = json.loads(raw)
        text = str(obj.get("summary", "")).strip()
        return text if text else raw
    except Exception:
        return raw

@router.post("/insights/monthly-brief", response_model=MonthlyBriefRes)
def insights_monthly_brief(req: MonthlyBriefReq):
    if not req.weekly:
        raise HTTPException(status_code=400, detail="weekly 배열이 비어 있습니다.")
    dump = _mk_month_dump(req)
    logger.info("===== MONTHLY_BRIEF PROMPT =====\n%s\n==============================", dump)
    summary = _try_llm_month(_prompt_messages_month(dump))
    # 간단 길이 보정(선택): 너무 길면 잘라주기
    if len(summary) > 600:
        summary = summary[:600].rstrip()
    return MonthlyBriefRes(summary=summary)
