package com.ssafy.jeolyakmon.bankaccount.service;

import com.ssafy.jeolyakmon.common.repository.UserRepository;
import com.ssafy.jeolyakmon.entity.User;
import org.springframework.transaction.annotation.Transactional;
import lombok.RequiredArgsConstructor;
import org.springframework.stereotype.Service;

@Service
@RequiredArgsConstructor
@Transactional(readOnly = true)
public class BankQueryService {

    private final UserRepository userRepository;

    public String getUserPublicKey(String publicId){
        return userRepository.findUserKeyByPublicId(publicId)
                .orElseThrow(() -> new IllegalArgumentException(
                        "사용자를 찾을 수 없습니다. public_id=" + publicId));
    }

    public User getById(String publicId) {
        return userRepository.findByPublicId(publicId)
                .orElseThrow(() -> new IllegalArgumentException("사용자를 찾을 수 없습니다. id=" + publicId));
    }

}