package com.ssafy.jeolyakmon.report.util;


import java.time.LocalDate;
import java.time.YearMonth;
import java.time.temporal.ChronoField;
import java.util.ArrayList;
import java.util.List;

public final class WeekOfMonthUtils {

    private WeekOfMonthUtils() {}

    /** 월 기준 몇 주차인지 (1부터 시작) */
    public static int weekIndexOfMonth(LocalDate date) {
        if (date == null) date = LocalDate.now();
        return date.get(ChronoField.ALIGNED_WEEK_OF_MONTH);
    }

    /** 주차의 시작일(달의 1일부터 7일 블록) */
    public static LocalDate weekStartOfMonth(LocalDate date) {
        if (date == null) date = LocalDate.now();
        LocalDate first = date.withDayOfMonth(1);
        int weekIdx = weekIndexOfMonth(date);           // 1,2,3,4,5 …
        return first.plusDays((long) (weekIdx - 1) * 7);
    }

    /** 주차의 종료일(시작+6, 단 월말을 넘지 않도록 clamp) */
    public static LocalDate weekEndOfMonth(LocalDate date) {
        LocalDate start = weekStartOfMonth(date);
        LocalDate end = start.plusDays(6);
        LocalDate last = date.withDayOfMonth(date.lengthOfMonth());
        return end.isAfter(last) ? last : end;
    }

    /** 해당 YearMonth를 월 기준 주차로 모두 쪼개기 (1주차~N주차) */
    public static List<WeekRange> weekRangesOfMonth(YearMonth ym) {
        List<WeekRange> ranges = new ArrayList<>();
        LocalDate first = ym.atDay(1);
        LocalDate last  = ym.atEndOfMonth();

        LocalDate curStart = first;
        int idx = 1;
        while (!curStart.isAfter(last)) {
            LocalDate curEnd = curStart.plusDays(6);
            if (curEnd.isAfter(last)) curEnd = last;
            ranges.add(new WeekRange(idx++, curStart, curEnd));
            curStart = curStart.plusDays(7);
        }
        return ranges;
    }

    /** 주차 구간 DTO */
    public static final class WeekRange {
        public final int weekIndex;       // 1-based
        public final LocalDate start;     // 포함
        public final LocalDate end;       // 포함
        public WeekRange(int weekIndex, LocalDate start, LocalDate end) {
            this.weekIndex = weekIndex; this.start = start; this.end = end;
        }
        @Override public String toString() {
            return "Week " + weekIndex + " [" + start + " ~ " + end + "]";
        }
    }
}
