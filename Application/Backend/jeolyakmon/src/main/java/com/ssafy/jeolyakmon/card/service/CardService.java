package com.ssafy.jeolyakmon.card.service;


import com.fasterxml.jackson.core.type.TypeReference;
import com.fasterxml.jackson.databind.JsonNode;
import com.fasterxml.jackson.databind.ObjectMapper;
import com.ssafy.jeolyakmon.card.dto.Response.DailySpendDto;
import com.ssafy.jeolyakmon.card.repository.BudgetRepository;
import com.ssafy.jeolyakmon.card.dto.Response.BudgetResponseDto;
import com.ssafy.jeolyakmon.card.dto.Response.DaySpendDto;
import com.ssafy.jeolyakmon.card.dto.Response.IncomeResponseDto;
import com.ssafy.jeolyakmon.card.repository.BudgetRepository;
import com.ssafy.jeolyakmon.card.repository.TransactionsRawRepository;
import com.ssafy.jeolyakmon.entity.Budget;
import com.ssafy.jeolyakmon.entity.TransactionsRaw;
import com.ssafy.jeolyakmon.entity.User;
import lombok.RequiredArgsConstructor;
import org.springframework.beans.factory.annotation.Value;
import org.springframework.http.HttpEntity;
import org.springframework.http.HttpHeaders;
import org.springframework.http.MediaType;
import org.springframework.http.ResponseEntity;
import org.springframework.stereotype.Service;
import org.springframework.transaction.annotation.Transactional;
import org.springframework.web.client.RestClientResponseException;
import org.springframework.web.client.RestTemplate;

import java.math.BigDecimal;
import java.math.RoundingMode;
import java.text.SimpleDateFormat;
import java.time.LocalDate;
import java.time.YearMonth;
import java.time.ZoneId;
import java.time.ZonedDateTime;
import java.time.format.DateTimeFormatter;
import java.time.temporal.TemporalAdjusters;
import java.util.*;


@Service
@RequiredArgsConstructor
public class CardService {

    private final CardQueryService cardQueryService;
    private final CardAccountService cardAccountService;
    private final RestTemplate restTemplate;
    private final ObjectMapper objectMapper;
    private final TransactionsRawRepository tRawRepo;
    private final BudgetRepository budgetRepository;

    @Value("${spring.datasource.bankapi}")
    private String bankBaseApi;

    @Value("${spring.datasource.apikey}")
    private String apiBaseKey;


    @Transactional(readOnly = true)
    public List<DailySpendDto> findDailySpend(User user, LocalDate start, LocalDate end){

        if (user == null || start == null || end == null || end.isBefore(start)) {
            return Collections.emptyList();
        }

        return tRawRepo.findDailyRowsByDate(user.getId(), "1" ,start, end);

    }


    @Transactional
    public Long calDayMoney(String publicId, String transactionType){

        User user = cardQueryService.getById(publicId);

        ZoneId KST = ZoneId.of("Asia/Seoul");
        LocalDate start = YearMonth.now(KST).atDay(1);
        LocalDate end = LocalDate.now(KST).minusDays(1);

        if(end.isBefore(start)) return 0L;

        Long sum;
        if (transactionType == null || transactionType.isBlank()) {
            sum = tRawRepo.sumAmountByUserAndDateBetween(user.getId(), start, end);
        } else {
            sum = tRawRepo.sumAmountByUserAndTypeAndDateBetween(user.getId(), transactionType, start, end);
        }
        return (sum == null) ? 0L : sum;

    }


    @Transactional
    public Budget findBudget(String publicId){

        User user = cardQueryService.getById(publicId);

        ZoneId KST = ZoneId.of("Asia/Seoul");
        LocalDate thisMonth = YearMonth.now(KST).atDay(1);

        Budget budget = budgetRepository.findByUserIdAndMonth(user.getId(), thisMonth);


        return budget;
    }


