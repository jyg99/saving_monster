package com.ssafy.jeolyakmon.card;


import com.ssafy.jeolyakmon.card.dto.Request.BudgetRequestDto;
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
import java.util.*;

@Controller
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
    public ResponseEntity<List<IncomeResponseDto>> incomeAll(@RequestBody RequestCardDto requestDto){

        List<IncomeResponseDto> list = cardService.findAllIncome(requestDto.getPublic_id());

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

        for(DaySpendDto dto : list){
            System.out.println("Dayspend 설명");
            System.out.println("amount : " + dto.getAmount());
            System.out.println("cat_type : " + dto.getCatType());
            System.out.println("cat_type : " + dto.getSpendTime());
            System.out.println("merchant_type : " + dto.getMerchantName());
        }

        return ResponseEntity.ok(list);
    }
}