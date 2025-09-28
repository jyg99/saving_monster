package com.ssafy.jeolyakmon.card.service;

import com.fasterxml.jackson.core.JsonProcessingException;
import com.ssafy.jeolyakmon.card.dto.Request.TxClassifyRequest;
import com.ssafy.jeolyakmon.card.dto.Response.TxClassifyResponse;
import com.ssafy.jeolyakmon.card.repository.TransactionsRawRepository;
import com.ssafy.jeolyakmon.common.repository.UserRepository;
import com.ssafy.jeolyakmon.entity.TransactionsRaw;
import com.ssafy.jeolyakmon.entity.User;
import jakarta.persistence.EntityNotFoundException;
import lombok.RequiredArgsConstructor;
import lombok.extern.slf4j.Slf4j;
import org.springframework.http.MediaType;
import org.springframework.stereotype.Service;
import org.springframework.transaction.annotation.Transactional;
import org.springframework.web.reactive.function.client.WebClient;
import reactor.core.publisher.Mono;

import java.time.LocalDate;
import java.util.*;
import java.util.stream.Collectors;

@Service
@Slf4j
@RequiredArgsConstructor
public class TransactionServiceImpl implements TransactionService {

    private final TransactionsRawRepository transactionRepository;
    private final CardService cardService;
    private final WebClient aiWebClient;
    private final UserRepository userRepository;

    @Override
    @Transactional
    public List<TransactionsRaw> processAndSaveTransactions(String publicId, LocalDate startDate, LocalDate endDate) {

        // 0) 외부 API에서 당일(또는 기간) 거래 가져오기
        final List<TransactionsRaw> pulled;
        try {
            pulled = cardService.findByDay(publicId, startDate, endDate);
        } catch (JsonProcessingException e) {
            throw new RuntimeException("Failed to process transactions", e);
        }

        if (pulled.isEmpty()) return Collections.emptyList();

        // 1) 이미 저장된 transId 벌크 조회 (전역 유니크인 경우)
        final Set<String> ids = pulled.stream()
                .map(TransactionsRaw::getTransId)
                .collect(Collectors.toSet());

        User user = userRepository.findByPublicId(publicId)
                .orElseThrow(() -> new EntityNotFoundException("User not found: " + publicId));

        final Set<String> existing = transactionRepository.findExistingTransIdsByUser(user.getId() ,ids);

        // 2) 새 거래만 남김
        final List<TransactionsRaw> toInsert = pulled.stream()
                .filter(tx -> !existing.contains(tx.getTransId()))
                .toList();

        if (toInsert.isEmpty()) {
            log.info("[tx] 새 거래 없음. publicId={} window={}~{}", publicId, startDate, endDate);
            return Collections.emptyList();
        }

        // 3) 생활만 분류 요청
        final List<TransactionsRaw> householdTx = toInsert.stream()
                .filter(tx -> "생활".equals(tx.getCatType()))
                .toList();

        if (!householdTx.isEmpty()) {
            // 요청 DTO
            TxClassifyRequest req = new TxClassifyRequest(
                    householdTx.stream()
                            .map(tx -> new TxClassifyRequest.Item(tx.getTransId(), tx.getMerchantName()))
                            .toList()
            );

            // 외부 AI 분류 호출
            TxClassifyResponse res = aiWebClient.post()
                    .uri("/api/AI/classify/transactions")
                    .contentType(MediaType.APPLICATION_JSON)
                    .bodyValue(req)
                    .retrieve()
                    .bodyToMono(TxClassifyResponse.class)
                    .onErrorResume(ex -> {
                        log.error("AI 분류 서버 호출 실패", ex);
                        return Mono.just(new TxClassifyResponse(List.of())); // 빈 결과 반환
                    })
                    .block();

            // 4) 결과 매핑 (없으면 기본 '생활')
            Map<String, String> byTransId = (res == null ? List.<TxClassifyResponse.Result>of() : res.getResults())
                    .stream()
                    .collect(Collectors.toMap(TxClassifyResponse.Result::getTransId,
                            TxClassifyResponse.Result::getCatType,
                            (a, b) -> a));

            for (TransactionsRaw tx : householdTx) {
                String newCat = byTransId.getOrDefault(tx.getTransId(), "식비");
                tx.setCatType(newCat);
            }
        }

        // 5) 새 거래만 저장 (중복 방지)
        try {
            List<TransactionsRaw> saved = transactionRepository.saveAll(toInsert);

            log.info("[tx] saved {} new tx publicId={} window={}~{}", saved.size(), publicId, startDate, endDate);
            for (TransactionsRaw s : saved) {
                log.info("[tx.saved] transId={} merchant='{}' catType='{}' amount={} date={} {}",
                        s.getTransId(),
                        s.getMerchantName(),
                        s.getCatType(),
                        s.getAmount(),
                        s.getSpendDate(),
                        s.getSpendTime());
            }
            return saved;
        } catch (org.springframework.dao.DataIntegrityViolationException e) {
            log.warn("[tx] Unique 충돌로 일부 저장 제외 publicId={} msg={}", publicId, e.getMessage());
            return List.of(); // 충돌 시 빈 리스트 반환
        }


    }
}
