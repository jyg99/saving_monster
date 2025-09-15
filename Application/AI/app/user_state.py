# app/user_state.py
import time

def stage_from_total_saving(total: int) -> int:
    """총 절약액 기준으로 진화 단계 산출"""
    if total < 100_000: return 1
    if total < 300_000: return 2
    if total < 600_000: return 3
    if total < 1_200_000: return 4
    return 5


def calc_user_state(mock_user: dict) -> dict:
    """mock_user 기반으로 서버 계산된 유저 상태 반환"""
    today = time.strftime("%Y-%m-%d")

    monthly_budget = int(mock_user["monthly_income"] * 0.3)
    monthly_spend = int(mock_user["monthly_spend"])
    y_daily_budget = monthly_budget // 30
    y_daily_spend = sum(x["amount"] for x in mock_user["daily_spend"])
    y_cash = max(0, y_daily_budget - y_daily_spend)

    return {
        "today": today,
        "monthly_budget": monthly_budget,
        "monthly_spend": monthly_spend,
        "y_daily_budget": y_daily_budget,
        "y_daily_spend": y_daily_spend,
        "y_cash": y_cash,
        "stage": stage_from_total_saving(mock_user["total_saving"]),
        "daily_spend": mock_user["daily_spend"],
        "total_saving": mock_user["total_saving"],
        "pet": mock_user["pet"],
        "pet_stats": mock_user["pet_stats"]
    }

def fmt_won(n: int | float) -> str:
  return f"{int(n):,}원"

def build_user_state_text(user: dict, today: str, monthly_budget: int,
    monthly_spend: int,
    y_daily_budget: int, y_daily_spend: int, y_cash: int,
    daily_spend: list[dict]) -> str:
  lines = [
    "[USER_STATE]",
    f"총 절약액: {fmt_won(user['total_saving'])}",
    f"펫: {user['pet']['name']} ({user['pet']['stage']}단계)",
    "스탯: " + ", ".join([
      f"HP {user['pet_stats']['hp']}", f"ATK {user['pet_stats']['atk']}",
      f"DEF {user['pet_stats']['def']}", f"SPD {user['pet_stats']['spd']}",
      f"CRIT {user['pet_stats']['crit']}"
    ]),
    f"어제 하루 지출 가능액: {fmt_won(y_daily_budget)}",
    f"어제 실제 지출액: {fmt_won(y_daily_spend)}",
    f"절약률: {round(max(0, (y_daily_budget - y_daily_spend) / max(1, y_daily_budget) * 100))}%",
    f"어제 지급된 캐시: {fmt_won(y_cash)}",
    f"이번달 지출 가능액: {fmt_won(monthly_budget)}",
    f"이번달 누적 지출액: {fmt_won(monthly_spend)}",
    f"오늘 날짜: {today}",
    "",
    "[daily_spend — 어제 기준]",
  ]
  for it in daily_spend:
    lines.append(f"- {it['category']}: {fmt_won(it['amount'])}")
  return "\n".join(lines)