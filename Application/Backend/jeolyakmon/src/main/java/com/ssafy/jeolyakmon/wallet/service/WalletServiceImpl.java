package com.ssafy.jeolyakmon.wallet.service;

import com.ssafy.jeolyakmon.common.repository.UserRepository;
import com.ssafy.jeolyakmon.entity.User; // User 엔티티 import
import com.ssafy.jeolyakmon.entity.Wallet;
import com.ssafy.jeolyakmon.wallet.dto.*;
import com.ssafy.jeolyakmon.wallet.repository.WalletRepository;
import jakarta.persistence.EntityManager;
import lombok.RequiredArgsConstructor;
import org.springframework.stereotype.Service;
import org.springframework.transaction.annotation.Transactional;

import java.time.Instant;

@Service
@RequiredArgsConstructor
public class WalletServiceImpl implements WalletService {

    private final WalletRepository walletRepository;
    private final UserRepository userRepository; // User 조회를 위해 주입
    private final EntityManager em;
    @Override
    @Transactional
    public WalletResponseDTO createWallet(WalletCreateRequestDTO requestDTO) {
        Long userId = requestDTO.getUserId();

        // 1. 이미 지갑이 있는지 먼저 확인
        if (walletRepository.existsById(userId)) {
            throw new IllegalStateException("이미 해당 유저의 지갑이 존재합니다. ID: " + userId);
        }

        // 2. User 엔티티 조회 (연관관계 설정을 위해 필요)
        User user = userRepository.findById(userId)
                .orElseThrow(() -> new IllegalArgumentException("지갑을 생성할 유저를 찾을 수 없습니다. ID: " + userId));

        // 3. 새 Wallet 객체 생성 및 값 설정
        Wallet newWallet = new Wallet();
        newWallet.setId(userId);       // 직접 ID 할당
        newWallet.setUsers(user);      // 연관된 User 설정
        newWallet.setGameCash(0L);     // 초기 재화 설정
        newWallet.setCrystal(0L);
        newWallet.setUpdatedAt(Instant.now());

        // 4. 저장
        em.persist(newWallet);

        return WalletResponseDTO.fromEntity(newWallet);
    }

    @Override
    @Transactional(readOnly = true)
    public WalletResponseDTO getWallet(Long userId) {
        Wallet wallet = walletRepository.findById(userId)
                .orElseThrow(() -> new IllegalArgumentException("해당 유저의 지갑을 찾을 수 없습니다. ID: " + userId));
        return WalletResponseDTO.fromEntity(wallet);
    }

    @Override
    @Transactional
    public WalletResponseDTO updateWallet(Long userId, WalletUpdateRequestDTO requestDTO) {
        Wallet wallet = walletRepository.findById(userId)
                .orElseThrow(() -> new IllegalArgumentException("해당 유저의 지갑을 찾을 수 없습니다. ID: " + userId));

        if (requestDTO.getGameCash() != null) {
            wallet.setGameCash(requestDTO.getGameCash());
        }
        if (requestDTO.getCrystal() != null) {
            wallet.setCrystal(requestDTO.getCrystal());
        }
        wallet.setUpdatedAt(Instant.now());

        return WalletResponseDTO.fromEntity(wallet);
    }

    @Override
    @Transactional
    public void deleteWallet(Long userId) {
        if (!walletRepository.existsById(userId)) {
            throw new IllegalArgumentException("삭제할 지갑을 찾을 수 없습니다. ID: " + userId);
        }
        walletRepository.deleteById(userId);
    }


    // ======== GameCash 관련 메서드 ========
    @Override
    @Transactional(readOnly = true)
    public WalletAssetDTO getGameCash(Long userId) {
        Wallet wallet = findWalletById(userId);
        return new WalletAssetDTO(wallet.getGameCash());
    }

    @Override
    @Transactional
    public WalletAssetDTO updateGameCash(Long userId, WalletAssetDTO requestDTO) {
        Wallet wallet = findWalletById(userId);
        wallet.setGameCash(requestDTO.getAmount());
        wallet.setUpdatedAt(Instant.now());
        // 더티 체킹으로 자동 업데이트
        return new WalletAssetDTO(wallet.getGameCash());
    }

    // ======== Crystal 관련 메서드 ========
    @Override
    @Transactional(readOnly = true)
    public WalletAssetDTO getCrystal(Long userId) {
        Wallet wallet = findWalletById(userId);
        return new WalletAssetDTO(wallet.getCrystal());
    }

    @Override
    @Transactional
    public WalletAssetDTO updateCrystal(Long userId, WalletAssetDTO requestDTO) {
        Wallet wallet = findWalletById(userId);
        wallet.setCrystal(requestDTO.getAmount());
        wallet.setUpdatedAt(Instant.now());
        // 더티 체킹으로 자동 업데이트
        return new WalletAssetDTO(wallet.getCrystal());
    }

    // 중복 코드를 줄이기 위한 private 헬퍼 메서드
    private Wallet findWalletById(Long userId) {
        return walletRepository.findById(userId)
                .orElseThrow(() -> new IllegalArgumentException("해당 유저의 지갑을 찾을 수 없습니다. ID: " + userId));
    }

    // ======== 재화 증감 로직 ========
    @Override
    @Transactional
    public WalletResponseDTO increaseGameCash(Long userId, WalletAssetUpdateDTO requestDTO) {
        Wallet wallet = findWalletById(userId);
        wallet.increaseGameCash(requestDTO.getAmount());
        wallet.setUpdatedAt(Instant.now());
        return WalletResponseDTO.fromEntity(wallet);
    }

    @Override
    @Transactional
    public WalletResponseDTO decreaseGameCash(Long userId, WalletAssetUpdateDTO requestDTO) {
        Wallet wallet = findWalletById(userId);
        wallet.decreaseCash(requestDTO.getAmount());
        wallet.setUpdatedAt(Instant.now());
        return WalletResponseDTO.fromEntity(wallet);
    }

    @Override
    @Transactional
    public WalletResponseDTO increaseCrystal(Long userId, WalletAssetUpdateDTO requestDTO) {
        Wallet wallet = findWalletById(userId);
        wallet.increaseCrystal(requestDTO.getAmount());
        wallet.setUpdatedAt(Instant.now());
        return WalletResponseDTO.fromEntity(wallet);
    }

    @Override
    @Transactional
    public WalletResponseDTO decreaseCrystal(Long userId, WalletAssetUpdateDTO requestDTO) {
        Wallet wallet = findWalletById(userId);
        wallet.decreaseCrystal(requestDTO.getAmount());
        wallet.setUpdatedAt(Instant.now());
        return WalletResponseDTO.fromEntity(wallet);
    }
}
