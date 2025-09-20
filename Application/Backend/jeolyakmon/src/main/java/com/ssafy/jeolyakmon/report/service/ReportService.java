package com.ssafy.jeolyakmon.report.service;

import com.ssafy.jeolyakmon.budget.dto.response.BudgetResponse;
import com.ssafy.jeolyakmon.card.service.CardService;
import com.ssafy.jeolyakmon.report.dto.WeeklyReportDto;
import java.time.LocalDate;
import java.util.List;


public interface ReportService {
    BudgetResponse generateDailyReports(String publicId);
    void generateWeeklyReport(String publicId, LocalDate weekStartMonday);

    WeeklyReportDto getWeeklyReport(String publicId, LocalDate weekStartMonday);

    List<WeeklyReportDto> getWeeklyReportsOfMonth(String publicId, LocalDate month);
}
