package com.ssafy.jeolyakmon.ai.controller;

import com.ssafy.jeolyakmon.ai.dto.UserStateResponse;
import com.ssafy.jeolyakmon.ai.service.UserStateService;
import lombok.RequiredArgsConstructor;
import org.springframework.http.MediaType;
import org.springframework.http.ResponseEntity;
import org.springframework.security.core.annotation.AuthenticationPrincipal;
import org.springframework.security.core.userdetails.UserDetails;
import org.springframework.web.bind.annotation.GetMapping;
import org.springframework.web.bind.annotation.RequestMapping;
import org.springframework.web.bind.annotation.RestController;

@RestController
@RequestMapping("/api/ai/users")
@RequiredArgsConstructor
public class UserStateController {

    private final UserStateService userStateService;

    @GetMapping(value = "/{userId}/state")
    public ResponseEntity<UserStateResponse> getState(@AuthenticationPrincipal UserDetails userDetails) {
        UserStateResponse response = userStateService.getState(userDetails);
        return ResponseEntity.ok(response);
    }

    @GetMapping(value = "/state/test")
    public ResponseEntity<UserStateResponse> getStateT(@AuthenticationPrincipal UserDetails userDetails) {
        UserStateResponse response = userStateService.getStatetest("test");
        return ResponseEntity.ok(response);
    }
}
