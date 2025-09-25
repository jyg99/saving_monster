package com.ssafy.jeolyakmon.user.service;



import com.ssafy.jeolyakmon.user.util.PhoneNormalizer;
import lombok.AllArgsConstructor;
import org.springframework.stereotype.Service;

@Service
@AllArgsConstructor
public class SmsOtpService {

    private final SmsGateService smsGateService;

    /** OTP 검증 */
    public void verifyFirebase(String rawPhone) {
        String phone = PhoneNormalizer.normalizeBasic(rawPhone);
        smsGateService.markSignupOk(phone);
    }
}
