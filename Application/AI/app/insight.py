from __future__ import annotations

import re
from datetime import date, datetime
from typing import List, Optional, Union, Literal, Tuple

from fastapi import APIRouter
from pydantic import BaseModel, Field, AliasChoices, ConfigDict
from openai import OpenAI

from app.core.config import settings
from app.prompt import STYLE_BY_STAGE  # dict: {1: "...", 2: "...", ...}
import json
import logging
from collections import Counter, defaultdict

logger = logging.getLogger("uvicorn.error")


# ──────────────────────────────────────────────────────────────────────────────
# Logging helpers
# ──────────────────────────────────────────────────────────────────────────────
def _log_prompt(tag: str, messages: list[dict]):
    """LLM 프롬프트를 항상 운영 로그로 남김."""
    lines = [f"===== {tag} PROMPT ====="]
    for m in messages:
        role = (m.get("role") or "").upper()
        content = m.get("content", "")
        lines.append(f"[{role}]\n{content}\n")
    lines.append("===== END PROMPT =====")
    logger.info("\n".join(lines))


def _log_openai_resp(tag: str, resp):
    """LLM 원본 응답을 항상 운영 로그로 남김."""
    try:
        content = (resp.choices[0].message.content or "").strip()
    except Exception:
        content = "(no content)"
    finish = getattr(resp.choices[0], "finish_reason", None)

    lines = [f"===== {tag} RAW RESPONSE ====="]
    try:
        lines.append(
            f"id={getattr(resp, 'id', None)} "
            f"model={getattr(resp, 'model', None)} "
            f"created={getattr(resp, 'created', None)}"
        )
    except Exception:
        pass
    try:
        usage = getattr(resp, "usage", None)
        if usage:
            lines.append(
                f"usage: prompt={getattr(usage, 'prompt_tokens', None)} "
                f"completion={getattr(usage, 'completion_tokens', None)} "
                f"total={getattr(usage, 'total_tokens', None)}"
            )
    except Exception:
        pass
    if finish is not None:
        lines.append(f"finish_reason={finish}")

    # JSON이면 pretty-print
    try:
        parsed = json.loads(content)
        body = json.dumps(parsed, ensure_ascii=False, indent=2)
    except Exception:
        body = content

    lines.append("--- content ---\n" + body)
    lines.append("===== END RESPONSE =====")
    logger.info("\n".join(lines))


# ──────────────────────────────────────────────────────────────────────────────
# OpenAI client & router
# ──────────────────────────────────────────────────────────────────────────────
client = OpenAI(api_key=settings.OPENAI_API_KEY, base_url=settings.OPENAI_API_BASE)
router = APIRouter()


# ──────────────────────────────────────────────────────────────────────────────
# Models
# ──────────────────────────────────────────────────────────────────────────────
class CatAmt(BaseModel):
  category: str
  amount: int
  tx_count: Optional[int] = Field(
      None,
      alias="txCount",  # 출력/스키마용
      validation_alias=AliasChoices("txCount", "tx_count"),  # 입력 허용
  )
  model_config = ConfigDict(populate_by_name=True, extra="ignore")


class BudgetInfo(BaseModel):
  monthlyBudget: Optional[int] = None
  monthToDateSpend: Optional[int] = None
  yDailyBudget: Optional[int] = None
  yDailySpend: Optional[int] = None
  model_config = ConfigDict(populate_by_name=True, extra="ignore")


class DailyMeta(BaseModel):
  userName: Optional[str] = None
  user_id: Optional[Union[str, int]] = None
  userId: Optional[Union[str, int]] = None
  date: date
  currency: str = "KRW"
  model_config = ConfigDict(populate_by_name=True, extra="ignore")


class Tx(BaseModel):
  spendTime: datetime
  merchantName: str
  amount: int
  catType: Optional[str] = None
  model_config = ConfigDict(populate_by_name=True, extra="ignore")


