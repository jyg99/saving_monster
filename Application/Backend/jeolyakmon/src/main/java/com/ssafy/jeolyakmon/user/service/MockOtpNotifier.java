package com.ssafy.jeolyakmon.user.service;

import org.slf4j.Logger;
import org.slf4j.LoggerFactory;
import org.springframework.context.annotation.Profile;
import org.springframework.stereotype.Service;

@Profile({"dev","test"})
@Service
public class MockOtpNotifier implements OtpNotifier {
    private static final Logger log = LoggerFactory.getLogger(MockOtpNotifier.class);
    @Override
    public void send(String phone, String text) {
        // 주의: 운영 로그에 평문 OTP 남기지 말 것. (dev/test에서만!)
        log.info("[MOCK] OTP to {} => {}", phone, text);
    }
}
