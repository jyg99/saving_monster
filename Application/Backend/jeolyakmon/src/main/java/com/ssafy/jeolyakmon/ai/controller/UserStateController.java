package com.ssafy.jeolyakmon.ai.controller;

import com.ssafy.jeolyakmon.ai.dto.UserStateResponse;
import com.ssafy.jeolyakmon.ai.service.UserStateService;
import com.ssafy.jeolyakmon.secutity.filter.JWTVerificationFilter;
import lombok.RequiredArgsConstructor;
import org.springframework.http.MediaType;
import org.springframework.http.ResponseEntity;
import org.springframework.security.core.annotation.AuthenticationPrincipal;
import org.springframework.security.core.userdetails.UserDetails;
import org.springframework.web.bind.annotation.GetMapping;
import org.springframework.web.bind.annotation.PathVariable;
import org.springframework.web.bind.annotation.RequestMapping;
import org.springframework.web.bind.annotation.RestController;

@RestController
@RequestMapping("/api/ai/users")
@RequiredArgsConstructor
public class UserStateController {

    private final UserStateService userStateService;

    @GetMapping(value = "/state/{publicId}")
    public ResponseEntity<UserStateResponse> getState(@PathVariable String publicId) {
        UserStateResponse response = userStateService.getState(publicId);
        return ResponseEntity.ok(response);
    }

}
