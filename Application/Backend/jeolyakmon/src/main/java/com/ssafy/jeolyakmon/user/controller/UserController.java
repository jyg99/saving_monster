package com.ssafy.jeolyakmon.user.controller;

import com.ssafy.jeolyakmon.entity.User;
import com.ssafy.jeolyakmon.user.dto.ApiResponse;
import com.ssafy.jeolyakmon.user.dto.SignUpRequest;
import com.ssafy.jeolyakmon.user.dto.SignUpResponse;
import com.ssafy.jeolyakmon.user.service.UserService;
import lombok.RequiredArgsConstructor;
import org.springframework.http.HttpStatus;
import org.springframework.http.ResponseEntity;
import org.springframework.web.bind.annotation.*;
@RestController
@RequiredArgsConstructor
@RequestMapping("/api/users")
public class UserController {

    private final UserService userService;


    @PostMapping
    public ResponseEntity<ApiResponse<SignUpResponse>> signup(@RequestBody SignUpRequest req) {

        User saved = userService.signUp(req);
        SignUpResponse body = new SignUpResponse(saved.getPublicId());
        return ResponseEntity.status(HttpStatus.CREATED).body(ApiResponse.success(body));
    }


}
