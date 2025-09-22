package com.ssafy.jeolyakmon.batch.config;

import com.ssafy.jeolyakmon.common.repository.UserRepository;
import com.ssafy.jeolyakmon.entity.User;
import com.ssafy.jeolyakmon.report.service.ReportService;
import java.util.HashMap;
import java.util.List;
import java.util.Map;
import lombok.RequiredArgsConstructor;
import org.springframework.batch.core.ChunkListener;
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

@Configuration
@RequiredArgsConstructor
public class DailyTipsJobConfig {

    private final JobRepository jobRepository;
    private final PlatformTransactionManager tm;
    private final UserRepository userRepository;
    private final ReportService reportService;          // ⬅️ 서비스 재사용
    private final JobExecutionListener jobLogger;
    private final StepExecutionListener stepLogger;
    private final ChunkListener chunkLogger;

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
                    var ids = userRepository.findAll().stream().map(User::getId).toList();
                    Map<String, ExecutionContext> map = new HashMap<>();
                    int gridSize = 8, size = Math.max(1, ids.size() / gridSize + 1);
                    for (int i = 0, p = 0; i < ids.size(); i += size, p++) {
                        ExecutionContext ec = new ExecutionContext();
                        ec.put("userIds", ids.subList(i, Math.min(i + size, ids.size())));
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
                .<Long, Long>chunk(50, tm)                    // ⬅️ 결과타입 Long(Long)
                .reader(dailyUserReader(null))
                .processor(dailyProcessor(null))
                .writer(items -> { /* no-op: 저장은 서비스 내부에서 */ }) // ⬅️ no-op writer
                .faultTolerant().retryLimit(2).retry(Exception.class).skipLimit(50).skip(Exception.class)
                .listener(stepLogger)
                .listener(chunkLogger)
                .build();
    }

    @Bean
    @StepScope
    public ItemReader<Long> dailyUserReader(
            @Value("#{stepExecutionContext['userIds']}") List<Long> ids
    ) {
        return new IteratorItemReader<>(ids == null ? List.of() : ids);
    }

    @Bean
    @StepScope
    public ItemProcessor<Long, Long> dailyProcessor(
            @Value("#{jobParameters['targetDate']}") String targetDate
    ) {
        return userId -> {
            var user = userRepository.findById(userId).orElse(null);
            if (user == null) return null;

            try {
                // ⬇️ 서비스가 AI 호출/해시 중복체크/최대 5개 저장까지 처리
                reportService.generateDailyReports(user.getPublicId());
                return userId; // 성공 사용자 id
            } catch (Exception e) {
                // DuplicateDailyAdviceException 등은 skip 처리
                // (로깅은 전역 step/chunk 로거로도 충분)
                return null;
            }
        };
    }
}
