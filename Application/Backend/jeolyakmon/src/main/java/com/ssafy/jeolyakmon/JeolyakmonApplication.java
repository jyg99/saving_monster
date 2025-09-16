package com.ssafy.jeolyakmon;

import org.springframework.boot.SpringApplication;
import org.springframework.boot.autoconfigure.SpringBootApplication;
import org.springframework.data.jpa.repository.config.EnableJpaAuditing;

@EnableJpaAuditing
@SpringBootApplication
public class JeolyakmonApplication {

    public static void main(String[] args) {
        SpringApplication.run(JeolyakmonApplication.class, args);
    }

}