class DailyInsightReq(BaseModel):
  meta: DailyMeta
  daily_category_spend: List[CatAmt] = Field(
      ...,
      alias="dailyCategorySpend",  # 출력/스키마용
      validation_alias=AliasChoices("dailyCategorySpend",
                                    "daily_category_spend"),
  )
  budget: Optional[BudgetInfo] = None
  prev_day_category_totals: Optional[List[CatAmt]] = Field(
      None,
      alias="prevDayCategoryTotals",
      validation_alias=AliasChoices("prevDayCategoryTotals",
                                    "prev_day_category_totals"),
  )
  rolling_7d_avg: Optional[List[CatAmt]] = Field(
      None,
      alias="rolling7dAvg",
      validation_alias=AliasChoices("rolling7dAvg", "rolling_7d_avg"),
  )
  transactions: Optional[List[Tx]] = None
  model_config = ConfigDict(populate_by_name=True, extra="ignore")


class Persona(BaseModel):
    name: str = "절약몬"
    stage: int = 3
    speech: Literal["반말", "해요체", "존댓말"] = "반말"
    length_hint: int = Field(28, ge=16, le=64)
    n_tips: int = Field(5, ge=3, le=8)
    lore: Optional[str] = None


class DailyTipsReq(DailyInsightReq):
    persona: Optional[Persona] = None


class DailyTipsRes(BaseModel):
    tips: List[str]


# ──────────────────────────────────────────────────────────────────────────────
# Helpers
# ──────────────────────────────────────────────────────────────────────────────
def _mk_user_label(meta: DailyMeta) -> str:
    return str(meta.userName or meta.user_id or meta.userId or "user")


def _compute_shares(req: DailyInsightReq):
    """카테고리 비중 계산."""
    total = sum(c.amount for c in req.daily_category_spend) or 1
    cats = sorted(
        [
            {
                "name": c.category,
                "amount": c.amount,
                "count": c.tx_count or 0,
                "share": c.amount / total,
            }
            for c in req.daily_category_spend
        ],
        key=lambda x: x["share"],
        reverse=True,
    )
    focus = [c for c in cats if c["share"] >= 0.20]
    avoid = [c for c in cats if c["share"] < 0.08]
    return total, cats, focus, avoid


# ──────────────────────────────────────────────────────────────────────────────
# ⬇⬇⬇ 강화된 습관 추출 로직 (모든 카테고리 커버) ⬇⬇⬇
# 시간대 정의
SLOTS: list[Tuple[str, int, int, str]] = [
    ("새벽", 2, 5,  "새벽(02-04시)"),
    ("아침", 5, 11, "아침(05-10시)"),
    ("점심", 11, 15, "점심(11-14시)"),
    ("오후", 15, 17, "오후(15-16시)"),
    ("저녁", 17, 21, "저녁(17-20시)"),
    ("야간", 21, 24, "야간(21-23시)"),
    ("심야", 0, 2,  "심야(00-01시)"),
]
SLOT_ORDER = {name: i for i, (name, _, _, _) in enumerate(SLOTS)}

# 카테고리 키워드(카테고리 태깅 부실 대비 보강)
KW = {
    "식비": ("식당", "분식", "도시락", "배달", "요기요", "배민", "쿠팡이츠"),
    "대형마트": ("마트", "이마트", "홈플러스", "롯데", "코스트코"),
    "카페, 간식": ("카페", "커피", "베이커리", "디저트"),
    "술, 유흥": ("호프", "포차", "주점", "술집", "바", "와인"),
    "쇼핑": ("몰", "백화점", "마켓", "스토어", "온라인"),
    "취미, 여가": ("공방", "수영장", "헬스", "볼링", "노래"),
    "미용": ("미용", "헤어", "네일", "왁싱", "피부"),
    "교육, 육아": ("학원", "수업", "교재", "키즈", "유치원", "보육"),
    "여행, 숙박": ("호텔", "모텔", "펜션", "게스트하우스", "리조트"),
    "교통": ("버스", "지하철", "택시", "철도", "KTX"),
    "주유": ("주유", "충전소", "충전"),
    "통신": ("통신", "요금", "데이터", "인터넷"),
}

