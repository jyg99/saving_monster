package com.ssafy.jeolyakmon.budget.service;

import com.ssafy.jeolyakmon.budget.dto.CatAgg;
import com.ssafy.jeolyakmon.budget.dto.response.*;
import com.ssafy.jeolyakmon.card.dto.Response.BudgetResponseDto;
import com.ssafy.jeolyakmon.card.dto.Response.DaySpendDto;
import com.ssafy.jeolyakmon.card.dto.Response.IncomeResponseDto;
import com.ssafy.jeolyakmon.card.repository.TransactionsRawRepository;
import com.ssafy.jeolyakmon.card.service.CardQueryService;
import com.ssafy.jeolyakmon.card.service.CardService;
import com.ssafy.jeolyakmon.common.repository.UserRepository;
import com.ssafy.jeolyakmon.entity.Budget;
import com.ssafy.jeolyakmon.entity.User;
import jakarta.persistence.EntityNotFoundException;
import lombok.RequiredArgsConstructor;
import org.springframework.http.ResponseEntity;
import org.springframework.stereotype.Service;

import java.math.RoundingMode;
import java.util.*;
import java.time.LocalDate;
import java.time.ZoneId;

@Service
@RequiredArgsConstructor
public class BudgetService {

    private final UserRepository userRepository;
    private final CardQueryService cardQueryService;
    private final CardService cardService;
    private final TransactionsRawRepository tRawRepo;

    public AnalyzeBudget getBudgetById(String publicId){

        User user = userRepository.findByPublicId(publicId)
                .orElseThrow(() -> new EntityNotFoundException("User not found: " + publicId));

        return null;
    }


    public BudgetResponse getDailyReport(String publicId){

        List<String> CATEGORY_NAMES = List.of(
                "주유", "대형마트", "교통", "교육, 육아", "통신", "해외직구",
                "식비", "카페", "술, 유흥", "쇼핑", "취미, 여가", "미용", "여행, 숙박"
        );


        User user = cardQueryService.getById(publicId);
        //1) 전일 결제 내역
        ZoneId KST = ZoneId.of("Asia/Seoul");
        List<DaySpendDto> spend = cardService.findDaySpend(publicId);
        LocalDate yesterday = LocalDate.now(KST).minusDays(1);

        Map<String, CatAgg> counters = new LinkedHashMap<>();
        for(String name : CATEGORY_NAMES) counters.put(name, new CatAgg());

        int totalSpendMoney = 0;

        for (DaySpendDto dto : spend) {
            if (dto == null || dto.getCatType() == null) continue;

            String cat = dto.getCatType();
            CatAgg agg = counters.get(cat);
            if(agg != null){
                agg.count += 1;
                Long amt = dto.getAmount();
                if (amt != null){
                    totalSpendMoney += amt.intValue();
                    agg.totalAmount += amt;
                }

            }

        }


        //DTO 조립
        BudgetResponse res = new BudgetResponse();


        Meta meta = new Meta();
        meta.setUserName(user.getName());
        meta.setDate(yesterday);
        meta.setCurrency("KRW");

        res.setMeta(meta);

        Budget budget = cardService.findBudget(publicId);

        //지금까지 사용한 돈 로직 생성.
        Long addMoney = cardService.calDayMoney(publicId, "1");

        AnalyzeBudget analyze = new AnalyzeBudget();

        int mBudget = budget.getMonthlyBudget().setScale(0, RoundingMode.DOWN).intValueExact();
        int yBudget = budget.getYDailyBudget().setScale(0, RoundingMode.DOWN).intValueExact();

        analyze.setMonthlyBudget(mBudget);
        analyze.setMonthToDateSpend(addMoney);
        analyze.setYDailyBudget(yBudget);
        analyze.setYDailySpend(totalSpendMoney);

        res.setBudget(analyze);


        List<DailyCategorySpendItem> daily = new ArrayList<>();
        for(String name : CATEGORY_NAMES){
            CatAgg agg = counters.get(name);
            DailyCategorySpendItem item = new DailyCategorySpendItem();
            item.setCategory(name);
            item.setAmount(agg == null ? 0 : (agg.totalAmount));
            item.setTxCount(agg == null ? 0 : agg.count);

            daily.add(item);

        }

        res.setDailyCategorySpend(daily);


        List<DaySpendDto> txs = cardService.findDaySpend(publicId);
        res.setTransactions(txs);


        return res;
    }

}
