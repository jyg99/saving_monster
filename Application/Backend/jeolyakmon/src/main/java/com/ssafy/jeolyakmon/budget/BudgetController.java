package com.ssafy.jeolyakmon.budget;

import com.ssafy.jeolyakmon.budget.dto.response.BudgetResponse;
import com.ssafy.jeolyakmon.budget.service.BudgetService;
import com.ssafy.jeolyakmon.card.dto.Request.RequestCardDto;
import lombok.RequiredArgsConstructor;
import org.springframework.http.ResponseEntity;
import org.springframework.web.bind.annotation.PostMapping;
import org.springframework.web.bind.annotation.RequestBody;
import org.springframework.web.bind.annotation.RequestMapping;
import org.springframework.web.bind.annotation.RestController;


@RestController
@RequiredArgsConstructor
@RequestMapping("/api/budget")
public class BudgetController {

    private final BudgetService budgetService;

    @PostMapping("/requestOfDaySpendTest")
    public ResponseEntity<BudgetResponse> generateDailyReports(@RequestBody RequestCardDto requestDto) {

        BudgetResponse body = budgetService.getDailyReport(requestDto.getPublic_id());

        return ResponseEntity.ok(body);
    }


}