package com.ssafy.jeolyakmon.user.service;


import lombok.RequiredArgsConstructor;
import org.springframework.beans.factory.annotation.Value;
import org.springframework.data.redis.core.StringRedisTemplate;
import org.springframework.stereotype.Service;

import java.time.Duration;

@Service
@RequiredArgsConstructor
public class SmsGateService {

    private final StringRedisTemplate redis;

    @Value("${spring.app.sms.ok-ttl-sec:600}")     // SMS 인증 후 가입 가능한 시간(초)
    private long smsOkTtlSec;

    @Value("${spring.app.enroll.window-sec:600}")  // 가입 직후 Enroll 가능한 시간(초)
    private long enrollWindowSec;

    private String kSignup(String phoneNorm)   { return "smsok:signup:" + phoneNorm; }
    private String kEnroll(String publicId)    { return "smsok:enroll:" + publicId; }

    /** SMS 인증 성공시 호출 (phone 기준) */
    public void markSignupOk(String phoneNorm) {
        redis.opsForValue().set(kSignup(phoneNorm), "1", Duration.ofSeconds(smsOkTtlSec));
    }

    /** 가입 시점에 check & consume */
    public boolean consumeSignupOk(String phoneNorm) {
        String key = kSignup(phoneNorm);
        Boolean exists = redis.hasKey(key);
        if (Boolean.TRUE.equals(exists)) {
            redis.delete(key);
            return true;
        }
        return false;
    }

    /** 가입 완료 후 publicId 기준으로 Enroll 윈도우 부여 */
    public void grantEnrollWindow(String publicId) {
        redis.opsForValue().set(kEnroll(publicId), "1", Duration.ofSeconds(enrollWindowSec));
    }

    /** Enroll 시점에 check & consume */
    public boolean consumeEnrollOk(String publicId) {
        String key = kEnroll(publicId);
        Boolean exists = redis.hasKey(key);
        if (Boolean.TRUE.equals(exists)) {
            redis.delete(key);
            return true;
        }
        return false;
    }
}
