// src/main/java/com/ssafy/jeolyakmon/batch/config/DailyTransactionJobConfig.java
package com.ssafy.jeolyakmon.batch.config;

import com.ssafy.jeolyakmon.card.service.TransactionService;
import com.ssafy.jeolyakmon.common.repository.UserRepository;
import lombok.RequiredArgsConstructor;
import lombok.extern.slf4j.Slf4j;
import org.springframework.batch.core.*;
import org.springframework.batch.core.ChunkListener;
import org.springframework.batch.core.SkipListener;
import org.springframework.batch.core.configuration.annotation.StepScope;
import org.springframework.batch.core.job.builder.JobBuilder;
import org.springframework.batch.core.repository.JobRepository;
import org.springframework.batch.core.step.builder.StepBuilder;
import org.springframework.batch.item.ExecutionContext;
import org.springframework.batch.item.ItemProcessor;
import org.springframework.batch.item.ItemReader;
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
public class DailyTransactionConfig {

    private final JobRepository jobRepository;
    private final PlatformTransactionManager tm;
    private final UserRepository userRepository;
    private final TransactionService transactionService;

    private final JobExecutionListener jobLogger;
    private final StepExecutionListener stepLogger;
    private final ChunkListener chunkLogger;
    private final SkipListener<Object, Object> skipLogger;

    @Value("${batch.tx.grid-size:8}")
    private int gridSize;

    @Value("${batch.tx.chunk-size:50}")
    private int chunkSize;

    @Bean
    public Job dailyTransactionJob() {
        return new JobBuilder("dailyTransactionJob", jobRepository)
                .listener(jobLogger)
                .start(txPartitionedStep())
                .build();
    }

    @Bean
    public Step txPartitionedStep() {
        return new StepBuilder("txPartitionedStep", jobRepository)
                .partitioner("txChunkStep", grid -> {
                    List<Long> ids = userRepository.findAllIds();
                    log.info("[partition] tx: totalUsers={}", ids.size());

                    Map<String, ExecutionContext> map = new HashMap<>();
                    if (ids.isEmpty()) return map;

                    int size = (ids.size() + gridSize - 1) / gridSize; // ceil
                    for (int i = 0, p = 0; i < ids.size(); i += size, p++) {
                        int to = Math.min(i + size, ids.size());
                        var slice = new ArrayList<>(ids.subList(i, to)); // Serializable

                        ExecutionContext ec = new ExecutionContext();
                        ec.put("userIds", slice);
                        map.put("part-" + p, ec);
                    }
                    return map;
                })
                .step(txChunkStep())
                .listener(stepLogger)
                .build();
    }

    @Bean
    public Step txChunkStep() {
        return new StepBuilder("txChunkStep", jobRepository)
                .<Long, Long>chunk(chunkSize, tm)
                .reader(txUserReader(null))
                .processor(txProcessor(null))
                .writer(items -> {
                    // no-op: 저장/로그는 TransactionService가 처리
                })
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
    public ItemReader<Long> txUserReader(@Value("#{stepExecutionContext['userIds']}") List<Long> ids) {
        return new IteratorItemReader<>(ids == null ? List.of() : ids);
    }

    @Bean
    @StepScope
    public ItemProcessor<Long, Long> txProcessor(
            @Value("#{jobParameters['targetDate']}") String targetDate
    ) {
        LocalDate base = (targetDate == null || targetDate.isBlank())
                ? LocalDate.now(ZoneId.of("Asia/Seoul"))
                : LocalDate.parse(targetDate);

        LocalDate yday = base.minusDays(1);

        return userId -> {
            var userOpt = userRepository.findById(userId);
            if (userOpt.isEmpty()) return null;

            String publicId = userOpt.get().getPublicId();
            try {
                var saved = transactionService.processAndSaveTransactions(publicId, yday, yday);
                int n = (saved == null) ? 0 : saved.size();
                log.info("[tx-batch] userId={} publicId={} date={} savedCnt={}", userId, publicId, yday, n);
                return (n > 0) ? userId : null; // 저장 없으면 writer로 넘기지 않음
            } catch (Exception e) {
                log.error("[tx-batch] FAILED userId={} publicId={} date={}", userId, publicId, yday, e);
                throw e; // 재시도/스킵 정책 적용
            }
        };
    }
}
