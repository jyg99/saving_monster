package com.ssafy.jeolyakmon.user.service;

import com.ssafy.jeolyakmon.entity.User;
import com.ssafy.jeolyakmon.entity.UserDevice;
import com.ssafy.jeolyakmon.user.dto.LoginDtos.*;
import com.ssafy.jeolyakmon.user.repository.UserDeviceRepository;
import com.ssafy.jeolyakmon.user.repository.MemberRepository;
import com.ssafy.jeolyakmon.user.util.KeyUtil;
import lombok.RequiredArgsConstructor;
import org.springframework.stereotype.Service;
import org.springframework.transaction.annotation.Transactional;

import java.security.PublicKey;
import java.time.Instant;
import java.time.LocalDateTime;
import java.util.Base64;

@Service
@RequiredArgsConstructor
public class PublicKeyAuthService {

    private final MemberRepository memberRepository;
    private final UserDeviceRepository deviceRepo;
    private final NonceService nonceService;
    private final TokenService tokenService;
    private final SmsGateService smsGate;
    private final KeyUtil keyUtil;

    /** 최초 기기 등록 (본인확인 뒤 호출) */
    @Transactional
    public void enroll(EnrollRequest req) {
        System.out.println(req.getPublicId());

        User user = memberRepository.findByPublicId(req.getPublicId())
                .orElseThrow(() -> new IllegalArgumentException("USER_NOT_FOUND"));
        // 2) ✅ ENROLL 게이트 확인
        if (!smsGate.consumeEnrollOk(user.getPublicId())) {
            throw new IllegalStateException("SMS_REQUIRED_FOR_ENROLL");
        }

        if (!deviceRepo.existsByUserIdAndDeviceId(user.getId(), req.getDeviceId())) {
            var dev = new UserDevice();
            dev.setUser(user);
            dev.setDeviceId(req.getDeviceId());
            // 유효성 검사(파싱) → 실패 시 예외
            PublicKey pk = KeyUtil.parsePublicKeyFlexible(req.getPublicKeyPem());
            dev.setPublicKeyPem(req.getPublicKeyPem());
            deviceRepo.save(dev);
        }
        // 이미 있다면 no-op (혹은 갱신 정책)

    }

    /** 로그인 시작: Nonce 발급(짧은 TTL) */
    @Transactional(readOnly = true)
    public LoginStartResponse loginStart(LoginStartRequest req) {
        User user = memberRepository.findByPublicId(req.getPublicId())
                .orElseThrow(() -> new IllegalArgumentException("USER_NOT_FOUND"));

        var dev = deviceRepo.findByUserIdAndDeviceIdAndRevokedFalse(user.getId(), req.getDeviceId())
                .orElseThrow(() -> new IllegalArgumentException("DEVICE_NOT_REGISTERED"));
        String nonceBase64 = nonceService.issueNonce(dev.getUser().getId(), dev.getDeviceId(), 120);
        return new LoginStartResponse(nonceBase64);
    }

    /** 로그인 완료: 서명 검증 → Access/Refresh(회전) 발급 */
    @Transactional
    public TokenResponse loginFinish(LoginFinishRequest req) {

        User user = memberRepository.findByPublicId(req.getPublicId())
                .orElseThrow(() -> new IllegalArgumentException("USER_NOT_FOUND"));


        var dev = deviceRepo.findByUserIdAndDeviceIdAndRevokedFalse(user.getId(), req.getDeviceId())
                .orElseThrow(() -> new IllegalArgumentException("DEVICE_NOT_REGISTERED"));

        // 1) Nonce 소비(재사용 방지)
        byte[] nonce = nonceService.consumeNonce(dev.getUser().getId(), dev.getDeviceId(), req.getNonceBase64());

        // 2) 공개키 가져와 서명 검증
        PublicKey pk = KeyUtil.parsePublicKeyFlexible(dev.getPublicKeyPem());
        byte[] sigDer = Base64.getDecoder().decode(req.getSignatureBase64());
        boolean ok = KeyUtil.verifySignature(pk, nonce, sigDer);
        if (!ok) throw new IllegalArgumentException("SIGNATURE_INVALID");

        dev.setLastUsedAt(LocalDateTime.now());

        // 3) 토큰 발급 (amr=pin, auth_time=now)
        Instant authTime = Instant.now();
        String access = tokenService.issueAccess(dev.getUser().getPublicId(), dev.getDeviceId(), authTime);

        // 리프레시 회전: familyId는 디바이스별 고정(최초 없으면 생성/저장해두는 방식도 가능)
        String familyId = "fam-" + dev.getUser().getPublicId() + "-" + dev.getDeviceId();
        String refresh = tokenService.issueRefresh(dev.getUser().getPublicId(), dev.getDeviceId(), familyId);

        return new TokenResponse(access, refresh);
    }


}