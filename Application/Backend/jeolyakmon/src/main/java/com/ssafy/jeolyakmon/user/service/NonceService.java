package com.ssafy.jeolyakmon.user.service;

import lombok.RequiredArgsConstructor;
import org.springframework.data.redis.core.StringRedisTemplate;
import org.springframework.stereotype.Service;

import java.security.SecureRandom;
import java.util.Base64;
import java.util.concurrent.TimeUnit;

@Service
@RequiredArgsConstructor
public class NonceService {

    private final StringRedisTemplate redis;
    private final SecureRandom random = new SecureRandom();

    public String issueNonce(Long userId, String deviceId, long ttlSeconds) {
        byte[] buf = new byte[32];
        random.nextBytes(buf);
        String base64 = Base64.getEncoder().encodeToString(buf);
        String key = key(userId, deviceId, base64);
        redis.opsForValue().set(key, "1", ttlSeconds, TimeUnit.SECONDS);
        return base64;
    }

    public byte[] consumeNonce(Long userId, String deviceId, String base64) {
        String key = key(userId, deviceId, base64);
        Boolean existed = redis.delete(key); // 원자적 삭제(재사용 방지)
        if (Boolean.TRUE.equals(existed)) {
            return Base64.getDecoder().decode(base64);
        }
        throw new IllegalStateException("NONCE_INVALID_OR_EXPIRED");
    }

    private String key(Long userId, String deviceId, String nonceBase64) {
        return "nonce:%d:%s:%s".formatted(userId, deviceId, nonceBase64);
    }
}
