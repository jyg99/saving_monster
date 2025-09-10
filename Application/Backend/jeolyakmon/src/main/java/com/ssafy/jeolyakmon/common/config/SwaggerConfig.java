package com.ssafy.jeolyakmon.common.config;
import io.swagger.v3.oas.models.Components;
import io.swagger.v3.oas.models.OpenAPI;
import io.swagger.v3.oas.models.info.Info;
import org.springframework.context.annotation.Bean;
import org.springframework.context.annotation.Configuration;

@Configuration
public class SwaggerConfig {

    @Bean
    public OpenAPI openAPI() {
        // API 문서의 제목, 버전, 설명 등을 설정합니다.
        Info info = new Info()
                .title("절약몬 API 문서")
                .version("v1.0.0")
                .description("절약몬 api 명세서");

        return new OpenAPI()
                .components(new Components())
                .info(info);
    }
}
