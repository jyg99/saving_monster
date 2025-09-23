package com.ssafy.jeolyakmon.batch.config;

import com.ssafy.jeolyakmon.common.repository.UserRepository;
import com.ssafy.jeolyakmon.entity.User;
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

import java.time.LocalDate;
import java.time.ZoneId;
import java.util.*;

@Configuration
@RequiredArgsConstructor
@Slf4j
public class WeeklyReportJobConfig {

    private final JobRepository jobRepository;
    private final PlatformTransactionManager tm;
    private final UserRepository userRepository;
    private final ReportService reportService;
    private final JobExecutionListener jobLogger;
    private final StepExecutionListener stepLogger;
    private final ChunkListener chunkLogger;
    private final SkipListener<Object,Object> skipLogger;

    @Bean
    public Job weeklyReportJob() {
        return new JobBuilder("weeklyReportJob", jobRepository)
                .listener(jobLogger)
                .start(weeklyPartitionedStep())
                .build();
    }

    @Bean
    public Step weeklyPartitionedStep() {
        return new StepBuilder("weeklyPartitionedStep", jobRepository)
                .partitioner("weeklyChunkStep", grid -> {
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
                .step(weeklyChunkStep())
                .listener(stepLogger)
                .build();
    }

    @Bean
    public Step weeklyChunkStep() {
        return new StepBuilder("weeklyChunkStep", jobRepository)
                .<Long, Long>chunk(50, tm)
                .reader(weeklyUserReader(null))
                .processor(weeklyProcessor(null))
                .writer(items -> {}) // 서비스 내부에서 저장하므로 Writer는 no-op
                .faultTolerant().retryLimit(2).retry(Exception.class).skipLimit(50).skip(Exception.class)
                .listener(stepLogger)
                .listener(chunkLogger)
                .listener(skipLogger)
                .build();
    }

    @Bean @StepScope
    public ItemReader<Long> weeklyUserReader(@Value("#{stepExecutionContext['userIds']}") List<Long> ids) {
        return new IteratorItemReader<>(ids == null ? List.of() : ids);
    }

    @Bean @StepScope
    public ItemProcessor<Long, Long> weeklyProcessor(
            @Value("#{jobParameters['targetDate']}") String targetDate
    ) {
        LocalDate base = (targetDate == null || targetDate.isBlank())
                ? LocalDate.now(ZoneId.of("Asia/Seoul"))
                : LocalDate.parse(targetDate);

        return userId -> {
            var user = userRepository.findById(userId).orElse(null);
            if (user == null) return null;
            try {
                reportService.generateWeeklyReport(user.getPublicId(), base);
                return userId;
            } catch (Exception e) {
                log.error("Weekly failed for userId={}, base={}", userId, base, e);
                // 실패는 스킵 정책으로 넘김
                return null;
            }
        };
    }
}
