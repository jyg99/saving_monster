package com.ssafy.jeolyakmon.batch.controller;

import com.ssafy.jeolyakmon.batch.scheduler.ReportBatchSchedulers;
import lombok.RequiredArgsConstructor;
import org.springframework.http.ResponseEntity;
import org.springframework.web.bind.annotation.GetMapping;
import org.springframework.web.bind.annotation.PostMapping;
import org.springframework.web.bind.annotation.RequestMapping;
import org.springframework.web.bind.annotation.RestController;

@RestController
@RequestMapping("/api/batch")
@RequiredArgsConstructor
public class BatchController {

    private final ReportBatchSchedulers schedulers;

    @GetMapping("/daily")
    public ResponseEntity<String> runDailyNow() {
        schedulers.runDaily();
        return ResponseEntity.ok("Daily batch triggered manually.");
    }

    @GetMapping("/weekly")
    public ResponseEntity<String> runWeeklyNow() {
        schedulers.runWeekly();
        return ResponseEntity.ok("Weekly batch triggered manually.");
    }

    @GetMapping("/monthly")
    public ResponseEntity<String> runMonthlyNow() {
        schedulers.runMonthlyClosed();
        return ResponseEntity.ok("Monthly batch triggered manually.");
    }
}