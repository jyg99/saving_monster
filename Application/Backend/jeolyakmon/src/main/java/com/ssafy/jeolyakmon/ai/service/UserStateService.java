package com.ssafy.jeolyakmon.ai.service;

import com.ssafy.jeolyakmon.ai.dto.UserStateResponse;
import com.ssafy.jeolyakmon.secutity.filter.JWTVerificationFilter.JwtPrincipal;
import org.springframework.security.core.userdetails.UserDetails;


public interface UserStateService {


    public UserStateResponse getState(UserDetails userDetails);
}
