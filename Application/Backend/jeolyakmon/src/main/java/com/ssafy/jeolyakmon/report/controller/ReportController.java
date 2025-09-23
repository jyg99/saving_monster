package com.ssafy.jeolyakmon.report.controller;

import com.ssafy.jeolyakmon.config.WeekOfYearUtils;
import com.ssafy.jeolyakmon.report.dto.DailyInsightResponse;
import com.ssafy.jeolyakmon.report.dto.MonthlyReportDto;
import com.ssafy.jeolyakmon.report.dto.WeeklyReportDto;
import com.ssafy.jeolyakmon.report.service.ReportService;
import java.time.LocalDate;
import java.util.List;
import lombok.RequiredArgsConstructor;
import org.springframework.format.annotation.DateTimeFormat;
import org.springframework.http.ResponseEntity;
import org.springframework.web.bind.annotation.*;

@RestController
@RequestMapping("/api/reports")
@RequiredArgsConstructor
public class ReportController {

    private final ReportService reportService;


    @GetMapping("{publicId}/weekly/current")
    public ResponseEntity<WeeklyReportDto> getWeeklyReportCurrent(@PathVariable String publicId) {
        LocalDate anyDate = LocalDate.now();

        int year = WeekOfYearUtils.weekBasedYear(anyDate);
        int week = WeekOfYearUtils.weekOfYear(anyDate);
        LocalDate weekStart = WeekOfYearUtils.weekStart(year, week);

        // 🔹 이번주 → 저번주로 변경
        LocalDate prevWeekStart = weekStart.minusWeeks(1);

        return ResponseEntity.ok(reportService.getWeeklyReport(publicId, prevWeekStart));

    }

    @GetMapping("{publicId}/weekly/{month}")
    public ResponseEntity<List<WeeklyReportDto>> getWeeklyReportsOfMonthByNumber(@PathVariable String publicId, @PathVariable int month, @RequestParam(required = false) Integer year) {
        if (month < 1 || month > 12) {
            throw new IllegalArgumentException("month must be 1..12");
        }
        // 오늘의 연도(서버/비즈니스 타임존 고정 권장)
        int resolvedYear = (year != null) ? year : java.time.LocalDate.now(java.time.ZoneId.of("Asia/Seoul")).getYear();
        java.time.LocalDate monthAnchor = java.time.LocalDate.of(resolvedYear, month, 1);


        List<WeeklyReportDto> reports = reportService.getWeeklyReportsOfMonth(publicId, monthAnchor);
        return ResponseEntity.ok(reports);
    }

    @GetMapping("{publicId}/monthly/current")
    public ResponseEntity<MonthlyReportDto> getMonthlyReportCurrent(@PathVariable String publicId) {
        LocalDate today = LocalDate.now();
        LocalDate prevMonthStart = today.minusMonths(1).withDayOfMonth(1);  // 지난달 1일
        return ResponseEntity.ok(reportService.getMonthlyReport(publicId, prevMonthStart));
    }

    @GetMapping("{publicId}/monthly/{year}")
    public ResponseEntity<List<MonthlyReportDto>> getMonthlyReportByYm(@PathVariable String publicId, @PathVariable int year) {
        return ResponseEntity.ok(reportService.getMonthlyReportsByYear(publicId, year));
    }

    @GetMapping("{publicId}/daily/{date}/tips")
    public ResponseEntity<DailyInsightResponse> getDailyTips(@PathVariable String publicId, @PathVariable @DateTimeFormat(iso = DateTimeFormat.ISO.DATE) LocalDate date) {
        DailyInsightResponse tips = reportService.getDailyTips(publicId, date);
        return ResponseEntity.ok(tips);
    }

//    @GetMapping("test")
//    public ResponseEntity<String> test() {
//        reportService.generateWeeklyReport("10", LocalDate.of(2025,9,19));
//        return ResponseEntity.ok("test");
//    }
//    @GetMapping("monthTest")
//    public ResponseEntity<String> monthTest() {
//        reportService.generateMonthlyReport("10", LocalDate.of(2025, 9, 19));
//        return ResponseEntity.ok("monthTest");
//    }
}
