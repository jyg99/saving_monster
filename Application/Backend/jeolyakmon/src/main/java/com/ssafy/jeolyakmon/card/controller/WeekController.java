package com.ssafy.jeolyakmon.card.controller;

import com.ssafy.jeolyakmon.card.dto.Response.ResponseMonthReport;
import com.ssafy.jeolyakmon.card.dto.Response.ResponseWeekReport;
import com.ssafy.jeolyakmon.card.service.MonthReportService;
import com.ssafy.jeolyakmon.card.service.TransactionService;
import com.ssafy.jeolyakmon.card.service.WeekReportService;
import java.time.LocalDate;
import lombok.RequiredArgsConstructor;
import org.springframework.data.jpa.convert.threeten.Jsr310JpaConverters.LocalDateConverter;
import org.springframework.http.ResponseEntity;
import org.springframework.stereotype.Controller;
import org.springframework.web.bind.annotation.*;

@RestController
@RequiredArgsConstructor
@RequestMapping("/api/week")
public class WeekController {

    private final WeekReportService weekReportService;
    private final MonthReportService monthReportService;
    private final TransactionService transactionService;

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

//    @GetMapping("/test/save")
//    public ResponseEntity<String> test(){
//        transactionService.processAndSaveTransactions(
//                "10",
//                LocalDate.of(2025, 9, 23),
//                LocalDate.of(2025, 9, 23)
//        );
//
//        return ResponseEntity.ok("test");
//    }

}