def _slot_label(h: int) -> tuple[str, str]:
    for name, s, e, label in SLOTS:
        if s <= h < e or (s > e and (h >= s or h < e)):  # 심야 교차대 포함
            return name, label
    return "기타", "기타"

def _is_cat(t: Tx, cat_name: str) -> bool:
    c = (t.catType or "").strip()
    if cat_name in c:
        return True
    nm = (t.merchantName or "")
    return any(k in nm for k in KW.get(cat_name, ()))

def _pair_count_within(times: List[datetime], minutes: int) -> int:
    if len(times) < 2:
        return 0
    times = sorted(times)
    cnt = 0
    for i in range(1, len(times)):
        if (times[i] - times[i - 1]).total_seconds() <= minutes * 60:
            cnt += 1
    return cnt

def _slot_counts(ts: List[Tx]) -> Counter:
    c = Counter()
    for t in ts:
        s, label = _slot_label(t.spendTime.hour)
        c[(s, label)] += 1
    return c

def _weekend(d: datetime) -> bool:
    # 토:5, 일:6
    return d.weekday() >= 5

def _derive_tx_habits(
    transactions: Optional[List[Tx]],
    cats: Optional[List[CatAmt]] = None,
    max_items: int = 8,
) -> List[str]:
    """
    거래내역에서 카테고리별/시간대별/연속결제 패턴을 촘촘히 뽑아내서
    모델이 상호/금액 없이도 개인화된 팁을 생성할 수 있도록 신호를 만든다.
    """
    if not transactions:
        return []

    # 카테고리 버킷 구성
    buckets = {k: [] for k in KW.keys()}
    for t in transactions:
        for cat in KW.keys():
            if _is_cat(t, cat):
                buckets[cat].append(t)

    signals: List[dict] = []

    # 공통 펄스 규칙(대부분 카테고리에 적용)
    def add_common_pulse(cat: str, burst_min: int, group: str, label_word: str = "결제"):
        arr = buckets[cat]
        if not arr:
            return
        sc = _slot_counts(arr)
        if sc:
            (slot_name, slot_label), cnt = max(
                sc.items(), key=lambda kv: (kv[1], -SLOT_ORDER.get(kv[0][0], 99))
            )
            if sum(sc.values()) >= 2:
                signals.append(dict(
                    key=f"{cat}_peak",
                    text=f"{cat} {label_word} {len(arr)}건, 최빈 시간대는 {slot_label}",
                    score=7, group=group
                ))
        pairs = _pair_count_within([t.spendTime for t in sorted(arr, key=lambda x: x.spendTime)], burst_min)
        if pairs >= 1:
            signals.append(dict(
                key=f"{cat}_bursts",
                text=f"{cat} {burst_min}분 내 연속 {label_word} {pairs}회",
                score=6, group=group
            ))

    # 식비
    food = buckets["식비"]
    if food:
        sc = _slot_counts(food)
        night_cnt = sum(v for (s, _), v in sc.items() if s in ("야간", "심야", "새벽"))
        if night_cnt >= 1:
            signals.append(dict(key="food_night", text=f"야간·심야 식사 {night_cnt}건", score=9, group="식비"))
        delivery_cnt = sum(1 for t in food if any(k in (t.merchantName or "") for k in ("배달", "요기요", "배민", "쿠팡이츠")))
        if delivery_cnt >= 1:
            signals.append(dict(key="food_delivery", text=f"배달/앱 기반 식사 {delivery_cnt}건", score=7 if delivery_cnt == 1 else 8, group="식비"))
        if len(food) >= 2 and sc:
            (slot_name, slot_label), _ = max(sc.items(), key=lambda kv: (kv[1], -SLOT_ORDER.get(kv[0][0], 99)))
            signals.append(dict(key="food_peak", text=f"식비 결제 {len(food)}건, 최빈 시간대는 {slot_label}", score=8, group="식비"))
        pairs = _pair_count_within([t.spendTime for t in sorted(food, key=lambda x: x.spendTime)], 90)
        if pairs >= 1:
            signals.append(dict(key="food_bursts", text=f"식비 90분 내 연속 결제 {pairs}회", score=7, group="식비"))

    # 대형마트
    groc = buckets["대형마트"]
    if groc:
        gsc = _slot_counts(groc)
        evening = sum(v for (s, _), v in gsc.items() if s == "저녁")
        night = sum(v for (s, _), v in gsc.items() if s in ("야간", "심야"))
        if night >= 1:
            signals.append(dict(key="groc_night", text=f"야간 장보기 {night}건", score=9, group="대형마트"))
        elif evening >= 1:
            signals.append(dict(key="groc_evening", text=f"저녁 시간대 장보기 {evening}건", score=8, group="대형마트"))
        pairs = _pair_count_within([t.spendTime for t in sorted(groc, key=lambda x: x.spendTime)], 120)
        if pairs >= 1:
            signals.append(dict(key="groc_bursts", text=f"장보기 2시간 내 반복 결제 {pairs}회", score=6, group="대형마트"))

    # 카페, 간식
    cafe = buckets["카페, 간식"]
    if cafe:
        csc = _slot_counts(cafe)
        morning = sum(v for (s, _), v in csc.items() if s == "아침")
        afternoon = sum(v for (s, _), v in csc.items() if s == "오후")
        night = sum(v for (s, _), v in csc.items() if s in ("야간", "심야"))
        if morning >= 1:
            signals.append(dict(key="cafe_morning", text=f"아침 시간대 카페·간식 {morning}건", score=7, group="카페"))
        if afternoon >= 1:
            signals.append(dict(key="cafe_afternoon", text=f"오후 시간대 카페·간식 {afternoon}건", score=6, group="카페"))
        if night >= 1:
            signals.append(dict(key="cafe_night", text=f"야간 카페·간식 {night}건", score=8, group="카페"))
        pairs = _pair_count_within([t.spendTime for t in sorted(cafe, key=lambda x: x.spendTime)], 180)
        if pairs >= 1:
            signals.append(dict(key="cafe_bursts", text=f"카페·간식 3시간 내 연속 결제 {pairs}회", score=6, group="카페"))

    # 술, 유흥
    alc = buckets["술, 유흥"]
    if alc:
        asc = _slot_counts(alc)
        night = sum(v for (s, _), v in asc.items() if s in ("야간", "심야"))
        weekend = sum(1 for t in alc if _weekend(t.spendTime))
        if night >= 1:
            signals.append(dict(key="alc_night", text=f"야간·심야 주류/유흥 결제 {night}건", score=9, group="주류"))
        if weekend >= 1:
            signals.append(dict(key="alc_weekend", text=f"주말 시간대 주류/유흥 결제 {weekend}건", score=7, group="주류"))
        pairs = _pair_count_within([t.spendTime for t in sorted(alc, key=lambda x: x.spendTime)], 180)
        if pairs >= 1:
            signals.append(dict(key="alc_bursts", text=f"주류/유흥 3시간 내 연속 결제 {pairs}회", score=7, group="주류"))

    # 쇼핑
    shop = buckets["쇼핑"]
    if shop:
        ssc = _slot_counts(shop)
        night = sum(v for (s, _), v in ssc.items() if s in ("야간", "심야"))
        many = len(shop) >= 3
        if night >= 1:
            signals.append(dict(key="shop_night", text=f"야간 쇼핑 결제 {night}건", score=8, group="쇼핑"))
        if many:
            signals.append(dict(key="shop_many", text=f"쇼핑 결제 다건 발생 {len(shop)}건", score=7, group="쇼핑"))
        pairs = _pair_count_within([t.spendTime for t in sorted(shop, key=lambda x: x.spendTime)], 60)
        if pairs >= 1:
            signals.append(dict(key="shop_bursts", text=f"쇼핑 60분 내 연속 결제 {pairs}회", score=6, group="쇼핑"))

    # 취미, 여가
    hobby = buckets["취미, 여가"]
    if hobby:
        hsc = _slot_counts(hobby)
        weekend = sum(1 for t in hobby if _weekend(t.spendTime))
        evening = sum(v for (s, _), v in hsc.items() if s == "저녁")
        if weekend >= 1:
            signals.append(dict(key="hobby_weekend", text=f"주말 취미·여가 활동 결제 {weekend}건", score=6, group="취미"))
        if evening >= 1:
            signals.append(dict(key="hobby_evening", text=f"저녁 시간대 취미·여가 결제 {evening}건", score=6, group="취미"))
        add_common_pulse("취미, 여가", 120, group="취미", label_word="결제")

    # 미용
    beauty = buckets["미용"]
    if beauty:
        bsc = _slot_counts(beauty)
        weekend = sum(1 for t in beauty if _weekend(t.spendTime))
        morning = sum(v for (s, _), v in bsc.items() if s == "아침")
        if morning >= 1:
            signals.append(dict(key="beauty_morning", text=f"아침 시간대 미용 관리 {morning}건", score=6, group="미용"))
        if weekend >= 1:
            signals.append(dict(key="beauty_weekend", text=f"주말 미용 관리 결제 {weekend}건", score=6, group="미용"))
        add_common_pulse("미용", 180, group="미용", label_word="결제")

    # 교육, 육아
    edu = buckets["교육, 육아"]
    if edu:
        esc = _slot_counts(edu)
        weekend = sum(1 for t in edu if _weekend(t.spendTime))
        afternoon = sum(v for (s, _), v in esc.items() if s in ("오후", "저녁"))
        if weekend >= 1:
            signals.append(dict(key="edu_weekend", text=f"주말 교육·육아 활동 결제 {weekend}건", score=6, group="교육"))
        if afternoon >= 1:
            signals.append(dict(key="edu_after", text=f"오후/저녁 교육·육아 결제 {afternoon}건", score=6, group="교육"))
        add_common_pulse("교육, 육아", 120, group="교육", label_word="결제")

    # 여행, 숙박
    travel = buckets["여행, 숙박"]
    if travel:
        tsc = _slot_counts(travel)
        night = sum(v for (s, _), v in tsc.items() if s in ("야간", "심야"))
        weekend = sum(1 for t in travel if _weekend(t.spendTime))
        if night >= 1:
            signals.append(dict(key="travel_night", text=f"야간 여행·숙박 결제 {night}건", score=7, group="여행"))
        if weekend >= 1:
            signals.append(dict(key="travel_weekend", text=f"주말 여행·숙박 결제 {weekend}건", score=7, group="여행"))

    # 교통
    tran = buckets["교통"]
    if tran:
        tsc = _slot_counts(tran)
        morning = sum(v for (s, _), v in tsc.items() if s == "아침")
        evening = sum(v for (s, _), v in tsc.items() if s == "저녁")
        if morning >= 1 and evening >= 1:
            signals.append(dict(key="tran_commute", text=f"출퇴근 시간대 대중교통 이용 {len(tran)}회", score=7, group="교통"))
        pairs = _pair_count_within([t.spendTime for t in sorted(tran, key=lambda x: x.spendTime)], 60)
        if pairs >= 1:
            signals.append(dict(key="tran_transfer", text="대중교통 60분 내 2회 결제(환승 가능성)", score=5, group="교통"))

    # 주유
    fuel = buckets["주유"]
    if fuel:
        fsc = _slot_counts(fuel)
        night = sum(v for (s, _), v in fsc.items() if s in ("야간", "심야"))
        morning = sum(v for (s, _), v in fsc.items() if s == "아침")
        if night >= 1:
            signals.append(dict(key="fuel_night", text=f"야간 주유/충전 {night}건", score=7, group="주유"))
        if morning >= 1:
            signals.append(dict(key="fuel_morning", text=f"아침 시간대 주유/충전 {morning}건", score=6, group="주유"))
        add_common_pulse("주유", 180, group="주유", label_word="이용")

    # 통신(당일 탐지 한정)
    telco = buckets["통신"]
    if telco:
        if len(telco) == 1:
            s, _ = _slot_label(telco[0].spendTime.hour)
            label = next(lbl for nm, _, _, lbl in SLOTS if nm == s) if any(nm == s for nm, _, _, lbl in SLOTS) else "특정 시간대"
            signals.append(dict(key="telco_recurring", text=f"통신 정기 청구 가능, {label} 1회", score=5, group="통신"))

    # 종합 카테고리 신호(cats 사용 시)
    if cats:
        total_amt = sum(c.amount for c in cats) or 1
        top = max(cats, key=lambda x: x.amount)
        if top.amount / total_amt >= 0.5 and (top.category in buckets and buckets[top.category]):
            n = top.tx_count if top.tx_count is not None else "여러"
            signals.append(dict(key=f"share_{top.category}", text=f"{top.category} 비중이 높음, 결제 {n}건", score=7, group="share"))
        zero_priority = ["카페, 간식", "술, 유흥", "쇼핑", "주유"]
        zeros = [c.category for c in cats if c.amount == 0 and c.category in zero_priority]
        for cat in zeros[:2]:
            signals.append(dict(key=f"zero_{cat}", text=f"{cat} 지출 없음", score=4, group="zero"))

    # 충돌 정리
    keys = {s["key"] for s in signals}
    if "groc_night" in keys and "groc_evening" in keys:
        signals = [s for s in signals if s["key"] != "groc_evening"]

    # 정렬 & 다양성 보장
    signals.sort(key=lambda s: s["score"], reverse=True)

    out, used_groups = [], Counter()
    for s in signals:
        if used_groups[s["group"]] >= 3:
            continue
        txt = s["text"]
        if len(txt) < 8 or len(txt) > 55:
            continue
        if txt.count(",") > 1:
            continue
        out.append(txt)
        used_groups[s["group"]] += 1
        if len(out) >= max_items:
            break

    return out
