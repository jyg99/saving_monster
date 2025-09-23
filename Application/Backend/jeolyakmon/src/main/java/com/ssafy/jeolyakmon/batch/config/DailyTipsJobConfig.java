package com.ssafy.jeolyakmon.batch.config;

import com.ssafy.jeolyakmon.common.repository.UserRepository;
import com.ssafy.jeolyakmon.entity.User;
import com.ssafy.jeolyakmon.report.exception.DuplicateDailyAdviceException;
import com.ssafy.jeolyakmon.report.service.ReportService;
import java.util.HashMap;
import java.util.List;
import java.util.Map;
import lombok.RequiredArgsConstructor;
import lombok.extern.slf4j.Slf4j;
import org.springframework.batch.core.ChunkListener;
import org.springframework.batch.core.SkipListener;
import org.springframework.batch.item.ExecutionContext;
import org.springframework.batch.item.ItemProcessor;
import org.springframework.batch.item.ItemReader;
import org.springframework.batch.item.support.IteratorItemReader;
import org.springframework.batch.core.Job;
import org.springframework.batch.core.JobExecutionListener;
import org.springframework.batch.core.StepExecutionListener;
import org.springframework.batch.core.configuration.annotation.StepScope;
import org.springframework.batch.core.job.builder.JobBuilder;
import org.springframework.batch.core.repository.JobRepository;
import org.springframework.batch.core.step.builder.StepBuilder;
import org.springframework.beans.factory.annotation.Value;
import org.springframework.context.annotation.Bean;
import org.springframework.context.annotation.Configuration;
import org.springframework.transaction.PlatformTransactionManager;
import org.springframework.batch.core.Step;
import java.util.stream.Collectors;

@Configuration
@RequiredArgsConstructor
@Slf4j
public class DailyTipsJobConfig {

    private final JobRepository jobRepository;
    private final PlatformTransactionManager tm;
    private final UserRepository userRepository;
    private final ReportService reportService;
    private final JobExecutionListener jobLogger;
    private final StepExecutionListener stepLogger;
    private final ChunkListener chunkLogger;
    private final SkipListener<Object,Object> skipLogger;

    @Value("${batch.daily.grid-size:8}")
    private int gridSize;

    @Value("${batch.daily.chunk-size:50}")
    private int chunkSize;

    @Bean
    public Job dailyTipsJob() {
        return new JobBuilder("dailyTipsJob", jobRepository)
                .start(dailyPartitionedStep())
                .listener(jobLogger)
                .build();
    }

    @Bean
    public Step dailyPartitionedStep() {
        return new StepBuilder("dailyPartitionedStep", jobRepository)
                .partitioner("dailyChunkStep", grid -> {
                    // ID만 조회 권장 (findAllIds()로 교체)
                    List<Long> ids = userRepository.findAllIds();
                    log.info("[partition] daily: totalUsers={}", ids.size());

                    Map<String, ExecutionContext> map = new HashMap<>();
                    if (ids.isEmpty()) return map;

                    int size = (ids.size() + gridSize - 1) / gridSize; // ceil
                    for (int i = 0, p = 0; i < ids.size(); i += size, p++) {
                        int to = Math.min(i + size, ids.size());
                        var slice = new java.util.ArrayList<>(ids.subList(i, to)); // Serializable

                        ExecutionContext ec = new ExecutionContext();
                        ec.put("userIds", slice);
                        map.put("part-" + p, ec);
                    }
                    return map;
                })
                .step(dailyChunkStep())
                .listener(stepLogger)
                .build();
    }

    @Bean
    public Step dailyChunkStep() {
        return new StepBuilder("dailyChunkStep", jobRepository)
                .<Long, Long>chunk(chunkSize, tm)
                .reader(dailyUserReader(null))
                .processor(dailyProcessor(null))
                .writer(items -> { /* no-op: 서비스 내부 저장 */ })
                .faultTolerant()
                .retryLimit(2).retry(Exception.class)
                .skipLimit(50).skip(Exception.class)
                .listener(stepLogger)
                .listener(chunkLogger)
                .listener(skipLogger)
                .build();
    }

    @Bean
    @StepScope
    public ItemReader<Long> dailyUserReader(@Value("#{stepExecutionContext['userIds']}") List<Long> ids) {
        return new IteratorItemReader<>(ids == null ? List.of() : ids);
    }

    @Bean
    @StepScope
    public ItemProcessor<Long, Long> dailyProcessor(
            @Value("#{jobParameters['targetDate']}") String targetDate
    ) {
        return userId -> {
            User user = userRepository.findById(userId).orElse(null);
            if (user == null) return null;
            try {
                reportService.generateDailyReports(user.getPublicId());
                return userId;
            } catch (DuplicateDailyAdviceException e) {
                return null;
            } catch (Exception e) {
                throw e;     // 재시도/스킵 정책 적용
            }
        };
    }
}

