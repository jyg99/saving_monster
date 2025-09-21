package com.ssafy.jeolyakmon.config;

import org.springframework.stereotype.Service;
import java.time.*;
import java.time.temporal.*;
import java.util.*;

@Service
public class WeekOfYearUtils {


    public LocalDate lastWeekStartDate(LocalDate date){
        if(date == null) date = LocalDate.now();
        LocalDate thisSunday = date.with(TemporalAdjusters.previousOrSame(DayOfWeek.MONDAY));
        LocalDate lastWeekStartDate = thisSunday.minusWeeks(1);
        return lastWeekStartDate;
    }

    public LocalDate lastWeekEndDate(LocalDate date) {
        if (date == null) date = LocalDate.now();
        LocalDate weekStart = date.with(TemporalAdjusters.previousOrSame(DayOfWeek.MONDAY));
        LocalDate targetStart = date.equals(weekStart) ? weekStart : weekStart.minusWeeks(1);
        return targetStart.plusDays(6);
    }

    // 이번달 1일 기준 지난달의 '첫 월요일'
    public static LocalDate firstMondayOfPrevMonth(LocalDate thisMonthFirstDay) {
        if (thisMonthFirstDay == null) thisMonthFirstDay = LocalDate.now();
        YearMonth prev = YearMonth.from(thisMonthFirstDay).minusMonths(1);
        return prev.atDay(1).with(TemporalAdjusters.firstInMonth(DayOfWeek.MONDAY));
    }

    public static LocalDate lastSundayOfPrevMonthWeek(LocalDate base) {
        if (base == null) base = LocalDate.now();
        YearMonth prev = YearMonth.from(base).minusMonths(1);
        // 지난달의 '마지막 월요일'
        LocalDate lastMonday = prev.atEndOfMonth()
                .with(TemporalAdjusters.lastInMonth(DayOfWeek.MONDAY));
        // 그 주의 '일요일'
        return lastMonday.plusDays(6);
    }

    // 이번달 1일 기준 지난달의 모든 '월요일' (첫 주 ~ 마지막 주)
    public static List<LocalDate> mondaysOfPrevMonth(LocalDate thisMonthFirstDay) {
        if (thisMonthFirstDay == null) thisMonthFirstDay = LocalDate.now();
        YearMonth prev = YearMonth.from(thisMonthFirstDay).minusMonths(1);

        LocalDate d = prev.atDay(1).with(TemporalAdjusters.firstInMonth(DayOfWeek.MONDAY));
        List<LocalDate> out = new ArrayList<>();
        while (YearMonth.from(d).equals(prev)) {
            out.add(d);
            d = d.plusWeeks(1);
        }
        return out;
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

//    public static void main(String[] args) {
//        int year = 2025;
//        int week = 12;
//
//        LocalDate start = weekStart(year, week);
//        LocalDate end = weekEnd(year, week);
//
//        System.out.printf("%d년 %d주차 → %s ~ %s%n", year, week, start, end);
//        2025년 12주차 → 2025-03-17 ~ 2025-03-23
//    }
}