# ⬆⬆⬆ 강화된 습관 추출 로직 끝 ⬆⬆⬆


def _mk_dump(req: DailyInsightReq) -> str:
    """LLM에 전달할 집계 덤프 + (있으면) 거래내역 요약 + 습관 추론."""
    lines: List[str] = []
    lines.append(f"[DATE] {req.meta.date} (user={_mk_user_label(req.meta)})")

    # 어제 집계
    lines.append("[YESTERDAY]")
    for c in sorted(req.daily_category_spend, key=lambda x: x.amount, reverse=True):
        suffix = "" if c.tx_count is None else f" (x{c.tx_count})"
        lines.append(f"- {c.category}:{c.amount}{suffix}")

    # 예산
    if req.budget:
        lines.append("[BUDGET]")
        if req.budget.monthlyBudget is not None:
            lines.append(f"- 월 예산: {req.budget.monthlyBudget}")
        if req.budget.monthToDateSpend is not None:
            lines.append(f"- 이번달 누적 지출(MTD): {req.budget.monthToDateSpend}")
        if req.budget.yDailyBudget is not None:
            lines.append(f"- 어제 하루 예산: {req.budget.yDailyBudget}")
        if req.budget.yDailySpend is not None:
            lines.append(f"- 어제 하루 지출: {req.budget.yDailySpend}")

    # 거래내역(토큰 보호: 최대 20건)
    if req.transactions:
        lines.append("[TRANSACTIONS]")
        for t in req.transactions[:20]:
            hhmm = t.spendTime.strftime("%H:%M")
            cat = f" ({t.catType})" if t.catType else ""
            lines.append(f"- {hhmm} {t.merchantName} {t.amount}{cat}")

        # 거래 습관 요약 (강화 버전, cats 함께 전달)
        habits = _derive_tx_habits(req.transactions, cats=req.daily_category_spend)
        if habits:
            lines.append("[TX_HABITS]")
            for h in habits:
                lines.append(f"- {h}")

    # 주석
    lines.append("[DATA_SEMANTICS]")
    lines.append("- [BUDGET]은 이번 달과 어제 하루 기준의 예산/지출 상황을 의미한다.")
    lines.append("- [YESTERDAY]는 어제 하루의 카테고리별 총합.")
    lines.append("- 괄호 (xN)은 거래 건수.")
    lines.append("- 금액은 총합(예: 4만원×2가 아니라 2건 합계 4만원).")
    lines.append("- [TRANSACTIONS]는 결제 시각 , 가맹점명 , 금액 (카테고리) 를 의미한다")
    return "\n".join(lines)


