package com.ssafy.jeolyakmon.user.config;

import com.auth0.jwt.algorithms.Algorithm;
import org.springframework.beans.factory.annotation.Value;
import org.springframework.boot.context.properties.EnableConfigurationProperties;
import org.springframework.context.annotation.Bean;
import org.springframework.context.annotation.Configuration;

import java.time.Clock;
import java.util.Base64;

@Configuration
@EnableConfigurationProperties(JwtProps.class)
public class JwtConfig {

    @Bean
    Algorithm jwtAlgorithm(JwtProps props) {
        byte[] key = Base64.getDecoder().decode(props.getHmac().getSecretB64());
        if (key.length < 32) throw new IllegalStateException("JWT HMAC key must be >= 32 bytes");
        return Algorithm.HMAC256(key);
    }

    @Bean Clock systemClock() { return Clock.systemUTC(); }
}