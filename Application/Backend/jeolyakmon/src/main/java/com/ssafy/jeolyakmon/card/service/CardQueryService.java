package com.ssafy.jeolyakmon.card.service;


import com.ssafy.jeolyakmon.common.repository.UserRepository;
import com.ssafy.jeolyakmon.entity.User;
import jakarta.persistence.EntityNotFoundException;
import lombok.RequiredArgsConstructor;
import org.springframework.stereotype.Service;
import org.springframework.transaction.annotation.Transactional;

@Service
@RequiredArgsConstructor
@Transactional(readOnly = true)
public class CardQueryService {

    private final UserRepository userRepository;

    public User getById(String publicId) {
        return userRepository.findByPublicId(publicId)
                .orElseThrow(() -> new EntityNotFoundException("User not found: " + publicId));
    }


}
