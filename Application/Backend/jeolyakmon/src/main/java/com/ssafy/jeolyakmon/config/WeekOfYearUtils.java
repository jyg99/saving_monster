package com.ssafy.jeolyakmon.config;

import org.springframework.stereotype.Service;

import java.time.*;
import java.time.temporal.*;
import java.util.Locale;
import static java.time.temporal.TemporalAdjusters.previousOrSame;
import static java.time.DayOfWeek.MONDAY;

@Service
public class WeekOfYearUtils {


    public LocalDate lastWeekStartDate(LocalDate date){
        if(date == null) date = LocalDate.now();
        LocalDate thisSunday = date.with(TemporalAdjusters.previousOrSame(DayOfWeek.MONDAY));
        LocalDate lastWeekStartDate = thisSunday.minusWeeks(1);
        return lastWeekStartDate;
    }

    public LocalDate lastWeekEndDate(LocalDate date){
        if(date == null) date = LocalDate.now();
        LocalDate thisSunday = date.with(TemporalAdjusters.previousOrSame(DayOfWeek.MONDAY));
        LocalDate lastWeekStartDate = thisSunday.minusWeeks(1);
        LocalDate lastWeekEndDate = lastWeekStartDate.plusDays(6);
        return lastWeekEndDate;
    }

    /** ISO/KR 기준 1년 단위 주차 (1~52/53) */
    public static int weekOfYear(LocalDate date) {
        if (date == null) date = LocalDate.now();
        WeekFields wf = WeekFields.of(Locale.KOREA);
        return date.get(wf.weekOfYear());
    }

    /** ISO/KR 기준 월 단위 주차 */
    public static int weekOfMonth(LocalDate date) {
        if (date == null) date = LocalDate.now();
        WeekFields wf = WeekFields.of(Locale.KOREA);
        return date.get(wf.weekOfMonth());
    }

    /** 연도 (ISO 규칙으로 주차가 다른 해에 속할 수 있음 주의) */
    public static int weekBasedYear(LocalDate date) {
        WeekFields wf = WeekFields.of(Locale.KOREA);
        return date.get(wf.weekBasedYear());
    }

    /** 특정 연도 + 주차 → 그 주차의 시작일(월요일) */
    public static LocalDate weekStart(int year, int week) {
        WeekFields wf = WeekFields.of(Locale.KOREA);
        LocalDate date = LocalDate.of(year, 1, 4); // ISO: 1월 4일은 항상 첫 주에 속함
        return date.with(wf.weekOfYear(), week)
                .with(TemporalAdjusters.previousOrSame(DayOfWeek.MONDAY));
    }

    /** 특정 연도 + 주차 → 그 주차의 종료일(일요일) */
    public static LocalDate weekEnd(int year, int week) {
        return weekStart(year, week).with(TemporalAdjusters.nextOrSame(DayOfWeek.SUNDAY));
    }

    public static LocalDate todayKST(String targetDate) {
        return (targetDate == null || targetDate.isBlank())
                ? LocalDate.now(ZoneId.of("Asia/Seoul"))
                : LocalDate.parse(targetDate);
    }
    public static LocalDate lastWeekStart(LocalDate base) {
        return base.with(previousOrSame(MONDAY)).minusWeeks(1);
    }
    public static LocalDate[] monthRange(LocalDate base, String mode) {
        LocalDate monthStart = "CLOSED".equalsIgnoreCase(mode)
                ? base.minusMonths(1).withDayOfMonth(1)
                : base.withDayOfMonth(1);      // MTD
        LocalDate monthEnd = monthStart.plusMonths(1).minusDays(1);
        return new LocalDate[]{monthStart, monthEnd};
    }


}