# ──────────────────────────────────────────────────────────────────────────────
# Tone & hygiene
# ──────────────────────────────────────────────────────────────────────────────
GAMEY_ENDINGS = ("해보자", "해봐", "좋겠어", "어때", "가보자")
EMO_WORDS = ("쓱", "싹", "톡", "툭", "살짝")  # 힌트용

def _limit_commas(s: str) -> str:
    """쉼표 1개 초과 시 1개만 남기고 나머지는 공백으로 치환."""
    if s.count(",") <= 1:
        return s
    first, *rest = s.split(",")
    rest_flat = " ".join(part.replace(",", " ") for part in rest)
    return (first + "," + rest_flat).strip()

def _trim_punct(s: str) -> str:
    return re.sub(r"[.!?…]+$", "", s).strip()

def _gameify_tone(s: str) -> str:
    s = _trim_punct(s)
    s = _limit_commas(s)
    if not s.endswith(GAMEY_ENDINGS):
        tail = " 해보자" if len(s) <= 42 else " 해봐"
        s = (s + tail).strip()
    return s[:60].strip()


# ──────────────────────────────────────────────────────────────────────────────
# Post-process & parsing
# ──────────────────────────────────────────────────────────────────────────────
def _split_tips(raw: str, n: int) -> List[str]:
    lines = [re.sub(r"^\s*(?:\d+[\).]|[-•*#])\s*", "", ln).strip() for ln in raw.replace("\r", "").split("\n")]
    tips = [ln for ln in lines if ln]
    return tips[:n]

