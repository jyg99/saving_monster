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
import org.springframework.batch.core.SkipListener;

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
                log.info("[step] {} END read={} write={} commit={} skip={} (readSkip={} processSkip={} writeSkip={}) status={}",
                        se.getStepName(),
                        se.getReadCount(), se.getWriteCount(), se.getCommitCount(), se.getSkipCount(),
                        se.getReadSkipCount(), se.getProcessSkipCount(), se.getWriteSkipCount(),
                        se.getStatus());

                if (!se.getFailureExceptions().isEmpty()) {
                    se.getFailureExceptions().forEach(ex ->
                            log.error("[step] {} FAILURE: {}", se.getStepName(), ex.toString(), ex)
                    );
                }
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
                var se = context.getStepContext().getStepExecution();
                Throwable t = (Throwable) context.getAttribute(ChunkListener.ROLLBACK_EXCEPTION_KEY); // "sb_rollback_exception"
                if (t != null) {
                    log.error("[chunk] {} ERROR read={} write={} filter={} : {}",
                            se.getStepName(), se.getReadCount(), se.getWriteCount(), se.getFilterCount(),
                            t.toString(), t);
                } else {
                    log.error("[chunk] {} ERROR (no exception on context)", se.getStepName());
                }
            }
        };
    }
    @Bean
    public SkipListener<Object, Object> skipLogger() {
        return new SkipListener<>() {
            @Override
            public void onSkipInRead(Throwable t) {
                log.error("[skip][read] {}", t.toString(), t);
            }
            @Override
            public void onSkipInProcess(Object item, Throwable t) {
                log.error("[skip][process] item={} error={}", item, t.toString(), t);
            }
            @Override
            public void onSkipInWrite(Object item, Throwable t) {
                log.error("[skip][write] item={} error={}", item, t.toString(), t);
            }
        };
    }
}
