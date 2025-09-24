package com.ssafy.jeolyakmon.report.service;

import com.ssafy.jeolyakmon.budget.dto.response.BudgetResponse;
import com.ssafy.jeolyakmon.card.service.CardService;
import com.ssafy.jeolyakmon.report.dto.DailyInsightResponse;
import com.ssafy.jeolyakmon.report.dto.MonthlyReportDto;
import com.ssafy.jeolyakmon.report.dto.TotalSavingResponse;
import com.ssafy.jeolyakmon.report.dto.WeeklyReportDto;
import java.time.LocalDate;
import java.util.List;


public interface ReportService {
    BudgetResponse generateDailyReports(String publicId);

    void generateWeeklyReport(String publicId, LocalDate weekStartMonday);

    void generateMonthlyReport(String publicId, LocalDate Month);

    DailyInsightResponse getDailyTips(String publicId, LocalDate date);

    WeeklyReportDto getWeeklyReport(String publicId, LocalDate weekStartMonday);

    public MonthlyReportDto getMonthlyReport(String publicId, LocalDate anyDateInMonth);

    public List<MonthlyReportDto> getMonthlyReportsByYear(String publicId, int year);

    List<WeeklyReportDto> getWeeklyReportsOfMonth(String publicId, LocalDate month);

    TotalSavingResponse getTotalSaving(String publicId);


}
