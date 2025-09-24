package com.ssafy.jeolyakmon.batch.scheduler;

import java.time.DayOfWeek;
import java.time.LocalDate;
import java.time.ZoneId;
import lombok.RequiredArgsConstructor;
import lombok.extern.slf4j.Slf4j;
import org.springframework.batch.core.Job;
import org.springframework.batch.core.JobExecution;
import org.springframework.batch.core.JobParametersBuilder;
import org.springframework.batch.core.launch.JobLauncher;
import org.springframework.scheduling.annotation.EnableScheduling;
import org.springframework.scheduling.annotation.Scheduled;
import org.springframework.stereotype.Component;

@Component
@EnableScheduling
@RequiredArgsConstructor
@Slf4j

public class ReportBatchSchedulers {

    private final JobLauncher launcher;
    private final Job dailyTipsJob;
    private final Job weeklyReportJob;
    private final Job monthlyClosedJob;
    private final Job dailyTransactionJob;

    private LocalDate todayKst() { return LocalDate.now(ZoneId.of("Asia/Seoul")); }

    @Scheduled(cron = "0 0 3 * * *", zone = "Asia/Seoul")
    public void runDaily() {


        var params = new JobParametersBuilder()
                .addString("targetDate", todayKst().toString())
                .addLong("ts", System.currentTimeMillis())
                .toJobParameters();
        log.info("[scheduler] dailyTipsJob START targetDate={}", params.getParameters().get("targetDate"));

        try {
            JobExecution tx = launcher.run(dailyTransactionJob, params);
            log.info("[scheduler] dailyTransactionJob END status={} exit={}", tx.getStatus(), tx.getExitStatus());
        } catch (Exception e) {
            log.error("[scheduler] dailyTransactionJob FAILED", e);
        }

        try {
            JobExecution ex = launcher.run(dailyTipsJob, params);
            log.info("[scheduler] dailyTipsJob END status={} exit={}", ex.getStatus(), ex.getExitStatus());
        } catch (Exception e) {
            log.error("[scheduler] dailyTipsJob FAILED", e);
        }
    }

    @Scheduled(cron = "0 30 3 * * MON", zone = "Asia/Seoul")
    public void runWeekly() {
        var params = new JobParametersBuilder()
                .addString("targetDate", todayKst().toString())
                .addLong("ts", System.currentTimeMillis())
                .toJobParameters();
        log.info("[scheduler] weeklyReportJob START targetDate={}", params.getParameters().get("targetDate"));
        try {
            JobExecution ex = launcher.run(weeklyReportJob, params);
            log.info("[scheduler] weeklyReportJob END status={} exit={}", ex.getStatus(), ex.getExitStatus());
        } catch (Exception e) {
            log.error("[scheduler] weeklyReportJob FAILED", e);
        }
    }

    @Scheduled(cron = "0 0 4 * * MON", zone = "Asia/Seoul")
    public void runMonthlyClosed() {
        LocalDate today = todayKst();
        boolean isFirstMon = today.getDayOfWeek() == DayOfWeek.MONDAY && today.getDayOfMonth() <= 7;
        if (!isFirstMon) {
            log.info("[scheduler] monthlyClosedJob SKIP (not first Monday) today={}", today);
            return;
        }
        var params = new JobParametersBuilder()
                .addString("targetDate", today.toString())
                .addLong("ts", System.currentTimeMillis())
                .toJobParameters();
        log.info("[scheduler] monthlyClosedJob START targetDate={}", params.getParameters().get("targetDate"));
        try {
            JobExecution ex = launcher.run(monthlyClosedJob, params);
            log.info("[scheduler] monthlyClosedJob END status={} exit={}", ex.getStatus(), ex.getExitStatus());
        } catch (Exception e) {
            log.error("[scheduler] monthlyClosedJob FAILED", e);
        }
    }
}