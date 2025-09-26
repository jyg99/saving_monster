package com.ssafy.jeolyakmon.user.controller;


import com.google.firebase.auth.FirebaseAuth;
import com.google.firebase.auth.FirebaseAuthException;
import com.google.firebase.auth.FirebaseToken;
import com.google.firebase.auth.UserRecord;
import com.ssafy.jeolyakmon.user.dto.*;
import com.ssafy.jeolyakmon.user.service.SmsOtpService;
import jakarta.validation.Valid;
import org.springframework.http.HttpStatus;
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

    @PostMapping("/verify-firebase")
    public ResponseEntity<VerifyFirebaseTokenResponse> verifyFirebaseToken(
            @Valid @RequestBody VerifyFirebaseTokenRequest body) {

        try {
            FirebaseToken decodedToken = FirebaseAuth.getInstance().verifyIdToken(body.getIdToken());
            String uid = decodedToken.getUid();

            // 전화번호는 FirebaseToken에 없을 수 있으므로 UserRecord로 조회
            UserRecord userRecord = FirebaseAuth.getInstance().getUser(uid);
            String phone = userRecord.getPhoneNumber(); // null 가능
            smsOtpService.verifyFirebase(phone);

            return ResponseEntity.ok(
                    VerifyFirebaseTokenResponse.builder()
                            .success(true)
                            .uid(uid)
                            .phone(phone)
                            .message("verified")
                            .build()
            );

        } catch (FirebaseAuthException e) {
            return ResponseEntity.status(HttpStatus.UNAUTHORIZED)
                    .body(VerifyFirebaseTokenResponse.builder()
                            .success(false)
                            .message("verify failed: " + e.getMessage())
                            .build());
        }
    }




}
