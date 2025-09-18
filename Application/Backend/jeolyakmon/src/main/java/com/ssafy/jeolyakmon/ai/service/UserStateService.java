package com.ssafy.jeolyakmon.ai.service;

import com.ssafy.jeolyakmon.ai.dto.UserStateResponse;
import org.springframework.security.core.userdetails.UserDetails;


public interface UserStateService {

    
    public UserStateResponse getState(UserDetails userDetails);
    public UserStateResponse getStatetest(String publicId);
}
