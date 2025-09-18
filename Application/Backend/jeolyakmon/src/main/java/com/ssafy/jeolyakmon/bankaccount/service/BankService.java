package com.ssafy.jeolyakmon.bankaccount.service;

import com.fasterxml.jackson.databind.JsonNode;
import com.fasterxml.jackson.databind.ObjectMapper;
import com.ssafy.jeolyakmon.entity.User;
import lombok.RequiredArgsConstructor;
import org.springframework.beans.factory.annotation.Value;
import org.springframework.http.*;
import org.springframework.stereotype.Service;
import org.springframework.web.client.RestClientResponseException;
import org.springframework.web.client.RestTemplate;
import com.fasterxml.jackson.core.type.TypeReference;
import java.text.SimpleDateFormat;
import java.time.ZoneId;
import java.time.ZonedDateTime;
import java.time.format.DateTimeFormatter;
import java.util.*;

@Service
@RequiredArgsConstructor
public class BankService {

    private final RestTemplate restTemplate;
    private final ObjectMapper objectMapper;
    private final BankQueryService userQueryService;
    private final BankAccountService bankAccountService;

    @Value("${spring.datasource.bankapi}")
    private String bankBaseUrl;

    @Value("${spring.datasource.apikey}")
    private String apiBaseKey;

    public String creatAccount(String user_id){

        User user = userQueryService.getById(user_id);

        // BankAccountService로 create 구현
        String url = bankBaseUrl + "demandDeposit/createDemandDepositAccount";
        SimpleDateFormat sdf = new SimpleDateFormat("yyyyMMdd");
        Calendar c1 = Calendar.getInstance();
        String strToday = sdf.format(c1.getTime());
        ZonedDateTime nowSeoul = ZonedDateTime.now(ZoneId.of("Asia/Seoul"));
        DateTimeFormatter f = DateTimeFormatter.ofPattern("HHmm").withLocale(Locale.KOREAN);
        String time = nowSeoul.format(f) + "00";
        HttpHeaders headers = new HttpHeaders();
        headers.setContentType(MediaType.APPLICATION_JSON);
        HashMap<String, String> header = new LinkedHashMap<>();



        header.put("apiName", "createDemandDepositAccount");
        header.put("transmissionDate" , strToday);
        header.put("transmissionTime", time);
        header.put("institutionCode", "00100");
        header.put("fintechAppNo", "001");
        header.put("apiServiceCode", "createDemandDepositAccount");
        header.put("institutionTransactionUniqueNo", String.valueOf(RandomNumber()));
        header.put("apiKey", apiBaseKey);
        header.put("userKey", user.getUserKey());

        Map<String, Object> payload = new LinkedHashMap<>();
        payload.put("Header" , header);
        payload.put("accountTypeUniqueNo", "999-1-b682a4617b1242");

        HttpEntity<Map<String, Object>> res = new HttpEntity(payload, headers);

        try{
            ResponseEntity<String> response = restTemplate.postForEntity(url, res, String.class);
            //HttpStatusCode status = response.getStatusCode();
            //String body = response.getBody();
            //System.out.println(body);
            if (!response.getStatusCode().is2xxSuccessful() || response.getBody() == null) {
                throw new IllegalStateException("계좌 생성 API 호출 실패: " + response.getStatusCode());
            }

            JsonNode root = objectMapper.readTree(response.getBody());
            String code = root.path("Header").path("responseCode").asText("");
            if (!"H0000".equals(code)) {
                String msg = root.path("Header").path("responseMessage").asText("");
                throw new IllegalStateException("FinOpenAPI 오류: " + code + " - " + msg);
            }

            JsonNode rec = root.path("REC");
            String account = root.path("REC").path("accountNo").asText(null);
            if (account == null || account.isBlank()) {
                throw new IllegalStateException("FinOpenAPI 응답에 accountNo 없음");
            }
            //System.out.println(account);
            //DB 저장
            boolean chk = bankAccountService.addAccount(user, account);

            if (!chk) {
                throw new IllegalStateException("계좌 DB 저장 실패 (userId=" + user.getId() + ", account=" + account + ")");
            }


            return account;
        }catch (RestClientResponseException e) {
            throw new IllegalStateException("FinOpenAPI HTTP 오류: " + e.getRawStatusCode() + " - " + e.getResponseBodyAsString(), e);
        } catch (Exception e) {
            throw new IllegalStateException("FinOpenAPI 처리 중 예외", e);
        }



    }



    public List<Map<String,String>> bringAccount(String userId){

        // 수시 입출금 계좌 api를 통해 계좌 가져오기
        System.out.println("userId : " + userId);
        User user = userQueryService.getById(userId);
        System.out.println("userId : " + user.getId() + " userPulicId : " + user.getPublicId());

        System.out.println("사용자 userKey : " + user.getUserKey());

        String HTTPURL = bankBaseUrl + "demandDeposit/inquireDemandDepositAccountList";
        String RanNum = RandomNumber();

        SimpleDateFormat sdf = new SimpleDateFormat("yyyyMMdd");
        Calendar c1 = Calendar.getInstance();
        String strToday = sdf.format(c1.getTime());
        ZonedDateTime nowSeoul = ZonedDateTime.now(ZoneId.of("Asia/Seoul"));
        DateTimeFormatter f = DateTimeFormatter.ofPattern("HHmm").withLocale(Locale.KOREAN);
        String time = nowSeoul.format(f) + "00";
        //System.out.println("strToday : " + strToday);
        //System.out.println("HHMMSS : " + time);
        // HttpHeader의 Header 생성
        HttpHeaders headers = new HttpHeaders();
        headers.setContentType(MediaType.APPLICATION_JSON);

        Map<String, String> header = new HashMap<>();

        header.put("apiName", "inquireDemandDepositAccountList");
        header.put("transmissionDate", strToday);
        header.put("transmissionTime", time);
        header.put("institutionCode", "00100");
        header.put("fintechAppNo", "001");
        header.put("apiServiceCode", "inquireDemandDepositAccountList");
        header.put("institutionTransactionUniqueNo", RanNum);
        header.put("apiKey", apiBaseKey);
        header.put("userKey", user.getUserKey());

        // HttpHeader의 body 생성
        Map<String, Object> body = Map.of("Header" , header);

        HttpEntity<Map<String,Object>> entity = new HttpEntity<>(body, headers);

        try {
            ResponseEntity<String> resp = restTemplate.postForEntity(HTTPURL, entity, String.class);
//            // 1) 상태·헤더 로그
//            System.out.println("[FinOpenAPI] HTTP Status=" + resp.getStatusCode());
//            resp.getHeaders().forEach((k, v) -> System.out.println("[FinOpenAPI] Header " + k + ": " + v));
//
//            // 2) 바디 원문 + 예쁘게
//            String raw = resp.getBody();
//            System.out.println("[FinOpenAPI] RAW body: " + raw);
//
//            try {
//                JsonNode pretty = objectMapper.readTree(raw);
//                String prettyJson = objectMapper.writerWithDefaultPrettyPrinter().writeValueAsString(pretty);
//                System.out.println("[FinOpenAPI] Pretty body:\n" + prettyJson);
//            } catch (Exception ignore) { /* RAW만 출력해도 OK */ }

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
            System.out.println("list 크기 : " + list.size());

            int check = bankAccountService.insertAll(user, list);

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