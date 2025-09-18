package com.ssafy.jeolyakmon.user.controller;


import com.ssafy.jeolyakmon.user.dto.SimpleResponse;
import com.ssafy.jeolyakmon.user.dto.SmsRequestDto;
import com.ssafy.jeolyakmon.user.dto.SmsVerifyDto;
import com.ssafy.jeolyakmon.user.service.SmsOtpService;
import jakarta.validation.Valid;
import org.springframework.http.ResponseEntity;
import org.springframework.web.bind.annotation.PostMapping;
import org.springframework.web.bind.annotation.RequestBody;
import org.springframework.web.bind.annotation.RequestMapping;
import org.springframework.web.bind.annotation.RestController;

@RestController
@RequestMapping("/api/auth/sms")
public class SmsOtpController {

    private final SmsOtpService smsOtpService;

    public SmsOtpController(SmsOtpService smsOtpService) {
        this.smsOtpService = smsOtpService;
    }

    @PostMapping("/request")
    public ResponseEntity<SimpleResponse> request(@RequestBody @Valid SmsRequestDto dto) {
        smsOtpService.issue(dto.getPhone(), dto.getPurpose());
        return ResponseEntity.ok(new SimpleResponse(true, "인증번호를 전송했습니다."));
    }

    @PostMapping("/verify")
    public ResponseEntity<SimpleResponse> verify(@RequestBody @Valid SmsVerifyDto dto) {
        smsOtpService.verify(dto.getPhone(), dto.getCode());
        return ResponseEntity.ok(new SimpleResponse(true, "인증되었습니다."));
    }
}
