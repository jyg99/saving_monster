# app/user_state.py
import time


def _as_int(x, default=0) -> int:
  if x is None:
    return default
  try:
    return int(x)
  except Exception:
    try:
      return int(float(x))
    except Exception:
      return default


def calc_user_state(payload: dict) -> dict:
  # 날짜/이름
  username = payload.get("username") or "anonymous"
  today = payload.get("today") or time.strftime("%Y-%m-%d")
  period_start = payload.get("periodStart")
  as_of_date = payload.get("asOfDate")

  # 금융
  monthly_budget = _as_int(payload.get("monthlyBudget"), 0)
  monthly_spend = _as_int(payload.get("monthToDateSpend"), 0)
  y_daily_budget = _as_int(payload.get("yDailyBudget"), 0)
  y_daily_spend = _as_int(payload.get("yDailySpend"), 0)
  y_cash = _as_int(payload.get("yCash"), 0)
  total_saving = _as_int(payload.get("totalSavings"), 0)

  # 펫/스탯 (그대로 매핑, 기본만 보정)
  pet_info = payload.get("petInfo") or {}
  stats_src = pet_info.get("stats") or {}

  stage = _as_int(payload.get("stage"), _as_int(pet_info.get("stage"), 1))

  pet = {
    "name": pet_info.get("name") or "pet",
    "stage": stage,
  }
  pet_stats = {
    "hp": _as_int(stats_src.get("hp"), 0),
    "atk": _as_int(stats_src.get("atk"), 0),
    "def": _as_int(stats_src.get("def"), 0),
    "spd": _as_int(stats_src.get("spd"), 0),
    "crit": _as_int(stats_src.get("crit"), 0),
  }

  # 리스트(그대로 매핑)
  daily_spend_list = payload.get("dailySpend") or []

  # 내부 키로만 정리해서 반환
  return {
    "username": username,
    "today": today,
    "monthly_budget": monthly_budget,
    "monthly_spend": monthly_spend,
    "y_daily_budget": y_daily_budget,
    "y_daily_spend": y_daily_spend,
    "y_cash": y_cash,
    "total_saving": total_saving,
    "stage": stage,
    "pet": pet,
    "pet_stats": pet_stats,
    "daily_spend": daily_spend_list,
    "period_start": period_start,
    "as_of_date": as_of_date,
    "_raw": payload,
  }

def fmt_won(n: int | float) -> str:
    return f"{int(n):,}원"


def build_user_state_text(user: dict, today: str, monthly_budget: int,
    monthly_spend: int,
    y_daily_budget: int, y_daily_spend: int, y_cash: int,
    daily_spend: list[dict]) -> str:
  lines = [
    "[USER_STATE]",
    f"사용자: {user.get('username', 'anonymous')}",
    f"총 절약액: {fmt_won(user.get('total_saving', 0))}",
    f"펫: {user.get('pet', {}).get('name', 'pet')} ({user.get('pet', {}).get('stage', 1)}단계)",
    "스탯: " + ", ".join([
      f"HP {user.get('pet_stats', {}).get('hp', 0)}",
      f"ATK {user.get('pet_stats', {}).get('atk', 0)}",
      f"DEF {user.get('pet_stats', {}).get('def', 0)}",
      f"SPD {user.get('pet_stats', {}).get('spd', 0)}",
      f"CRIT {user.get('pet_stats', {}).get('crit', 0)}",
    ]),
    f"어제 하루 지출 가능액: {fmt_won(y_daily_budget)}",
    f"어제 실제 지출액: {fmt_won(y_daily_spend)}",
    f"절약률: {round(max(0, (y_daily_budget - y_daily_spend) / max(1, y_daily_budget) * 100))}%",
    f"어제 지급된 캐시: {fmt_won(y_cash)}",
    f"이번달 지출 가능액: {fmt_won(monthly_budget)}",
    f"이번달 누적 지출액(MTD): {fmt_won(monthly_spend)}",
    f"오늘 날짜: {today}",
    "",
    "[daily_spend — 어제 기준]",
  ]
  for it in daily_spend:
    cat = (it.get('category') or it.get('name') or '?')
    amt = int(it.get('amount') or 0)
    lines.append(f"- {cat}: {fmt_won(amt)}")
  return "\n".join(lines)

# def build_user_state_text(user: dict, today: str, monthly_budget: int,
#     monthly_spend: int,
#     y_daily_budget: int, y_daily_spend: int, y_cash: int,
#     daily_spend: list[dict]) -> str:
#   lines = [
#     "[USER_STATE]",
#     f"총 절약액: {fmt_won(user['total_saving'])}",
#     f"펫: {user['pet']['name']} ({user['pet']['stage']}단계)",
#     "스탯: " + ", ".join([
#       f"HP {user['pet_stats']['hp']}", f"ATK {user['pet_stats']['atk']}",
#       f"DEF {user['pet_stats']['def']}", f"SPD {user['pet_stats']['spd']}",
#       f"CRIT {user['pet_stats']['crit']}"
#     ]),
#     f"어제 하루 지출 가능액: {fmt_won(y_daily_budget)}",
#     f"어제 실제 지출액: {fmt_won(y_daily_spend)}",
#     f"절약률: {round(max(0, (y_daily_budget - y_daily_spend) / max(1, y_daily_budget) * 100))}%",
#     f"어제 지급된 캐시: {fmt_won(y_cash)}",
#     f"이번달 지출 가능액: {fmt_won(monthly_budget)}",
#     f"이번달 누적 지출액: {fmt_won(monthly_spend)}",
#     f"오늘 날짜: {today}",
#     "",
#     "[daily_spend — 어제 기준]",
#   ]
#   for it in daily_spend:
#     lines.append(f"- {it['category']}: {fmt_won(it['amount'])}")
#   return "\n".join(lines)

