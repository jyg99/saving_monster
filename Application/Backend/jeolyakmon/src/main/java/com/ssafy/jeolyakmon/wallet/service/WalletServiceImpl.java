package com.ssafy.jeolyakmon.wallet.service;

import com.ssafy.jeolyakmon.common.repository.UserRepository;
import com.ssafy.jeolyakmon.entity.DailySpend;
import com.ssafy.jeolyakmon.entity.User; // User 엔티티 import
import com.ssafy.jeolyakmon.entity.Wallet;
import com.ssafy.jeolyakmon.report.repository.DailySpendRepository;
import com.ssafy.jeolyakmon.wallet.dto.*;
import com.ssafy.jeolyakmon.wallet.repository.WalletRepository;
import jakarta.persistence.EntityManager;
import java.util.List;
import lombok.RequiredArgsConstructor;
import org.springframework.security.core.userdetails.UsernameNotFoundException;
import org.springframework.stereotype.Service;
import org.springframework.transaction.annotation.Transactional;

import java.time.LocalDateTime;

@Service
@RequiredArgsConstructor
public class WalletServiceImpl implements WalletService {

    private final WalletRepository walletRepository;
    private final UserRepository userRepository; // User 조회를 위해 주입
    private final EntityManager em;
    private final DailySpendRepository dailySpendRepository;


    @Override
    @Transactional
    public WalletResponseDTO createWallet(WalletCreateRequestDTO requestDTO) {
        String publicId = requestDTO.getPublicId();

        // 1. 이미 지갑이 있는지 먼저 확인
        if (walletRepository.existsByUsers_PublicId(publicId)) {
            throw new IllegalStateException("이미 해당 유저의 지갑이 존재합니다. UUID: " + publicId);
        }

        // 2. User 엔티티 조회 (연관관계 설정을 위해 필요)
        User user = userRepository.findByPublicId(publicId)
                .orElseThrow(() -> new IllegalArgumentException("지갑을 생성할 유저를 찾을 수 없습니다. UUID: " + publicId));

        // 3. 새 Wallet 객체 생성 및 값 설정
        Wallet newWallet = new Wallet();
        newWallet.setId(user.getId());       // 직접 ID 할당
        newWallet.setUsers(user);      // 연관된 User 설정
        newWallet.setGameCash(100000L);     // 초기 재화 설정
        newWallet.setCrystal(100000L);
        newWallet.setUpdatedAt(LocalDateTime.now());

        // 4. 저장
        em.persist(newWallet);

        return WalletResponseDTO.fromEntity(newWallet);
    }

    @Override
    @Transactional(readOnly = true)
    public WalletResponseDTO getWallet(String publicId) {
        Wallet wallet = walletRepository.findByUsers_PublicId(publicId)
                .orElseThrow(() -> new IllegalArgumentException("해당 유저의 지갑을 찾을 수 없습니다. UUID: " + publicId));
        return WalletResponseDTO.fromEntity(wallet);
    }

    @Override
    @Transactional
    public WalletResponseDTO updateWallet(String publicId, WalletUpdateRequestDTO requestDTO) {
        Wallet wallet = walletRepository.findByUsers_PublicId(publicId)
                .orElseThrow(() -> new IllegalArgumentException("해당 유저의 지갑을 찾을 수 없습니다. UUID: " + publicId));

        if (requestDTO.getGameCash() != null) {
            wallet.setGameCash(requestDTO.getGameCash());
        }
        if (requestDTO.getCrystal() != null) {
            wallet.setCrystal(requestDTO.getCrystal());
        }
        wallet.setUpdatedAt(LocalDateTime.now());

        return WalletResponseDTO.fromEntity(wallet);
    }

    @Override
    @Transactional
    public void deleteWallet(String publicId) {
        if (!walletRepository.existsByUsers_PublicId(publicId)) {
            throw new IllegalArgumentException("삭제할 지갑을 찾을 수 없습니다. UUID: " + publicId);
        }
        walletRepository.deleteByUsers_PublicId(publicId);
    }


    // ======== GameCash 관련 메서드 ========
    @Override
    @Transactional(readOnly = true)
    public WalletAssetDTO getGameCash(String publicId) {
        Wallet wallet = findWalletById(publicId);
        return new WalletAssetDTO(wallet.getGameCash());
    }

    @Override
    @Transactional
    public WalletAssetDTO updateGameCash(String publicId, WalletAssetDTO requestDTO) {
        Wallet wallet = findWalletById(publicId);
        wallet.setGameCash(requestDTO.getAmount());
        wallet.setUpdatedAt(LocalDateTime.now());
        // 더티 체킹으로 자동 업데이트
        return new WalletAssetDTO(wallet.getGameCash());
    }

    // ======== Crystal 관련 메서드 ========
    @Override
    @Transactional(readOnly = true)
    public WalletAssetDTO getCrystal(String publicId) {
        Wallet wallet = findWalletById(publicId);
        return new WalletAssetDTO(wallet.getCrystal());
    }

