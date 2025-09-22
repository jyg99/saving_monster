package com.ssafy.jeolyakmon.card.controller;


import com.ssafy.jeolyakmon.card.dto.Request.BudgetRequestDto;
import com.ssafy.jeolyakmon.card.dto.Request.RequestCardListDto;
import com.ssafy.jeolyakmon.card.dto.Response.BudgetResponseDto;
import com.ssafy.jeolyakmon.card.dto.Response.DaySpendDto;
import com.ssafy.jeolyakmon.card.dto.Request.RequestCardDto;
import com.ssafy.jeolyakmon.card.dto.Response.IncomeResponseDto;
import com.ssafy.jeolyakmon.card.service.CardService;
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