def _parse_tips_json_first(raw: str, n: int) -> List[str]:
    try:
        obj = json.loads(raw)
        tips = obj.get("tips", [])
        if not isinstance(tips, list):
            return []
        tips = [str(t).strip() for t in tips if isinstance(t, (str, int, float)) and str(t).strip()]
        return tips[:n]
    except Exception:
        return []

def _enforce_independent(tips: List[str], n: int, min_len: int = 18) -> List[str]:
    banned_starts = ("그리고", "또", "그런", "이런", "그렇게", "그날", "그때")
    banned_words = ("미안", "죄송")  # 사과 금지
    clean, seen = [], set()
    for t in tips:
        s = (t or "").strip().rstrip("!.…")
        if len(s) < min_len:
            continue
        if s.startswith(banned_starts):
            continue
        if any(b in s for b in banned_words):
            continue
        key = re.sub(r"\s+", "", s)
        if key in seen:
            continue
        seen.add(key)
        clean.append(s)
        if len(clean) >= n:
            break
    return clean[:n]

def _fallback_tips(req: DailyInsightReq, n: int) -> List[str]:
    cats = sorted(req.daily_category_spend, key=lambda c: c.amount, reverse=True)
    out: List[str] = []
    if cats:
        out.append(f"{cats[0].category}는 한도부터 정하고, 메뉴를 미리 정해 충동을 줄여봐")
    if len(cats) > 1:
        out.append(f"{cats[1].category}는 주 {max(1, (cats[1].tx_count or 1))}회로 빈도 조절해봐")
    out += [
        "소액 결제는 모아 한 번에 처리해서 체감을 높여봐",
        "장보기는 리스트만 들고 가서 예정 외 품목을 피해봐",
        "외식이 있던 날엔 다음 끼니는 집밥으로 균형 맞춰봐",
    ]
    return out[:n]


