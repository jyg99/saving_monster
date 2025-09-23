package com.ssafy.jeolyakmon.user.controller;


import com.ssafy.jeolyakmon.user.dto.LoginDtos.*;
import com.ssafy.jeolyakmon.user.service.PublicKeyAuthService;
import com.ssafy.jeolyakmon.user.service.TokenService;
import jakarta.validation.Valid;
import jakarta.validation.constraints.NotNull;
import lombok.Data;
import lombok.RequiredArgsConstructor;
import org.springframework.http.ResponseEntity;
import org.springframework.web.bind.annotation.*;

import java.time.Instant;

@RestController
@RequiredArgsConstructor
@RequestMapping("/api/auth")
public class PublicKeyAuthController {

    private final PublicKeyAuthService svc;
    private final TokenService tokenService;



    @PostMapping("/enroll")
    public ResponseEntity<TokenService.Pair> enroll(@Valid @RequestBody EnrollRequest req) {
        svc.enroll(req);

        Instant authTime = Instant.now();
        String access  = tokenService.issueAccess(req.getPublicId(), req.getDeviceId(), authTime);
        String refresh = tokenService.issueRefresh(req.getPublicId(), req.getDeviceId(),
                "fam-" + req.getPublicId() + "-" + req.getDeviceId());
        return ResponseEntity.ok(new TokenService.Pair(access, refresh));

    }

    @PostMapping("/login/start")
    public ResponseEntity<LoginStartResponse> start(@Valid @RequestBody LoginStartRequest req) {
        return ResponseEntity.ok(svc.loginStart(req));
    }

    @PostMapping("/login/finish")
    public ResponseEntity<TokenService.Pair> finish(@Valid @RequestBody LoginFinishRequest req) {
        svc.loginFinish(req);

        Instant authTime = Instant.now();
        String access  = tokenService.issueAccess(req.getPublicId(), req.getDeviceId(), authTime);
        String refresh = tokenService.issueRefresh(req.getPublicId(), req.getDeviceId(),
                "fam-" + req.getPublicId() + "-" + req.getDeviceId());
        return ResponseEntity.ok(new TokenService.Pair(access, refresh));

    }

    @PostMapping("/refresh")
    public ResponseEntity<TokenService.Pair> refresh(@RequestBody RefreshReq req) {
        return ResponseEntity.ok(tokenService.rotateRefresh(req.getRefreshToken()));
    }


    @Data public static class RefreshReq { @NotNull String refreshToken; }
}