package com.ssafy.jeolyakmon.card.controller;


import com.fasterxml.jackson.core.JsonProcessingException;
import com.ssafy.jeolyakmon.card.dto.Request.*;
import com.ssafy.jeolyakmon.card.dto.Response.BudgetResponseDto;
import com.ssafy.jeolyakmon.card.dto.Response.DaySpendDto;
import com.ssafy.jeolyakmon.card.dto.Response.IncomeResponseDto;
import com.ssafy.jeolyakmon.card.service.CardService;
import com.ssafy.jeolyakmon.entity.TransactionsRaw;
import lombok.RequiredArgsConstructor;
import org.springframework.http.ResponseEntity;
import org.springframework.stereotype.Controller;
import org.springframework.web.bind.annotation.PostMapping;
import org.springframework.web.bind.annotation.RequestBody;
import org.springframework.web.bind.annotation.RequestMapping;
import org.springframework.web.bind.annotation.RestController;

import java.util.*;

@RestController
@RequiredArgsConstructor
@RequestMapping("/api/card")
public class CardController {

    private final CardService cardService;

    @PostMapping("/batchDay")
    public ResponseEntity<List<TransactionsRaw> > batchDay(@RequestBody RequestDayDto requestDto) throws JsonProcessingException {

        System.out.println("startDate : " + requestDto.getStartDate());
        System.out.println("endDate : " + requestDto.getEndDate());
        List<TransactionsRaw>  chk = cardService.findByDay(requestDto.getPublicId(), requestDto.getStartDate(), requestDto.getEndDate());

        return ResponseEntity.ok(chk);
    }


    @PostMapping("/init/budgets")
    public ResponseEntity<BudgetResponseDto> initBudgets(@RequestBody BudgetRequestDto requestDto){

        BudgetResponseDto budget = cardService.setBudget(requestDto.getPublic_id(), requestDto.getMoney());


        return ResponseEntity.ok(budget);
    }



    @PostMapping("/income")
    public ResponseEntity<List<IncomeResponseDto>> incomeAll(@RequestBody RequestCardListDto requestDto){


        List<String> chk = requestDto.getCardsNo();

        List<IncomeResponseDto> list = cardService.findAllIncome(requestDto.getPublic_id(), requestDto.getCardsNo());

        return ResponseEntity.ok(list);
    }

    @PostMapping("/init")
    public ResponseEntity<List<Map<String,String>>> init(@RequestBody RequestCardDto requestDto){

        List<Map<String,String>> list = cardService.findAll(requestDto.getPublic_id());

        return ResponseEntity.ok(list);
    }

    @PostMapping("/dayspend")
    public ResponseEntity<List<DaySpendDto>> DaySpend(@RequestBody RequestCardDto requestDto){

        List<DaySpendDto> list = cardService.findDaySpend(requestDto.getPublic_id());

        return ResponseEntity.ok(list);
    }
}