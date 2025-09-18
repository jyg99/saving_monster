package com.ssafy.jeolyakmon.user.config;


import com.ssafy.jeolyakmon.user.util.CryptoUtil;
import org.springframework.beans.factory.annotation.Value;
import org.springframework.context.annotation.Bean;
import org.springframework.context.annotation.Configuration;

import javax.crypto.SecretKey;
import javax.crypto.spec.SecretKeySpec;
import java.util.Base64;

@Configuration
public class CryptoConfig {

    @Bean
    public SecretKey secretKey(@Value("${spring.crypto.key.base64}") String base64Key) {
        return new SecretKeySpec(Base64.getDecoder().decode(base64Key), "AES");
    }

    @Bean
    public CryptoUtil cryptoUtil(SecretKey secretKey) {
        return new CryptoUtil(secretKey);
    }
}