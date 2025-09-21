package com.ssafy.jeolyakmon.card.controller;

import com.ssafy.jeolyakmon.card.dto.Response.ResponseMonthReport;
import com.ssafy.jeolyakmon.card.dto.Response.ResponseWeekReport;
import com.ssafy.jeolyakmon.card.service.MonthReportService;
import com.ssafy.jeolyakmon.card.service.WeekReportService;
import lombok.RequiredArgsConstructor;
import org.springframework.http.ResponseEntity;
import org.springframework.stereotype.Controller;
import org.springframework.web.bind.annotation.GetMapping;
import org.springframework.web.bind.annotation.PathVariable;
import org.springframework.web.bind.annotation.PostMapping;
import org.springframework.web.bind.annotation.RequestMapping;

@Controller
@RequiredArgsConstructor
@RequestMapping("/api/week")
public class WeekController {

    private final WeekReportService weekReportService;
    private final MonthReportService monthReportService;

    @GetMapping("/report/{publicId}")
    public ResponseEntity<ResponseWeekReport> getReport(@PathVariable String publicId){

        ResponseWeekReport report = weekReportService.bringWeekReport(publicId);


        return ResponseEntity.ok(report);
    }


    @GetMapping("/reportMonth/{publicId}")
    public ResponseEntity<ResponseMonthReport> getMonthReport(@PathVariable String publicId){

        ResponseMonthReport report = monthReportService.bringMonthReport(publicId);

        return ResponseEntity.ok(report);
    }

}
