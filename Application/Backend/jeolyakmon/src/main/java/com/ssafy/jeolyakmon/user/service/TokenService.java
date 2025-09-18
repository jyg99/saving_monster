package com.ssafy.jeolyakmon.user.service;

import com.auth0.jwt.JWT;
import com.auth0.jwt.algorithms.Algorithm;
import com.auth0.jwt.interfaces.DecodedJWT;
import com.ssafy.jeolyakmon.secutity.config.JwtProps;
import lombok.RequiredArgsConstructor;
import org.springframework.boot.context.properties.EnableConfigurationProperties;
import org.springframework.data.redis.core.StringRedisTemplate;
import org.springframework.data.redis.core.script.DefaultRedisScript;
import org.springframework.stereotype.Service;

import java.time.Clock;
import java.time.Instant;
import java.util.Date;
import java.util.List;
import java.util.UUID;
import java.util.concurrent.TimeUnit;

@Service
@RequiredArgsConstructor
@EnableConfigurationProperties(JwtProps.class)
public class TokenService {

    private final Algorithm alg;                // 싱글톤 재사용
    private final JwtProps props;               // 타입 세이프 설정
    private final Clock clock;                  // 테스트 용이
    private final StringRedisTemplate redis;    // 분산·재시작에도 안전

    // jti 소비(존재하면 삭제, 없으면 0) — 재사용 방지 원자화
    private static final DefaultRedisScript<Long> CONSUME_JTI_SCRIPT =
            new DefaultRedisScript<>("local v=redis.call('GET', KEYS[1]); " +
                    "if v then redis.call('DEL', KEYS[1]); return 1 else return 0 end", Long.class);

    private long accessTtlSec()  { return props.getAccessExpmin()  * 60L; }
    private long refreshTtlSec() { return props.getRefreshExpmin() * 60L; }

    private String rfKey(String jti) { return "rf:" + jti; }

    /** 액세스 토큰 발급 */
    public String issueAccess(String publicId, String deviceId, Instant authTime) {
        Instant now = Instant.now(clock);
        return JWT.create()
                .withIssuer(props.getIssuer())
                .withSubject(String.valueOf(publicId))
                .withClaim("did", deviceId)
                .withClaim("amr", "pin")
                .withClaim("auth_time", authTime.getEpochSecond())
                .withIssuedAt(Date.from(now))
                .withExpiresAt(Date.from(now.plusSeconds(accessTtlSec())))
                .sign(alg);
    }

    /** 리프레시 토큰 발급(+화이트리스트 등록). familyId는 디바이스 고정 ID로 재사용 권장 */
    public String issueRefresh(String publicId, String deviceId, String familyId) {
        Instant now = Instant.now(clock);
        String jti = UUID.randomUUID().toString();

        String token = JWT.create()
                .withIssuer(props.getIssuer())
                .withSubject(String.valueOf(publicId))
                .withClaim("did", deviceId)
                .withClaim("rf_fam", familyId)
                .withJWTId(jti)
                .withIssuedAt(Date.from(now))
                .withExpiresAt(Date.from(now.plusSeconds(refreshTtlSec())))
                .sign(alg);

        // jti 화이트리스트 등록 (TTL = refresh 만료)
        redis.opsForValue().set(rfKey(jti), "1", refreshTtlSec(), TimeUnit.SECONDS);
        return token;
    }

    /** 액세스 검증 (필터에서 사용) */
    public DecodedJWT verifyAccess(String accessToken) {
        return JWT.require(alg).withIssuer(props.getIssuer()).build().verify(accessToken);
    }

    /** 리프레시 검증+회전: 토큰 검증 → jti 원자적 소비 → 새 토큰 쌍 발급 */
    public Pair rotateRefresh(String refreshToken) {
        DecodedJWT dec = JWT.require(alg).withIssuer(props.getIssuer()).build().verify(refreshToken);

        String jti = dec.getId();
        if (jti == null) throw new IllegalStateException("REFRESH_NO_JTI");

        // Lua로 원자적 check-and-delete
        Long consumed = redis.execute(CONSUME_JTI_SCRIPT, List.of(rfKey(jti)));
        if (consumed == null || consumed != 1L) {
            throw new IllegalStateException("REFRESH_EXPIRED_OR_REUSED");
        }

        String publicId   = dec.getSubject();
        String device = dec.getClaim("did").asString();
        String fam    = dec.getClaim("rf_fam").asString();

        String access  = issueAccess(publicId, device, Instant.now(clock));
        String refresh = issueRefresh(publicId, device, fam);
        return new Pair(access, refresh);
    }

    /** (옵션) 강제 로그아웃: 특정 jti 무효화 */
    public void revokeRefreshJti(String jti) {
        redis.delete(rfKey(jti));
    }

    public record Pair(String accessToken, String refreshToken) {}
}
