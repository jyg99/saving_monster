package com.ssafy.jeolyakmon.bankaccount;

import com.ssafy.jeolyakmon.bankaccount.dto.Request.RequestAccountDto;
import com.ssafy.jeolyakmon.bankaccount.service.BankService;
import lombok.RequiredArgsConstructor;
import org.springframework.http.HttpStatus;
import org.springframework.http.ResponseEntity;
import org.springframework.web.bind.annotation.*;
import java.util.*;


@RestController
@RequestMapping("/api/bank")
@RequiredArgsConstructor
public class BankAccountController {

    private final BankService bankService;

    @PostMapping("/init")
    public ResponseEntity<List<Map<String, String>>> init(@RequestBody RequestAccountDto requestDto){

        List<Map<String,String>> list = bankService.bringAccount(requestDto.getPublic_id());

        return ResponseEntity.ok(list);
    }

    // 사용할 지는 모르겠지만 우선 CRUD 구현

    // 계좌 생성.
    @PostMapping("/create")
    public ResponseEntity<Void> create(@RequestBody RequestAccountDto requestDto){

        // 적금 계좌 생성.
        System.out.println("Succeed create");


        boolean check = bankService.creatAccount(requestDto.getPublic_id());
        //System.out.println("check : " + check);

        return ResponseEntity.noContent().build();
    }


}
