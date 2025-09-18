package com.ssafy.jeolyakmon.common.config;

import org.springframework.boot.context.properties.ConfigurationProperties;
import org.springframework.boot.context.properties.EnableConfigurationProperties;
import org.springframework.context.annotation.*;
import org.springframework.http.MediaType;
import org.springframework.web.reactive.function.client.WebClient;

@Configuration
@EnableConfigurationProperties(AiProps.class)
public class AiClientConfig {

    @Bean
    public WebClient aiWebClient(AiProps p) {
        return WebClient.builder()
                .baseUrl(p.baseUrl())
                .defaultHeader("Content-Type", MediaType.APPLICATION_JSON_VALUE)
                .build();
    }
}

@ConfigurationProperties(prefix = "ai")
record AiProps(String baseUrl, Integer timeoutSeconds) {}
