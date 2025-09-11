package com.ssafy.jeolyakmon.shop.service;

import com.ssafy.jeolyakmon.entity.User;
import com.ssafy.jeolyakmon.pet.dto.StatsUpdateRequestDTO;
import com.ssafy.jeolyakmon.pet.repository.UserRepository;
import com.ssafy.jeolyakmon.pet.service.PetStatsService;
import com.ssafy.jeolyakmon.shop.dto.StatPurchaseRequestDTO;
import com.ssafy.jeolyakmon.shop.dto.StatPurchaseResponseDTO;
import com.ssafy.jeolyakmon.shop.repository.PurchaseRepository;
import com.ssafy.jeolyakmon.shop.repository.StatShopItemRepository;
import com.ssafy.jeolyakmon.entity.Purchase;
import com.ssafy.jeolyakmon.entity.StatShopItem;
import com.ssafy.jeolyakmon.entity.Wallet;
import com.ssafy.jeolyakmon.wallet.repository.WalletRepository;
import lombok.RequiredArgsConstructor;
import org.springframework.stereotype.Service;
import org.springframework.transaction.annotation.Transactional;

import java.time.Instant;

@Service
@RequiredArgsConstructor // final 필드에 대한 생성자 자동 생성
public class StatShopServiceImpl implements StatShopService {

    private final WalletRepository walletRepository;
    private final StatShopItemRepository statShopItemRepository;
    private final PurchaseRepository purchaseRepository;
    private final PetStatsService petStatsService;
    private final UserRepository userRepository; // User 조회를 위해 주입

    @Override
    @Transactional
    public StatPurchaseResponseDTO purchaseStat(StatPurchaseRequestDTO requestDTO) {
        int qty = requestDTO.getQty();
        if (qty <= 0) {
            throw new IllegalArgumentException("수량은 1 이상이어야 합니다.");
        }

        // 1. 구매할 스탯 아이템 정보 조회
        StatShopItem item = statShopItemRepository.findById(requestDTO.getStatItemId())
                .orElseThrow(() -> new IllegalArgumentException("존재하지 않는 상품입니다."));

        // 2. 유저 정보 조회 (지갑 및 구매 기록에 사용)
        User user = userRepository.findById(requestDTO.getUserId())
                .orElseThrow(() -> new IllegalArgumentException("존재하지 않는 유저입니다."));

        Wallet wallet = walletRepository.findById(user.getId())
                .orElseThrow(() -> new IllegalArgumentException("유저의 지갑 정보를 찾을 수 없습니다."));

        // 3. 재화 확인 (총 가격 계산)
        long totalPrice = item.getPriceCash() * qty;
        if (wallet.getGameCash() < totalPrice) {
            throw new RuntimeException("재화가 부족합니다.");
        }

        // 4. 재화 차감
        wallet.decreaseCash(totalPrice);

        // 5. 구매 기록 생성 (수정된 Purchase 엔티티 사용)
        Purchase purchase = new Purchase(user, item.getId(), qty);
        Purchase savedPurchase = purchaseRepository.save(purchase);

        // 6. 펫 스탯 업데이트 로직 호출 (총 스탯 증가량 계산)
        StatsUpdateRequestDTO statsUpdateRequest = new StatsUpdateRequestDTO();
        String statType = item.getStatType().toUpperCase();
        int totalStatValue = item.getValue() * qty; // 수량을 곱해 총 스탯 증가량 계산

        switch (statType) {
            case "HP": statsUpdateRequest.setHp(totalStatValue); break;
            case "ATK": statsUpdateRequest.setAtk(totalStatValue); break;
            case "DEF": statsUpdateRequest.setDef(totalStatValue); break;
            case "SPD": statsUpdateRequest.setSpd(totalStatValue); break;
            case "CRIT": statsUpdateRequest.setCrit(totalStatValue); break;
            default: throw new IllegalArgumentException("알 수 없는 스탯 타입입니다: " + item.getStatType());
        }

        petStatsService.updatePetStats(requestDTO.getUserId(), requestDTO.getPetId(), statsUpdateRequest);

        // 7. 결과 DTO 생성 및 반환
        return createResponseDTO(savedPurchase, requestDTO, item, wallet);
    }

    /**
     * 응답 DTO를 생성하는 헬퍼 메서드
     */
    private StatPurchaseResponseDTO createResponseDTO(Purchase purchase, StatPurchaseRequestDTO request, StatShopItem item, Wallet wallet) {
        StatPurchaseResponseDTO.PurchasedItemInfo itemInfo = new StatPurchaseResponseDTO.PurchasedItemInfo(
                item.getId(),
                item.getStatType(),
                item.getValue()
        );

        return new StatPurchaseResponseDTO(
                purchase.getId(),
                request.getUserId(),
                request.getPetId(),
                itemInfo,
                wallet.getGameCash()
        );
    }
}
