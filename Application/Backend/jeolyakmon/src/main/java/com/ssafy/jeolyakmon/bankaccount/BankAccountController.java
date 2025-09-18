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

    // 계좌 생성.
    @PostMapping("/create")
    public ResponseEntity<Map<String, Object>> create(@RequestBody RequestAccountDto requestDto){

        try{
            String accountNo = bankService.creatAccount(requestDto.getPublic_id());

            return ResponseEntity.status(HttpStatus.BAD_GATEWAY).body(Map.of(
                    "success", true,
                    "message", "계좌 생성 성공",
                    "accountNo" , accountNo
            ));
        }catch (IllegalStateException e) {
            return ResponseEntity.status(HttpStatus.BAD_REQUEST).body(Map.of(
                    "success", false,
                    "message", e.getMessage()
            ));
        } catch (org.springframework.web.client.RestClientResponseException e) {
            return ResponseEntity.status(e.getRawStatusCode()).body(Map.of(
                    "success", false,
                    "message", e.getResponseBodyAsString()
            ));
        } catch (Exception e) {
            return ResponseEntity.status(HttpStatus.INTERNAL_SERVER_ERROR).body(Map.of(
                    "success", false,
                    "message", "서버 내부 오류가 발생했습니다."
            ));
        }
    }
}