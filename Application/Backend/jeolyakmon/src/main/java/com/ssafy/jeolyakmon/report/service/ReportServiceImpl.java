package com.ssafy.jeolyakmon.report.service;

import com.ssafy.jeolyakmon.budget.dto.response.BudgetResponse;
import com.ssafy.jeolyakmon.budget.service.BudgetService;
import com.ssafy.jeolyakmon.common.repository.UserRepository;
import com.ssafy.jeolyakmon.entity.DailyAdvice;
import com.ssafy.jeolyakmon.entity.User;
import com.ssafy.jeolyakmon.report.dto.DailyInsightResponse;
import com.ssafy.jeolyakmon.report.dto.WeeklyReportDto;
import com.ssafy.jeolyakmon.report.exception.DuplicateDailyAdviceException;
import com.ssafy.jeolyakmon.report.repository.DailyAdviceRepository;
import java.time.LocalDate;
import java.util.List;
import java.util.Set;
import lombok.RequiredArgsConstructor;
import lombok.extern.slf4j.Slf4j;
import org.apache.commons.codec.digest.DigestUtils;
import org.springframework.http.MediaType;
import org.springframework.security.core.userdetails.UsernameNotFoundException;
import org.springframework.stereotype.Service;
import org.springframework.web.reactive.function.client.WebClient;
import reactor.core.publisher.Mono;

@Service
@RequiredArgsConstructor
@Slf4j
public class ReportServiceImpl implements ReportService {

    private final BudgetService budgetService;
    private final WebClient aiWebClient;
    private final DailyAdviceRepository dailyAdviceRepository;
    private final UserRepository userRepository;

    private String calculateHash(BudgetResponse req, String publicId) {
        String raw = publicId + "_" + req.getMeta().getDate();
        return DigestUtils.sha256Hex(raw); // Apache Commons Codec
    }

    @Override
    public BudgetResponse generateDailyReports(String publicId) {

        BudgetResponse req = budgetService.getDailyReport(publicId);
        // 4) AI 호출
        DailyInsightResponse res = aiWebClient.post()
                .uri("/api/AI/insights/daily-tips")
                .contentType(MediaType.APPLICATION_JSON)
                .bodyValue(req)
                .retrieve()
                .bodyToMono(DailyInsightResponse.class)
                .onErrorResume(ex -> {
                    // 실패 시 기본 메시지 반환
                    DailyInsightResponse fallback = DailyInsightResponse.builder()
                            .tips(List.of(
                                    "오늘은 지출 데이터가 적거나 분석 서버와 통신에 문제가 있었습니다.",
                                    "상위 지출 카테고리를 우선 점검하고 소액 결제를 줄여 보세요."
                            ))
                            .build();
                    return Mono.just(fallback);
                })
                .block();

        // 6) TODO: 결과 저장/전송/로그
        log.info("[AI] Daily insight = {}", String.join(" / ", res.getTips()));

        String hash = calculateHash(req, publicId);

        boolean exists = dailyAdviceRepository.existsByInputsHash(hash);
        if (exists) {
            String msg = "DailyAdvice already exists for user=" + publicId + ", date=" + req.getMeta().getDate();
            log.warn(msg);
            throw new DuplicateDailyAdviceException(msg);
        }

        User user = userRepository.findByPublicId(publicId)
                .orElseThrow(() -> new UsernameNotFoundException(publicId));
        for (String tip : res.getTips()) {
            DailyAdvice advice = DailyAdvice.builder()
                    .reportDate(req.getMeta().getDate())
                    .inputsHash(hash)
                    .text(tip)
                    .user(user)
                    .build();
            dailyAdviceRepository.save(advice);
        }

        return req;
    }

    @Override
    public void generateWeeklyReport(String publicId, LocalDate weekStartMonday) {

    }

    @Override
    public WeeklyReportDto getWeeklyReport(String publicId, LocalDate weekStartMonday) {
        return null;
    }
}
