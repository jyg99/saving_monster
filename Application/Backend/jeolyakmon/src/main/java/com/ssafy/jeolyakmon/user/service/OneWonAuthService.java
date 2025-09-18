package com.ssafy.jeolyakmon.user.service;


import com.fasterxml.jackson.databind.JsonNode;
import com.fasterxml.jackson.databind.ObjectMapper;
import com.ssafy.jeolyakmon.common.repository.UserRepository;
import com.ssafy.jeolyakmon.entity.User;
import java.text.SimpleDateFormat;
import java.time.ZoneId;
import java.time.ZonedDateTime;
import java.time.format.DateTimeFormatter;
import java.util.*;
import java.util.concurrent.ThreadLocalRandom;

import com.ssafy.jeolyakmon.user.dto.OneWonStartRequest;
import com.ssafy.jeolyakmon.user.dto.OneWonStartResponse;
import com.ssafy.jeolyakmon.user.dto.OneWonVerifyRequest;
import com.ssafy.jeolyakmon.user.dto.OneWonVerifyResponse;
import lombok.RequiredArgsConstructor;
import org.springframework.beans.factory.annotation.Value;
import org.springframework.http.*;
import org.springframework.stereotype.Service;
import org.springframework.web.client.RestClientResponseException;
import org.springframework.web.client.RestTemplate;

@Service
@RequiredArgsConstructor
public class OneWonAuthService {

    private final RestTemplate restTemplate;     // @Bean 필요
    private final ObjectMapper objectMapper;
    private final UserRepository userRepository;

    @Value("${spring.datasource.bankapi}")
    private String baseUrl; // https://finopenapi.ssafy.io

    // 공통 헤더 상수(문서 고정 값)
    @Value("00100")
    private String institutionCode;
    @Value("001")
    private String fintechAppNo;
    @Value("jeolyakmon")
    private String authText;

    // API KEY (문서에서 발급 받은 값)
    @Value("${spring.datasource.apikey}")
    private String apiKey;

    /** 1원 인증 시작 */
    public OneWonStartResponse openAccountAuth(OneWonStartRequest req) {
        // 1) 사용자 조회 + userKey 확보
        User user = userRepository.findByPublicId(req.getPublicId())
                .orElseThrow(() -> new IllegalArgumentException("USER_NOT_FOUND"));
        String userKey = Optional.ofNullable(user.getUserKey())
                .orElseThrow(() -> new IllegalStateException("USER_KEY_NOT_SET"));

        // 2) URL
        String url = baseUrl + "accountAuth/openAccountAuth";

        // 3) Header 작성
        Map<String, String> header = buildHeader("openAccountAuth", "openAccountAuth", userKey);

        // 4) 요청 바디
        Map<String, Object> body = new HashMap<>();
        body.put("Header", header);
        body.put("accountNo", req.getAccountNo());
        body.put("authText",authText);

        // 5) HTTP 호출
        JsonNode root = postForJson(url, body);

        // 6) 응답 검증
        ensureOk(root);

        // 7) REC 파싱
        JsonNode rec = root.path("REC");
        String txnNo = rec.path("transactionUniqueNo").asText(null);
        String accountNo = rec.path("accountNo").asText(null);
        if (txnNo == null || accountNo == null) {
            throw new IllegalStateException("INVALID_RESPONSE: missing REC fields");
        }
        return new OneWonStartResponse(txnNo, accountNo);
    }

    /** 인증코드 검증 */
    public OneWonVerifyResponse checkAuthCode(OneWonVerifyRequest req) {
        User user = userRepository.findByPublicId(req.getPublicId())
                .orElseThrow(() -> new IllegalArgumentException("USER_NOT_FOUND"));
        String userKey = Optional.ofNullable(user.getUserKey())
                .orElseThrow(() -> new IllegalStateException("USER_KEY_NOT_SET"));

        String url = baseUrl + "accountAuth/checkAuthCode";

        Map<String, String> header = buildHeader("checkAuthCode", "checkAuthCode", userKey);

        Map<String, Object> body = new HashMap<>();
        body.put("Header", header);
        body.put("accountNo", req.getAccountNo());
        body.put("authText", authText);
        body.put("authCode", req.getAuthCode()); // 4자리 숫자

        JsonNode root = postForJson(url, body);
        ensureOk(root);

        JsonNode rec = root.path("REC");
        String status = rec.path("status").asText("");
        String txnNo  = rec.path("transactionUniqueNo").asText(null);
        String accountNo = rec.path("accountNo").asText(null);
        if (txnNo == null || accountNo == null) {
            throw new IllegalStateException("INVALID_RESPONSE: missing REC fields");
        }
        return new OneWonVerifyResponse(status, txnNo, accountNo);
    }

    // === 공통 유틸 ===

    private Map<String, String> buildHeader(String apiName, String apiServiceCode, String userKey) {
        String today = new SimpleDateFormat("yyyyMMdd").format(new Date());
        ZonedDateTime now = ZonedDateTime.now(ZoneId.of("Asia/Seoul"));
        String timeHHmmss = now.format(DateTimeFormatter.ofPattern("HHmmss", Locale.KOREAN));
        String instTxnNo = genInstitutionTransactionUniqueNo(); // 20자리

        Map<String, String> h = new HashMap<>();
        h.put("apiName", apiName);
        h.put("transmissionDate", today);
        h.put("transmissionTime", timeHHmmss);
        h.put("institutionCode", institutionCode);
        h.put("fintechAppNo", fintechAppNo);
        h.put("apiServiceCode", apiServiceCode);
        h.put("institutionTransactionUniqueNo", instTxnNo);
        h.put("apiKey", apiKey);
        h.put("userKey", userKey);
        return h;
    }

    private String genInstitutionTransactionUniqueNo() {
        // yyyyMMddHHmmss(14) + 6자리 난수 = 20자리
        String ts = new SimpleDateFormat("yyyyMMddHHmmss").format(new Date());
        int rnd = ThreadLocalRandom.current().nextInt(0, 1_000_000);
        return ts + String.format("%06d", rnd);
    }

    private JsonNode postForJson(String url, Map<String, Object> body) {
        HttpHeaders headers = new HttpHeaders();
        headers.setContentType(MediaType.APPLICATION_JSON);
        HttpEntity<Map<String, Object>> entity = new HttpEntity<>(body, headers);

        try {
            ResponseEntity<String> resp = restTemplate.postForEntity(url, entity, String.class);
            if (!resp.getStatusCode().is2xxSuccessful() || resp.getBody() == null) {
                throw new IllegalStateException("FinOpenAPI 호출 실패: " + resp.getStatusCode());
            }
            return objectMapper.readTree(resp.getBody());
        } catch (RestClientResponseException e) {
            throw new IllegalStateException("FinOpenAPI HTTP 오류: "
                    + e.getRawStatusCode() + " - " + e.getResponseBodyAsString(), e);
        } catch (Exception e) {
            throw new IllegalStateException("FinOpenAPI 처리 중 예외", e);
        }
    }

    private void ensureOk(JsonNode root) {
        JsonNode header = root.path("Header");
        if (header.isMissingNode()) return; // 어떤 API는 Header가 없을 수도 있음
        String code = header.path("responseCode").asText("");
        if (!code.isEmpty() && !"H0000".equals(code)) {
            String msg = header.path("responseMessage").asText("");
            throw new IllegalStateException("FinOpenAPI 오류: " + code + " - " + msg);
        }
    }


}