    @Override
    @Transactional
    public WalletAssetDTO updateCrystal(String publicId, WalletAssetDTO requestDTO) {
        Wallet wallet = findWalletById(publicId);
        wallet.setCrystal(requestDTO.getAmount());
        wallet.setUpdatedAt(LocalDateTime.now());
        // 더티 체킹으로 자동 업데이트
        return new WalletAssetDTO(wallet.getCrystal());
    }

    // 중복 코드를 줄이기 위한 private 헬퍼 메서드
    private Wallet findWalletById(String publicId) {
        return walletRepository.findByUsers_PublicId(publicId)
                .orElseThrow(() -> new IllegalArgumentException("해당 유저의 지갑을 찾을 수 없습니다. UUID: " + publicId));
    }

    // ======== 재화 증감 로직 ========
    @Override
    @Transactional
    public WalletResponseDTO increaseGameCash(String publicId, WalletAssetUpdateDTO requestDTO) {
        Wallet wallet = findWalletById(publicId);
        wallet.increaseGameCash(requestDTO.getAmount());
        wallet.setUpdatedAt(LocalDateTime.now());
        return WalletResponseDTO.fromEntity(wallet);
    }

    @Override
    @Transactional
    public WalletResponseDTO decreaseGameCash(String publicId, WalletAssetUpdateDTO requestDTO) {
        Wallet wallet = findWalletById(publicId);
        wallet.decreaseCash(requestDTO.getAmount());
        wallet.setUpdatedAt(LocalDateTime.now());
        return WalletResponseDTO.fromEntity(wallet);
    }

    @Override
    @Transactional
    public WalletResponseDTO increaseCrystal(String publicId, WalletAssetUpdateDTO requestDTO) {
        Wallet wallet = findWalletById(publicId);
        wallet.increaseCrystal(requestDTO.getAmount());
        wallet.setUpdatedAt(LocalDateTime.now());
        return WalletResponseDTO.fromEntity(wallet);
    }

    @Override
    @Transactional
    public WalletResponseDTO decreaseCrystal(String publicId, WalletAssetUpdateDTO requestDTO) {
        Wallet wallet = findWalletById(publicId);
        wallet.decreaseCrystal(requestDTO.getAmount());
        wallet.setUpdatedAt(LocalDateTime.now());
        return WalletResponseDTO.fromEntity(wallet);
    }


    @Override
    @Transactional(readOnly = true)
    public PendingCashListResponse getPendingList(String publicId) {
        User user = userRepository.findByPublicId(publicId)
                .orElseThrow(() -> new UsernameNotFoundException(publicId));

        List<DailySpend> rows =
                dailySpendRepository.findAllByUser_IdOrderByDateAsc(user.getId());

        List<DailyCashDto> items = rows.stream()
                .map(r -> DailyCashDto.builder()
                        .id(r.getId())
                        .date(r.getDate())
                        .amount(r.getAmount())
                        .received(r.isReceived())
                        .build())
                .toList();

        long total = rows.stream().mapToLong(DailySpend::getAmount).sum();
        return PendingCashListResponse.builder()
                .items(items)
                .totalUnclaimed(total)
                .build();
    }

    @Override
    @Transactional
    public CashClaimResponse claim(String publicId, List<Long> ids) {
        User user = userRepository.findByPublicId(publicId)
                .orElseThrow(() -> new UsernameNotFoundException(publicId));

        Wallet wallet = walletRepository.findByUsers_PublicId(publicId)
                .orElseThrow(() -> new IllegalArgumentException("해당 유저의 지갑을 찾을 수 없습니다. UUID: " + publicId));

        List<DailySpend> targets = (ids == null || ids.isEmpty())
                ? dailySpendRepository.findAllByUser_IdAndReceivedFalseOrderByDateAsc(user.getId())
                : dailySpendRepository.findAllByIdInAndUser_IdAndReceivedFalse(ids, user.getId());

        if (targets.isEmpty()) {
            return CashClaimResponse.builder()
                    .claimed(0L)
                    .newWallet(wallet.getGameCash())
                    .claimedIds(List.of())
                    .build();
        }

        long add = targets.stream().mapToLong(DailySpend::getAmount).sum();

        // Wallet 엔티티 메서드 활용
        wallet.increaseGameCash(add);

        // 수령 처리
        for (DailySpend r : targets) r.setReceived(true);

        dailySpendRepository.saveAll(targets);
        walletRepository.save(wallet);

        List<Long> claimedIds = targets.stream().map(DailySpend::getId).toList();
        return CashClaimResponse.builder()
                .claimed(add)
                .newWallet(wallet.getGameCash())
                .claimedIds(claimedIds)
                .build();
    }

    private long nvl(Long v) { return v == null ? 0L : v; }
}