    @Transactional
    public BudgetResponseDto setBudget(String publicId, int money){

        User user = cardQueryService.getById(publicId);
//        BudgetResponseDto budget = new BudgetResponseDto();
//        budget.setIncome(money);
//        int totalBudget = money*30/100;
//        int WeekBudget = totalBudget/4;
//        int DayBudget = (totalBudget/4)/7;
//        budget.setTotalAvailableBudget(totalBudget);
//        budget.setWeekIncomeBudget(WeekBudget);
//        budget.setDayIncomeBudget(DayBudget);

        ZoneId KST = ZoneId.of("Asia/Seoul");
        LocalDate thisMonth = YearMonth.now(KST).atDay(1);

        BigDecimal incomeBase  = BigDecimal.valueOf(money).setScale(2, RoundingMode.HALF_UP);
        BigDecimal rulePercent = new BigDecimal("30.00");

        BigDecimal monthlyBudget = incomeBase
                .multiply(rulePercent)
                .divide(new BigDecimal("100"), 2, RoundingMode.HALF_UP);

        BigDecimal total = monthlyBudget;
        BigDecimal weekBudget = total.divide(BigDecimal.valueOf(4), 2, RoundingMode.HALF_UP);          // 주간 예산
        BigDecimal dayBudget  = weekBudget.divide(BigDecimal.valueOf(7), 2, RoundingMode.HALF_UP);

        cardAccountService.insertBudget(user.getId(), thisMonth, incomeBase, rulePercent, monthlyBudget, weekBudget, dayBudget);


        BudgetResponseDto dto = new BudgetResponseDto();
        dto.setIncome(money);
        dto.setTotalMonthBudget(total.setScale(0, RoundingMode.DOWN).intValueExact());
        dto.setWeekIncomeBudget(weekBudget.setScale(0, RoundingMode.DOWN).intValueExact());
        dto.setDayIncomeBudget(dayBudget.setScale(0, RoundingMode.DOWN).intValueExact());
        return dto;
    }


    public List<IncomeResponseDto>  findAllIncome(String publicId, List<String> cardNos){

        User user = cardQueryService.getById(publicId);

        List<String> targetCards = Optional.ofNullable(cardNos)
                .orElseGet(Collections::emptyList)
                .stream()
                .filter(Objects::nonNull)
                .map(String::trim)
                .filter(s -> !s.isEmpty())
                .distinct()
                .toList();

        if (targetCards.isEmpty()) {
            return Collections.emptyList(); // 카드 선택이 없으면 바로 종료
        }



        ZoneId KST = ZoneId.of("Asia/Seoul");
        LocalDate today = LocalDate.now(KST);
        LocalDate start = today.minusMonths(1).withDayOfMonth(1);
        LocalDate end = today.with(TemporalAdjusters.lastDayOfMonth());

        DateTimeFormatter HHMMSS = DateTimeFormatter.ofPattern("HHmmss");

        List<TransactionsRaw> rows =
                tRawRepo.findByUserIdAndCardIdInAndSpendDateBetweenAndTransactionTypeOrderBySpendDateDescSpendTimeDesc(
                        user.getId(), targetCards, start, end, "2");

//        return rows.stream()
//                .map(t -> IncomeResponseDto.builder()
//                        .amount(t.getAmount())
//                        .date(t.getSpendDate())                               // 필요시 .format(DateTimeFormatter.BASIC_ISO_DATE) -> "yyyyMMdd"
//                        .time(t.getSpendTime().toLocalTime().format(HHMMSS))  // "HHmmss" 예: 120530
//                        .merchantName(t.getMerchantName())
//                        .build())
//                .toList();

        return rows.stream()
                .map(t -> {
                    String timeStr = null;
                    if (t.getSpendTime() != null) {
                        // spendTime이 LocalDateTime 가정
                        timeStr = t.getSpendTime().toLocalTime().format(HHMMSS);
                    }
                    return IncomeResponseDto.builder()
                            .amount(t.getAmount())
                            .date(t.getSpendDate())       // 필요하면 .format(DateTimeFormatter.BASIC_ISO_DATE)
                            .time(timeStr)                // "HHmmss"
                            .merchantName(t.getMerchantName())
                            .build();
                })
                .toList();
    }

    public List<DaySpendDto> findDaySpend(String publicId){

        User user = cardQueryService.getById(publicId);
        //List<String> card = findCardNo(user.getId());
        ZoneId KST = ZoneId.of("Asia/Seoul");
        DateTimeFormatter HHMMSS = DateTimeFormatter.ofPattern("HHmmss");

        LocalDate target = LocalDate.now(KST).minusDays(1);

        return tRawRepo.findByUserIdAndSpendDateAndTransactionType(user.getId(), target, "1").stream()
                .map(t -> DaySpendDto.builder()
                        .spendTime(t.getSpendTime())
                        .merchantName(t.getMerchantName())
                        .amount(t.getAmount())
                        .catType(t.getCatType())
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
