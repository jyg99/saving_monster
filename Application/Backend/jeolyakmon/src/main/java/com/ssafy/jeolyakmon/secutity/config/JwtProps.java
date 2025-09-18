package com.ssafy.jeolyakmon.secutity.config;

import lombok.*;
import org.springframework.boot.context.properties.ConfigurationProperties;

@Getter
@Setter
@ConfigurationProperties(prefix = "spring.app.jwt")
public class JwtProps {
    private String issuer;
    private int accessExpmin;
    private int refreshExpmin;
    private final Hmac hmac = new Hmac();
    @Getter @Setter public static class Hmac { private String secretB64; }
}