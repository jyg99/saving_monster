package com.ssafy.jeolyakmon.report.service;

import com.ssafy.jeolyakmon.budget.dto.response.BudgetResponse;
import com.ssafy.jeolyakmon.card.service.CardService;


public interface ReportService {
    BudgetResponse generateDailyReports(String publicId);
}