# ──────────────────────────────────────────────────────────────────────────────
# Endpoint
# ──────────────────────────────────────────────────────────────────────────────
@router.post("/insights/daily-tips", response_model=DailyTipsRes)
def insights_daily_tips(req: DailyTipsReq):
    p = req.persona or Persona()
    stage = max(2, min(4, p.stage or 3))

    # Slim system prompt
    try:
        style_line = STYLE_BY_STAGE.get(stage, STYLE_BY_STAGE[3])
    except Exception:
        style_line = "친근한 반말. 차분한 칭찬+미세한 제안."

    SYS_PERSONA = (
        f"[persona] 너는 '{p.name}'. 게임 마스코트처럼 다정한 반말로 말해.\n"
        "- 대사를 만들 때, 직접 조언하되 게임 캐릭터가 사용자에게 말하듯이 몰입해서 답변을 생성한다.\n"
        f"[style_by_status]\n- 현재 말투: {style_line}\n"
        "[lore] 작은 선택이 성장을 만든다는 세계관을 은근히 드러내.\n"
        "[voice_flavor]\n"
        "- 훈계·사과·과장·이모지 금지.\n"
    )

    SYS_POLICY = (
        "[content_policy]\n"
        "- 불가피 지출(교통/주유/통신 등)은 특별한 근거 없으면 제외.\n"
    )

    SYS_FORMAT = (
        "[structure]\n"
        '- JSON 하나만 출력: {"tips":[5문장]}.\n'
        "- 다섯 문장은 서로 독립적이고 내용이 겹치지 않게 구성.\n"
        "- 최소 2문장은 [TX_HABITS] 또는 [TRANSACTIONS]에서 유추한 패턴을 반영한다.\n"
        "- 문장 길이 20~55자, 쉼표 최대 2개.\n"
    )

    sys = SYS_PERSONA + SYS_POLICY + SYS_FORMAT
    user_dump = _mk_dump(req)

    # 힌트: 예산 상황만 주입
    overspend_daily = bool(req.budget and (req.budget.yDailySpend or 0) > (req.budget.yDailyBudget or 0))
    overspend_mtd = bool(req.budget and (req.budget.monthToDateSpend or 0) > (req.budget.monthlyBudget or 0))

    hints = [
        "[hints]",
        f"- overspend_daily: {str(overspend_daily).lower()}",
        f"- overspend_mtd: {str(overspend_mtd).lower()}",
        "- tx_personalization: true",
    ]
    user_dump = user_dump + "\n" + "\n".join(hints)

    messages = [
        {"role": "system", "content": sys},
        {"role": "user", "content": user_dump},
    ]

    _log_prompt("DAILY_TIPS", messages)

    resp = None
    try:
        resp = client.chat.completions.create(
            model="gpt-4o-mini",
            temperature=0.6,
            response_format={"type": "json_object"},
            max_tokens=400,
            messages=messages,
        )
        raw = (resp.choices[0].message.content or "").strip()

        tips = _parse_tips_json_first(raw, n=p.n_tips) or _split_tips(raw, n=p.n_tips)
        tips = _enforce_independent(tips, n=p.n_tips, min_len=max(18, p.length_hint - 10))

        if len(tips) < p.n_tips:
            tips = (tips + _fallback_tips(req, p.n_tips))[:p.n_tips]

        tips = [_gameify_tone(t) for t in tips]

        return DailyTipsRes(tips=tips[:p.n_tips])

    except Exception as e:
        logger.exception("[DAILY_TIPS] OpenAI call or post-process failed: %s", e)
        tips = _fallback_tips(req, p.n_tips)
        tips = _enforce_independent(tips, n=p.n_tips, min_len=max(18, p.length_hint - 10))
        tips = [_gameify_tone(t) for t in tips]
        return DailyTipsRes(tips=tips[:p.n_tips])

    finally:
        if resp is not None:
            try:
                _log_openai_resp("DAILY_TIPS", resp)
            except Exception:
                pass
