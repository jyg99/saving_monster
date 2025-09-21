package com.ssafy.jeolyakmon.card.service;

import com.ssafy.jeolyakmon.card.dto.Response.ResponseMonthReport;

public interface MonthReportService {

    ResponseMonthReport bringMonthReport(String publicId);

}
