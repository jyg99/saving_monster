// src/main/java/com/ssafy/jeolyakmon/sms/service/SmsOtpService.java
package com.ssafy.jeolyakmon.user.service;

import java.time.Duration;
import java.time.LocalDate;
import java.util.Map;
import java.util.concurrent.ThreadLocalRandom;
import java.util.concurrent.TimeUnit;

import com.ssafy.jeolyakmon.user.util.PhoneNormalizer;
import org.springframework.beans.factory.annotation.Value;
import org.springframework.dao.DataAccessException;
import org.springframework.data.redis.core.RedisCallback;
import org.springframework.data.redis.core.StringRedisTemplate;
import org.springframework.security.crypto.password.PasswordEncoder;
import org.springframework.stereotype.Service;
import org.springframework.transaction.annotation.Transactional;

@Service
public class SmsOtpService {

    private final StringRedisTemplate redis;
//    private final OtpNotifier notifier;
    private final PasswordEncoder encoder;

    private final SmsGateService smsGateService;

    public SmsOtpService(StringRedisTemplate redis,
//                         OtpNotifier notifier,
                         PasswordEncoder encoder,
                         SmsGateService smsGateService) {
        this.redis = redis;
//        this.notifier = notifier;
        this.encoder = encoder;
        this.smsGateService = smsGateService;
    }

    @Value("${spring.app.otp.length:6}")
    private int otpLen;

    @Value("${spring.app.otp.ttl-seconds:300}")
    private long ttlSec;

    @Value("${spring.app.otp.resend-cooldown-seconds:60}")
    private long cooldownSec;

    @Value("${spring.app.otp.max-attempts:5}")
    private int maxAttempts;

    @Value("${spring.app.otp.daily-limit:20}")
    private int dailyLimit;

    @Value("${spring.app.otp.prefix:sms:otp:}")
    private String keyPrefix;

    @Value("${spring.app.otp.metric-prefix:sms:cnt:}")
    private String metricPrefix;

    private String otpKey(String phone) {
        return keyPrefix + phone;
    }

    private String cntKey(String phone) {
        return metricPrefix + phone + ":" + LocalDate.now();
    }



    /** OTP 발송 요청 */
    @Transactional
    public void issue(String rawPhone, String purpose) {
        String phone = PhoneNormalizer.normalizeBasic(rawPhone);



        // 1) 일일 한도
        ensureDailyLimit(phone);

        // 2) 재전송 쿨다운 (남은 TTL로 판단)
        String key = otpKey(phone);
        Long remain = redis.getExpire(key, TimeUnit.SECONDS);
        if (remain != null && remain > (ttlSec - cooldownSec)) {
            throw new IllegalStateException("재전송 대기 중입니다. 잠시 후 다시 시도하세요.");
        }

        // 3) 코드 생성 + 해시 저장 + TTL 설정
//        String code = generateNumeric(otpLen);
        String code = "123456";

        String hash = encoder.encode(code);

        // 원자적으로 pipeline 처리
        redis.executePipelined((RedisCallback<Object>) con -> {
            con.hSet(key.getBytes(), "hash".getBytes(), hash.getBytes());
            con.hSet(key.getBytes(), "attempts".getBytes(), "0".getBytes());
            con.hSet(key.getBytes(), "purpose".getBytes(), (purpose == null ? "" : purpose).getBytes());
            con.expire(key.getBytes(), ttlSec);
            return null;
        });

        // 4) 전송 (dev/test=Mock, prod=Real)
//        notifier.send(phone, "[인증번호] " + code + " (유효시간 5분)");
    }

    /** OTP 검증 */
    @Transactional(noRollbackFor = {IllegalArgumentException.class, IllegalStateException.class, DataAccessException.class})
    public void verify(String rawPhone, String codePlain) {
        String phone = PhoneNormalizer.normalizeBasic(rawPhone);
        String key = otpKey(phone);

        smsGateService.markSignupOk(phone);
        Map<Object,Object> map = redis.opsForHash().entries(key);
        if (map == null || map.isEmpty() || !map.containsKey("hash")) {
            throw new IllegalArgumentException("인증정보가 없거나 만료되었습니다.");
        }

        int attempts = Integer.parseInt((String) map.getOrDefault("attempts", "0"));
        if (attempts >= maxAttempts) {
            redis.delete(key);
            throw new IllegalStateException("시도 횟수를 초과했습니다.");
        }

        String hash = (String) map.get("hash");

        // 시도횟수 먼저 증가(원자성 보강)
        Long after = redis.opsForHash().increment(key, "attempts", 1L);

        boolean ok = encoder.matches(codePlain, hash);
        if (!ok) {
            if (after != null && after >= maxAttempts) {
                redis.delete(key); // 초과 시 즉시 폐기
            }
            throw new IllegalArgumentException("인증코드가 일치하지 않습니다.");
        }

        // 성공: 재사용 방지
        redis.delete(key);

        // ✅ 여기서 가입/로그인/토큰 발급 등 후속 도메인 처리
        // ex) user.setPhoneVerifiedAt(now) ...
    }

    private void ensureDailyLimit(String phone) {
        String k = cntKey(phone);
        Long c = redis.opsForValue().increment(k);
        if (c != null && c == 1L) {
            redis.expire(k, Duration.ofDays(1));
        }
        if (c != null && c > dailyLimit) {
            throw new IllegalStateException("일일 요청 한도를 초과했습니다.");
        }
    }

    private String generateNumeric(int length) {
        ThreadLocalRandom r = ThreadLocalRandom.current();
        StringBuilder sb = new StringBuilder(length);
        for (int i=0; i<length; i++) sb.append(r.nextInt(10));
        return sb.toString();
    }
}
