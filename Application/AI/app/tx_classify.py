# app/tx_classify.py
from __future__ import annotations

from typing import List, Optional, Dict
from pydantic import BaseModel, Field
from fastapi import APIRouter
from openai import OpenAI
import json, logging

from app.core.config import settings

logger = logging.getLogger("uvicorn.error")
router = APIRouter()
client = OpenAI(api_key=settings.OPENAI_API_KEY, base_url=settings.OPENAI_API_BASE)

# ──────────────────────────────────────────────────────────────────────────────
# Logging helpers (insights_daily_tips 스타일)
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
# I/O 모델
# ──────────────────────────────────────────────────────────────────────────────
CATEGORIES = [
    "식비",
    "카페, 간식",
    "술, 유흥",
    "쇼핑",
    "취미, 여가",
    "미용",
    "여행, 숙박",
]

class TxInput(BaseModel):
    transId: str
    merchantName: str
    # 들어올 수도 있는 값들(무시)
    amount: Optional[int] = None
    catType: Optional[str] = None  # 상위(catType)는 항상 "생활"만 온다는 전제

class TxClassified(BaseModel):
    transId: str
    merchantName: str
    catType: str = Field(description="위 7개 카테고리 중 하나")

class ClassifyReq(BaseModel):
    items: List[TxInput]

class ClassifyRes(BaseModel):
    results: List[TxClassified]

# ──────────────────────────────────────────────────────────────────────────────
# 유틸: 상호명 정규화(LLM 응답 매칭 안정화)
# ──────────────────────────────────────────────────────────────────────────────
def _norm(name: str) -> str:
    """
    - 앞뒤 공백 제거
    - 소문자화
    - 하이픈/언더스코어를 공백으로
    - 다중 공백을 단일 공백으로
    """
    if not name:
        return ""
    n = name.strip().lower()
    n = n.replace("-", " ").replace("_", " ")
    n = " ".join(n.split())
    return n

# ──────────────────────────────────────────────────────────────────────────────
# LLM 분류
# ──────────────────────────────────────────────────────────────────────────────
_SYS = (
    "너는 카드 가맹점명을 한국 지출 카테고리로 분류하는 도우미야.\n"
    "반드시 아래 7개 중 하나만 골라.\n"
    f"- 카테고리: {', '.join(CATEGORIES)}\n"
    "규칙:\n"
    "- 가맹점명이 카페/제과/커피류면 '카페, 간식'.\n"
    "- 패스트푸드/식당/배달앱/치킨/피자 등은 '식비'.\n"
    "- 주점/바/와인 등은 '술, 유흥'.\n"
    "- 백화점/온라인몰/마켓 등은 '쇼핑'.\n"
    "- 노래방/헬스/클라이밍/영화관 등은 '취미, 여가'.\n"
    "- 미용실/네일/왁싱/피부관리 등은 '미용'.\n"
    "- 호텔/모텔/리조트/펜션/여행사는 '여행, 숙박'.\n"
    "출력 형식(JSON만): {'results':[{'merchantName':'...','catType':'...'}, ...]}\n"
)

def _llm_classify_unique(merchants: List[str]) -> Dict[str, str]:
    """
    고유 상호명들만 LLM으로 분류.
    반환: {normalized_merchantName: catType}
    """
    if not merchants:
        return {}

    # 고유화(정규화 키로)
    uniq_norms: list[str] = []
    seen = set()
    original_by_norm: Dict[str, str] = {}
    for m in merchants:
        k = _norm(m)
        if not k or k in seen:
            continue
        seen.add(k)
        uniq_norms.append(k)
        original_by_norm[k] = m  # 대표 원문 저장

    user_content = "다음 가맹점명을 위 7개 카테고리로 분류해.\n" + \
                   "\n".join(f"- {original_by_norm[k]}" for k in uniq_norms)

    messages = [
        {"role": "system", "content": _SYS},
        {"role": "user", "content": user_content},
    ]
    _log_prompt("TX_CLASSIFY", messages)

    resp = None
    try:
        resp = client.chat.completions.create(
            model="gpt-4o-mini",
            temperature=0.2,
            response_format={"type": "json_object"},
            messages=messages,
        )
        raw = (resp.choices[0].message.content or "").strip()
    except Exception as e:
        logger.exception("[tx_classify] OpenAI call failed: %s", e)
        return {}
    finally:
        if resp is not None:
            try:
                _log_openai_resp("TX_CLASSIFY", resp)
            except Exception:
                pass

    try:
        obj = json.loads(raw)
        arr = obj.get("results", [])
        out: Dict[str, str] = {}
        for it in arr:
            name = str(it.get("merchantName", "")).strip()
            cat  = str(it.get("catType", "")).strip()
            if not name or cat not in CATEGORIES:
                continue
            out[_norm(name)] = cat
        logger.info("[tx_classify] mapped %d/%d merchants via LLM", len(out), len(uniq_norms))
        return out
    except Exception:
        logger.warning("[tx_classify] LLM JSON parse failed: %s", raw)
        return {}

# ──────────────────────────────────────────────────────────────────────────────
# Public 함수 & API
# ──────────────────────────────────────────────────────────────────────────────
def classify_transactions(items: List[TxInput]) -> List[TxClassified]:
    """
    생활(catType='생활')만 들어온다는 전제로 모든 항목을 LLM으로 분류.
    - 입력 순서/갯수 그대로 반환
    - 같은 상호가 여러 건이어도 각각 결과를 만듦
    - LLM이 못 준 건 '식비'로 폴백
    """
    merchants = [it.merchantName for it in items]
    logger.info("[tx_classify] incoming items=%d distinct_merchants=%d",
                len(items), len(set(_norm(m) for m in merchants)))

    llm_map = _llm_classify_unique(merchants)

    def pick(merchant: str) -> str:
        cat = llm_map.get(_norm(merchant), "").strip()
        return cat if cat in CATEGORIES else "식비"

    results = [
        TxClassified(
            transId=it.transId,
            merchantName=it.merchantName,
            catType=pick(it.merchantName),
        )
        for it in items
    ]
    logger.info("[tx_classify] classified results=%d (fallback_to_식비=%d)",
                len(results),
                sum(1 for r in results if r.catType == "식비" and _norm(r.merchantName) not in llm_map))
    return results

@router.post("/classify/transactions", response_model=ClassifyRes)
def classify_endpoint(req: ClassifyReq) -> ClassifyRes:
    res = classify_transactions(req.items)
    return ClassifyRes(results=res)
