package com.ssafy.jeolyakmon.user.controller;


import com.ssafy.jeolyakmon.user.dto.OneWonStartRequest;
import com.ssafy.jeolyakmon.user.dto.OneWonVerifyRequest;
import com.ssafy.jeolyakmon.user.service.OneWonAuthService;
import lombok.RequiredArgsConstructor;
import org.springframework.http.ResponseEntity;
import org.springframework.web.bind.annotation.*;

// KYC (Know Your Customer) : 금융·핀테크에서 고객 신원확인 절차
@RestController
@RequiredArgsConstructor
@RequestMapping("/api/kyc/one-won")
public class OneWonAuthController {

    private final OneWonAuthService service;

    /** 1원 인증 시작(1원 송금 + 기업명(authText) 전송) */
    @PostMapping("/start")
    public ResponseEntity<?> start(@RequestBody OneWonStartRequest req) {
        var result = service.openAccountAuth(req);
        return ResponseEntity.ok(result); // {transactionUniqueNo, accountNo}
    }

    /** 인증코드 검증 */
    @PostMapping("/verify")
    public ResponseEntity<?> verify(@RequestBody OneWonVerifyRequest req) {
        var result = service.checkAuthCode(req);
        return ResponseEntity.ok(result); // {status, transactionUniqueNo, accountNo}
    }
}
