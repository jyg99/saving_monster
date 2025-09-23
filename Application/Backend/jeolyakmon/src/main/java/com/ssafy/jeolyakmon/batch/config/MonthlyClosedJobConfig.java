package com.ssafy.jeolyakmon.batch.config;

import com.ssafy.jeolyakmon.common.repository.UserRepository;
import com.ssafy.jeolyakmon.entity.User;
import com.ssafy.jeolyakmon.report.repository.WeeklySummaryRepository;
import com.ssafy.jeolyakmon.report.service.ReportService;
import lombok.RequiredArgsConstructor;
import lombok.extern.slf4j.Slf4j;
import org.springframework.batch.core.*;
import org.springframework.batch.core.configuration.annotation.EnableBatchProcessing;
import org.springframework.batch.core.configuration.annotation.StepScope;
import org.springframework.batch.core.job.builder.JobBuilder;
import org.springframework.batch.core.repository.JobRepository;
import org.springframework.batch.core.step.builder.StepBuilder;
import org.springframework.batch.item.*;
import org.springframework.batch.item.support.IteratorItemReader;
import org.springframework.beans.factory.annotation.Value;
import org.springframework.context.annotation.Bean;
import org.springframework.context.annotation.Configuration;
import org.springframework.transaction.PlatformTransactionManager;

import java.time.*;
import java.util.*;
import static java.time.DayOfWeek.MONDAY;
import static java.time.temporal.TemporalAdjusters.lastInMonth;

@Configuration
@RequiredArgsConstructor
@Slf4j
public class MonthlyClosedJobConfig {

    private final JobRepository jobRepository;
    private final PlatformTransactionManager tm;
    private final UserRepository userRepository;
    private final WeeklySummaryRepository weeklySummaryRepository;
    private final ReportService reportService;
    private final JobExecutionListener jobLogger;
    private final StepExecutionListener stepLogger;
    private final ChunkListener chunkLogger;
    private final SkipListener<Object,Object> skipLogger;

    @Bean
    public Job monthlyClosedJob() {
        return new JobBuilder("monthlyClosedJob", jobRepository)
                .listener(jobLogger)
                .start(monthlyClosedPartitionedStep())
                .build();
    }

    @Bean
    public Step monthlyClosedPartitionedStep() {
        return new StepBuilder("monthlyClosedPartitionedStep", jobRepository)
                .partitioner("monthlyClosedChunkStep", grid -> {
                    List<Long> ids = userRepository.findAllIds();
                    log.info("[partition] daily: totalUsers={}", ids.size());
                    Map<String, ExecutionContext> map = new HashMap<>();
                    int gridSize = 8, size = Math.max(1, ids.size()/gridSize + 1);
                    for (int i = 0, p = 0; i < ids.size(); i += size, p++) {
                        int to = Math.min(i + size, ids.size());
                        var slice = new java.util.ArrayList<>(ids.subList(i, to)); // Serializable

                        ExecutionContext ec = new ExecutionContext();
                        ec.put("userIds", slice);
                        map.put("part-" + p, ec);
                    }
                    return map;
                })
                .step(monthlyClosedChunkStep())
                .listener(stepLogger)
                .build();
    }

    @Bean
    public Step monthlyClosedChunkStep() {
        return new StepBuilder("monthlyClosedChunkStep", jobRepository)
                .<Long, Long>chunk(50, tm)
                .reader(monthlyClosedUserReader(null))
                .processor(monthlyClosedProcessor(null))
                .writer(items -> {}) // 서비스 내부에서 저장
                .faultTolerant().retryLimit(2).retry(Exception.class).skipLimit(50).skip(Exception.class)
                .listener(stepLogger)
                .listener(chunkLogger)
                .listener(skipLogger)
                .build();
    }

    @Bean @StepScope
    public ItemReader<Long> monthlyClosedUserReader(
            @Value("#{stepExecutionContext['userIds']}") List<Long> ids) {
        return new IteratorItemReader<>(ids == null ? List.of() : ids);
    }

    @Bean @StepScope
    public ItemProcessor<Long, Long> monthlyClosedProcessor(
            @Value("#{jobParameters['targetDate']}") String targetDate // 보통 '오늘'(스케줄 시점)
    ) {
        final LocalDate base = (targetDate == null || targetDate.isBlank())
                ? LocalDate.now(ZoneId.of("Asia/Seoul"))
                : LocalDate.parse(targetDate);


        final LocalDate prevMonthStart = base.minusMonths(1).withDayOfMonth(1);
        final LocalDate lastMondayPrevMonth = prevMonthStart.with(lastInMonth(MONDAY));

        return userId -> {
            var user = userRepository.findById(userId).orElse(null);
            if (user == null) return null;

            // 주간이 아직 안 생겼으면 스킵 (다음 스케줄에 재시도)
            boolean ready = weeklySummaryRepository
                    .findByUser_IdAndWeekStart(userId, lastMondayPrevMonth)
                    .isPresent();
            if (!ready) {
                log.warn("MonthlyClosed skip: last weekly not ready userId={}, weekStart={}",
                        userId, lastMondayPrevMonth);
                return null;
            }

            try {
                // 서비스는 anyDate 기준 '지난달' 결산을 생성
                reportService.generateMonthlyReport(user.getPublicId(), base);
                return userId;
            } catch (Exception e) {
                log.error("MonthlyClosed failed for userId={}, base={}", userId, base, e);
                return null;
            }
        };
    }
}
