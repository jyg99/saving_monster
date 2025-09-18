package com.ssafy.jeolyakmon.card.service;

import com.ssafy.jeolyakmon.card.dto.Response.ResponseWeekReport;

public interface WeekReportService {
    ResponseWeekReport bringWeekReport(String publicId);
}
