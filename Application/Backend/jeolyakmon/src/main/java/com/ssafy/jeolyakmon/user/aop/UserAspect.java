package com.ssafy.jeolyakmon.user.aop;

import org.aspectj.lang.annotation.Aspect;
import org.aspectj.lang.annotation.Before;
//import org.springframework.security.crypto.password.PasswordEncoder;
import org.springframework.stereotype.Component;

import lombok.RequiredArgsConstructor;

@Aspect
@Component
@RequiredArgsConstructor
public class UserAspect {
    /**
     * 비밀번호 암호화를 위한 Spring Security의 PasswordEncoder입니다.
     */
//    private final PasswordEncoder pe;


}
