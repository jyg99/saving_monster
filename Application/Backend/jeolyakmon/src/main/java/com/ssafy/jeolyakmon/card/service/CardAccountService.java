package com.ssafy.jeolyakmon.card.service;

import com.ssafy.jeolyakmon.bankaccount.service.BankAccountService;
import com.ssafy.jeolyakmon.card.dto.Request.BudgetRequestDto;
import com.ssafy.jeolyakmon.card.dto.Response.BudgetResponseDto;
import com.ssafy.jeolyakmon.card.repository.BudgetRepository;
import com.ssafy.jeolyakmon.card.repository.CardAccountRepository;
import com.ssafy.jeolyakmon.entity.BankAccount;
import com.ssafy.jeolyakmon.entity.Budget;
import com.ssafy.jeolyakmon.entity.Card;
import com.ssafy.jeolyakmon.entity.User;
import lombok.RequiredArgsConstructor;
import org.springframework.dao.DataIntegrityViolationException;
import org.springframework.stereotype.Service;
import org.springframework.transaction.annotation.Transactional;

import java.math.BigDecimal;
import java.time.LocalDate;
import java.util.*;

@Service
@RequiredArgsConstructor
public class CardAccountService {

    private final CardAccountRepository cardAccountRepository;
    private final BudgetRepository budgetRepository;


    @Transactional
    public void insertBudget(Long publicId, LocalDate month, BigDecimal incomeBase, BigDecimal rulePercent, BigDecimal monthlyBudget, BigDecimal weekBudget, BigDecimal dayBudget){

        try{
            Budget budget = new Budget();
            budget.setUserId(publicId);
            budget.setMonth(month);
            budget.setIncomeBase(incomeBase);
            budget.setRulePercent(rulePercent);
            budget.setMonthlyBudget(monthlyBudget);
            budget.setWeeklyBudget(weekBudget);
            budget.setYDailyBudget(dayBudget);


            if (budgetRepository.save(budget).getId() == null) {
                throw new IllegalStateException("예산 INSERT 실패(userId=" + publicId + ", month=" + month + ")");
            }

        }catch (DataIntegrityViolationException e) {
            // 유니크 제약 등 위반 시
            throw new IllegalStateException("예산 INSERT 제약 위반(userId=" + publicId + ", month=" + month + ")", e);
        }
    }

    public List<String> findAllAccount(Long userId){

        if (userId == null) return List.of();
        return cardAccountRepository.findCardNosByUserId(userId);

    }

    public int insertAll(User user, List<Map<String,String>> list){
        List<Card> save = new ArrayList<>();

        for(Map<String,String> mp : list){


            Card card = new Card();

            card.setUserId(user.getId());
            card.setSelected((byte)0);
            card.setIssuer(mp.get("cardIssuerName").trim());
            card.setCvc(mp.get("cvc").trim());
            card.setCardNo(mp.get("cardNo").trim());
            card.setAccountNo(Long.valueOf(mp.get("withdrawalAccountNo").trim()));

            save.add(card);
        }

        if (save.isEmpty()) return 0;
        cardAccountRepository.saveAll(save);
        return save.size();


    }


}
