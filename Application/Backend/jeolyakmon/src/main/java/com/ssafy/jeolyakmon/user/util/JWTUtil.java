package com.ssafy.jeolyakmon.user.util;


import com.ssafy.jeolyakmon.entity.User;
import io.jsonwebtoken.Claims;
import io.jsonwebtoken.Jwts;
import org.springframework.beans.factory.annotation.Value;
import org.springframework.stereotype.Component;

import javax.crypto.SecretKey;
import java.util.Date;
import java.util.Map;

@Component
public class JWTUtil {


    private final SecretKey key;


    public JWTUtil() {
        key = Jwts.SIG.HS256.key().build(); // secret key
    }

    @Value("${spring.app.jwt.access-expmin}")
    private long accessExpMin;


    @Value("${spring.app.jwt.refresh-expmin}")
    private long refreshExpMin;


    public String createAccessToken(User user) {

        return create("accessToken", accessExpMin,
                Map.of("publicId", user.getPublicId()));
    }


    public String createRefreshToken(User user) {
        return create("refreshToken", refreshExpMin, Map.of("publicId", user.getPublicId()));
    }


    public String create(String subject, long expireMin, Map<String, Object> claims) {

        Date expireDate = new Date(System.currentTimeMillis() + 1000 * 60 * expireMin);

        String token = Jwts.builder().subject(subject).claims(claims).expiration(expireDate).signWith(key).compact();
        return token;

    }


    public Claims getClaims(String jwt) {
        var parser = Jwts.parser().verifyWith(key).build();
        var jws = parser.parseSignedClaims(jwt);
        return jws.getPayload();
    }


    public long getExpiration(String jwt) {
        Claims claims = getClaims(jwt);
        return claims.getExpiration().getTime() - System.currentTimeMillis();
    }


    public String getPublicIdFromToken(String jwt) {
        Claims claims = getClaims(jwt);
        return (String) claims.get("publicId");
    }


}