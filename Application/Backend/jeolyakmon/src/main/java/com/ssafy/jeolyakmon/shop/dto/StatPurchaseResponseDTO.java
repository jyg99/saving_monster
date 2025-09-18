package com.ssafy.jeolyakmon.shop.dto;

import lombok.AllArgsConstructor;
import lombok.Getter;
import lombok.NoArgsConstructor;
import lombok.Setter;

// StatPurchaseResponseDto.java
// 응답으로 보낼 데이터
@Getter
@Setter
@AllArgsConstructor
@NoArgsConstructor
public class StatPurchaseResponseDTO {
    private Long purchaseId;
    private String publicId;
    private Long appliedPetId;
    private PurchasedItemInfo purchasedItem;
    private Long remainingCash; // 남은 재화



    // 내부 클래스로 구매 아이템 정보 표현
    @AllArgsConstructor
    @NoArgsConstructor
    @Getter
    @Setter
    public static class PurchasedItemInfo {
        private Long id;
        private String statType;
        private Integer value;
        // Getter, Setter, 생성자 등
    }
}
