package com.ssafy.jeolyakmon.card.service;


import com.fasterxml.jackson.core.type.TypeReference;
import com.fasterxml.jackson.databind.JsonNode;
import com.fasterxml.jackson.databind.ObjectMapper;
import com.ssafy.jeolyakmon.card.dto.Request.DaySpendDto;
import com.ssafy.jeolyakmon.card.repository.CardAccountRepository;
import com.ssafy.jeolyakmon.card.repository.TransactionsRawRepository;
import com.ssafy.jeolyakmon.entity.User;
import lombok.RequiredArgsConstructor;
import org.springframework.beans.factory.annotation.Value;
import org.springframework.http.HttpEntity;
import org.springframework.http.HttpHeaders;
import org.springframework.http.MediaType;
import org.springframework.http.ResponseEntity;
import org.springframework.stereotype.Service;
import org.springframework.web.client.RestClientResponseException;
import org.springframework.web.client.RestTemplate;

import java.text.SimpleDateFormat;
import java.time.LocalDate;
import java.time.ZoneId;
import java.time.ZonedDateTime;
import java.time.format.DateTimeFormatter;
import java.util.*;


@Service
@RequiredArgsConstructor
public class CardService {

    private final CardQueryService cardQueryService;
    private final CardAccountService cardAccountService;
    private final RestTemplate restTemplate;
    private final ObjectMapper objectMapper;
    private final TransactionsRawRepository tRawRepo;

    @Value("${spring.datasource.bankapi}")
    private String bankBaseApi;

    @Value("${spring.datasource.apikey}")
    private String apiBaseKey;


    public List<DaySpendDto> findDaySpend(String publicId){

        User user = cardQueryService.getById(publicId);
        //List<String> card = findCardNo(user.getId());
        ZoneId KST = ZoneId.of("Asia/Seoul");
        DateTimeFormatter HHMMSS = DateTimeFormatter.ofPattern("HHmmss");

        LocalDate target = LocalDate.now(KST).minusDays(1);

        return tRawRepo.findByUserIdAndSpendDateAndTransactionType(user.getId(), target, "1").stream()
                .map(t -> DaySpendDto.builder()
                        .amount(t.getAmount())
                        .spendTime(t.getSpendTime().toLocalTime().format(HHMMSS)) // 120530
                        .catType(t.getCatType())
                        .merchantName(t.getMerchantName())
                        .build())
                .toList();
    }

    public List<String> findCardNo(Long userId){

        List<String> card = cardAccountService.findAllAccount(userId);
        return (card == null || card.isEmpty()) ? null : card;
    }


    public List<Map<String, String>> findAll(String publicId){

        User user = cardQueryService.getById(publicId);

        // HTTP 활용해 데이터 불러오기
        String url = bankBaseApi + "creditCard/inquireSignUpCreditCardList";

        SimpleDateFormat sdf = new SimpleDateFormat("yyyyMMdd");
        Calendar c1 = Calendar.getInstance();
        String strToday = sdf.format(c1.getTime());
        ZonedDateTime nowSeoul = ZonedDateTime.now(ZoneId.of("Asia/Seoul"));
        DateTimeFormatter f = DateTimeFormatter.ofPattern("HHmm").withLocale(Locale.KOREAN);
        String time = nowSeoul.format(f) + "00";
        HttpHeaders headers = new HttpHeaders();
        headers.setContentType(MediaType.APPLICATION_JSON);
        HashMap<String, String> header = new LinkedHashMap<>();

        header.put("apiName", "inquireSignUpCreditCardList");
        header.put("transmissionDate" , strToday);
        header.put("transmissionTime", time);
        header.put("institutionCode", "00100");
        header.put("fintechAppNo", "001");
        header.put("apiServiceCode", "inquireSignUpCreditCardList");
        header.put("institutionTransactionUniqueNo", String.valueOf(RandomNumber()));
        header.put("apiKey", apiBaseKey);
        header.put("userKey", user.getUserKey());

        Map<String, Object> body = Map.of("Header" , header);

        HttpEntity<Map<String,Object>> entity = new HttpEntity<>(body, headers);

        try {
            ResponseEntity<String> resp = restTemplate.postForEntity(url, entity, String.class);

//            // 1) 상태·헤더 로그
//            System.out.println("[FinOpenAPI] HTTP Status=" + resp.getStatusCode());
//            resp.getHeaders().forEach((k, v) -> System.out.println("[FinOpenAPI] Header " + k + ": " + v));
//
//            // 2) 바디 원문 + 예쁘게
            String raw = resp.getBody();
//            System.out.println("[FinOpenAPI] RAW body: " + raw);

            try {
                JsonNode pretty = objectMapper.readTree(raw);
                String prettyJson = objectMapper.writerWithDefaultPrettyPrinter().writeValueAsString(pretty);
                System.out.println("[FinOpenAPI] Pretty body:\n" + prettyJson);
            } catch (Exception ignore) { /* RAW만 출력해도 OK */ }

            //
            if (!resp.getStatusCode().is2xxSuccessful() || resp.getBody() == null) {
                throw new IllegalStateException("FinOpenAPI 호출 실패: " + resp.getStatusCode());
            }

            JsonNode root = objectMapper.readTree(resp.getBody());
            String code = root.path("Header").path("responseCode").asText("");
            if (!"H0000".equals(code)) {
                String msg = root.path("Header").path("responseMessage").asText("");
                throw new IllegalStateException("FinOpenAPI 오류: " + code + " - " + msg);
            }

            JsonNode rec = root.path("REC");

            if (!rec.isArray()) return List.of();

            List<Map<String,String>> list = objectMapper.convertValue(rec, new TypeReference<List<Map<String,String>>>() {});

            cardAccountService.insertAll(user, list);

            return objectMapper.convertValue(rec, new TypeReference<List<Map<String,String>>>() {});
        } catch (RestClientResponseException e) {
            throw new IllegalStateException("FinOpenAPI HTTP 오류: " + e.getRawStatusCode() + " - " + e.getResponseBodyAsString(), e);
        } catch (Exception e) {
            throw new IllegalStateException("FinOpenAPI 처리 중 예외", e);
        }

    }

    private String RandomNumber(){

        Random random = new Random();
        String num = "";

        for(int i = 0;  i < 20; i++){
            int tmpNum = random.nextInt(10);
            num += String.valueOf(tmpNum);
        }
        //System.out.println("Random Number : " + num);
        return num;
    }


}
