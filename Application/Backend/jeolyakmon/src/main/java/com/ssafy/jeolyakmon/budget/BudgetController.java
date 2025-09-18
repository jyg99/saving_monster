package com.ssafy.jeolyakmon.budget;

import com.ssafy.jeolyakmon.budget.dto.response.AnalyzeBudget;
import com.ssafy.jeolyakmon.budget.dto.response.BudgetResponse;
import com.ssafy.jeolyakmon.budget.service.BudgetService;
import com.ssafy.jeolyakmon.card.dto.Request.RequestCardDto;
import com.ssafy.jeolyakmon.entity.Budget;
import lombok.RequiredArgsConstructor;
import org.springframework.http.ResponseEntity;
import org.springframework.web.bind.annotation.*;


@RestController
@RequiredArgsConstructor
@RequestMapping("/api/budget")
public class BudgetController {

    private final BudgetService budgetService;

    @GetMapping("/getBudget/{publicID}")
    public ResponseEntity<AnalyzeBudget> getBudget(@RequestParam String publicId){

        AnalyzeBudget budget = budgetService.getBudgetById(publicId);

        return null;
    }


    @PostMapping("/requestOfDaySpendTest")
    public ResponseEntity<BudgetResponse> generateDailyReports(@RequestBody RequestCardDto requestDto) {

        BudgetResponse body = budgetService.getDailyReport(requestDto.getPublic_id());

        return ResponseEntity.ok(body);
    }


}