package com.ssafy.jeolyakmon.user.service;


import com.fasterxml.jackson.core.type.TypeReference;
import com.fasterxml.jackson.databind.JsonNode;
import com.fasterxml.jackson.databind.ObjectMapper;
import com.ssafy.jeolyakmon.common.repository.UserRepository;
import com.ssafy.jeolyakmon.entity.User;
import java.util.HashMap;
import java.util.Locale;
import java.util.Map;
import lombok.RequiredArgsConstructor;
import org.springframework.beans.factory.annotation.Value;
import org.springframework.http.*;
import org.springframework.stereotype.Service;
import org.springframework.transaction.annotation.Transactional;
import org.springframework.web.client.RestClientResponseException;
import org.springframework.web.client.RestTemplate;

@Service
@RequiredArgsConstructor
public class ExternalService {

    private final RestTemplate restTemplate;     // @Bean 으로 등록돼 있어야 함
    private final ObjectMapper objectMapper;
    private final UserRepository userRepository;

    @Value("https://finopenapi.ssafy.io")
    private String baseUrl; // 예: https://finopenapi.ssafy.io

    @Value("${spring.datasource.apikey}")
    private String apiKey;  // 문서에 나온 10자리 API KEY

    // 알리아스 이메일의 도메인(응답 userId 길이 제한 40에 맞춰 짧게! 예: jkm.io)
    @Value("jeolyakmon.com")
    private String aliasDomain;

    /**
     * 외부 회원가입 API 호출 → userKey 반환 (+ 우리 DB에 저장)
     * userId(이메일)가 없다면 publicId 기반 "알리아스 이메일"을 생성해 사용.
     */
    @Transactional
    public String registerMemberAndSaveUserKey(User user) {
        String userIdEmail = resolveEmailForExternal(user);
        String url = baseUrl + "/ssafy/api/v1/member";

        // HTTP 헤더
        HttpHeaders headers = new HttpHeaders();
        headers.setContentType(MediaType.APPLICATION_JSON);

        // 바디
        Map<String, Object> body = new HashMap<>();
        body.put("apiKey", apiKey);
        body.put("userId", userIdEmail);

        HttpEntity<Map<String, Object>> entity = new HttpEntity<>(body, headers);

        try {
            ResponseEntity<String> resp = restTemplate.postForEntity(url, entity, String.class);

            if (!resp.getStatusCode().is2xxSuccessful() || resp.getBody() == null) {
                throw new IllegalStateException("FinOpenAPI 호출 실패: " + resp.getStatusCode());
            }

            JsonNode root = objectMapper.readTree(resp.getBody());

            // 일부 API는 Header/responseCode 패턴이 있지만, 이 회원가입 API는 예시상 바로 필드가 내려옵니다.
            // 그래도 방어적으로 Header가 있으면 확인.
            if (root.has("Header")) {
                String code = root.path("Header").path("responseCode").asText("");
                if (!"H0000".equals(code)) {
                    String msg = root.path("Header").path("responseMessage").asText("");
                    throw new IllegalStateException("FinOpenAPI 오류: " + code + " - " + msg);
                }
            }

            String userKey = root.path("userKey").asText(null);
            if (userKey == null || userKey.isBlank()) {
                throw new IllegalStateException("FinOpenAPI 응답에 userKey 없음");
            }

            // 우리 DB에 저장
            return userKey;

        } catch (RestClientResponseException e) {
            // HTTP 4xx/5xx 바디까지 함께 로깅/전파
            throw new IllegalStateException(
                    "FinOpenAPI HTTP 오류: " + e.getRawStatusCode() + " - " + e.getResponseBodyAsString(), e);
        } catch (Exception e) {
            throw new IllegalStateException("FinOpenAPI 처리 중 예외", e);
        }
    }

    /** 외부 API용 이메일 결정: 실제 이메일 있으면 그대로, 없으면 publicId 기반 알리아스 생성 */
    private String resolveEmailForExternal(User user) {
        return aliasFromPublicId(user.getPublicId());
    }

    /**
     * publicId → 알리아스 이메일.
     * 외부 명세의 길이제한(<=40)에 맞도록 도메인을 짧게 유지하세요.
     * 예) "u_" + 26자 ULID + "@" + "jkm.io" = 2 + 26 + 1 + 6 = 35 (OK)
     */
    private String aliasFromPublicId(String publicId) {
        String local = "u_" + publicId.toLowerCase(Locale.ROOT);
        String email = local + "@" + aliasDomain; // 예: u_01j9...@jkm.io
        if (email.length() > 40) {
            // 혹시 도메인이 길어져 40 초과하면 로컬파트를 잘라서 맞춤
            int allowLocalLen = Math.max(1, 40 - 1 - aliasDomain.length()); // local + '@' + domain <= 40
            local = local.substring(0, Math.min(local.length(), allowLocalLen));
            email = local + "@" + aliasDomain;
        }
        return email;
    }
}
