package com.ssafy.jeolyakmon.batch.config;

import lombok.extern.slf4j.Slf4j;
import org.springframework.batch.core.JobExecution;
import org.springframework.batch.core.JobExecutionListener;
import org.springframework.context.annotation.Bean;
import org.springframework.context.annotation.Configuration;
import org.springframework.batch.core.StepExecution;
import org.springframework.batch.core.StepExecutionListener;
import org.springframework.batch.core.ChunkListener;
import org.springframework.batch.core.scope.context.ChunkContext;
import org.springframework.batch.core.ExitStatus;


@Configuration
@Slf4j
public class BatchLoggingConfig {

    @Bean
    public JobExecutionListener jobLogger() {
        return new JobExecutionListener() {
            @Override
            public void beforeJob(JobExecution jobExecution) {
                log.info("[job] {} START params={}", jobExecution.getJobInstance().getJobName(), jobExecution.getJobParameters());
            }
            @Override
            public void afterJob(JobExecution je) {
                log.info("[job] {} END status={} exit={} read={} write={} filter={} skip={}",
                        je.getJobInstance().getJobName(), je.getStatus(), je.getExitStatus(),
                        je.getStepExecutions().stream().mapToLong(StepExecution::getReadCount).sum(),
                        je.getStepExecutions().stream().mapToLong(StepExecution::getWriteCount).sum(),
                        je.getStepExecutions().stream().mapToLong(StepExecution::getFilterCount).sum(),
                        je.getStepExecutions().stream().mapToLong(se -> se.getSkipCount()+se.getReadSkipCount()+se.getProcessSkipCount()+se.getWriteSkipCount()).sum()
                );
            }
        };
    }

    @Bean
    public StepExecutionListener stepLogger() {
        return new StepExecutionListener() {
            @Override public void beforeStep(StepExecution se) {
                log.info("[step] {} START", se.getStepName());
            }
            @Override public ExitStatus afterStep(StepExecution se) {
                log.info("[step] {} END read={} write={} commit={} skip={} status={}",
                        se.getStepName(), se.getReadCount(), se.getWriteCount(),
                        se.getCommitCount(), se.getSkipCount(), se.getStatus());
                return se.getExitStatus();
            }
        };
    }

    @Bean
    public ChunkListener chunkLogger() {
        return new ChunkListener() {
            @Override public void beforeChunk(ChunkContext context) { }
            @Override public void afterChunk(ChunkContext context) {
                var se = context.getStepContext().getStepExecution();
                log.debug("[chunk] {} read={} write={} filter={}",
                        se.getStepName(), se.getReadCount(), se.getWriteCount(), se.getFilterCount());
            }
            @Override public void afterChunkError(ChunkContext context) {
                log.error("[chunk] {} ERROR", context.getStepContext().getStepName());
            }
        };
    }
}
