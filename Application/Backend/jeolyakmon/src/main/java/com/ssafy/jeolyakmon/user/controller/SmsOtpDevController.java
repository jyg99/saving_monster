package com.ssafy.jeolyakmon.user.controller;

import org.springframework.context.annotation.Profile;
import org.springframework.data.redis.core.StringRedisTemplate;
import org.springframework.web.bind.annotation.GetMapping;
import org.springframework.web.bind.annotation.RequestMapping;
import org.springframework.web.bind.annotation.RequestParam;
import org.springframework.web.bind.annotation.RestController;

import java.util.Map;

@Profile({"dev","test"})
@RestController
@RequestMapping("/api/auth/sms/dev")
public class SmsOtpDevController {
    private final StringRedisTemplate redis;
    public SmsOtpDevController(StringRedisTemplate redis){ this.redis = redis; }

    @GetMapping("/code")
    public Map<String,String> peek(@RequestParam String phone) {
        var key = "sms:otp:" + phone.replaceAll("[^0-9+]", "");
        var map = redis.opsForHash().entries(key);
        if (map == null || !map.containsKey("code_plain")) {
            throw new IllegalArgumentException("코드가 없거나 만료됨(또는 dev 저장 비활성화)");
        }
        return Map.of("code", (String) map.get("code_plain"));
    }
}