package com.ssafy.jeolyakmon.user.service;

import com.ssafy.jeolyakmon.entity.User;
import com.ssafy.jeolyakmon.user.dto.SignUpRequest;
import com.ssafy.jeolyakmon.user.repository.MemberRepository;
import com.ssafy.jeolyakmon.user.util.CryptoUtil;
import com.ssafy.jeolyakmon.user.util.PhoneNormalizer;
import lombok.RequiredArgsConstructor;
import org.springframework.dao.DataIntegrityViolationException;
import org.springframework.stereotype.Service;
import org.springframework.transaction.annotation.Transactional;

@Service
@RequiredArgsConstructor
public class UserService {

    private static final int MAX_RETRY = 3;

    private final MemberRepository memberRepository;
    private final CryptoUtil cryptoUtil;
    private final SmsGateService smsGate;
//    private final ExternalService externalService;

    @Transactional
    public User signUp(SignUpRequest req) {
        int attempt = 0;
        while (true) {
            try {
                String phoneNorm = PhoneNormalizer.normalizeBasic(req.getPhone());

                // ✅ SMS 인증 게이트
                if (!smsGate.consumeSignupOk(phoneNorm)) {
                    throw new IllegalStateException("SMS_REQUIRED"); // 403 처리 필터에서 매핑
                }

                User user = new User();
                user.setName(req.getName());
                user.setPhoneEnc(cryptoUtil.encrypt(phoneNorm));
                user.setUserKey("0a7fdf9a-9168-4ae7-a835-241a7f0402e1"); // 현재 싸피 금융망 기준으로 userKey 고정
                // publicId는 @PrePersist에서 자동 생성
                User saved = memberRepository.saveAndFlush(user); // 즉시 flush해서 제약 위반을 여기서 잡음

                // userkey를 회원가입 시 매번 생성하는 function
                // String userKey = externalService.registerMemberAndSaveUserKey(saved);
                // saved.setUserKey(userKey);

                // ✅ 가입 직후 ENROLL 윈도우 부여 (publicId 기준)
                smsGate.grantEnrollWindow(saved.getPublicId());
                return saved; // 성공
            } catch (DataIntegrityViolationException e) {
                // UNIQUE(public_id) 충돌 의심
                if (++attempt >= MAX_RETRY) {
                    throw e; // 충분히 재시도했음. 그대로 던짐
                }
                // 다음 루프로 재시도 → @PrePersist가 새 ULID 생성
            }
        }
    }
}
