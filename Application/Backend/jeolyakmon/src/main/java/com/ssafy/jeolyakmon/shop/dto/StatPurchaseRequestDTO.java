package com.ssafy.jeolyakmon.shop.dto;

import lombok.Getter;
import lombok.Setter;

@Getter
@Setter
public class StatPurchaseRequestDTO {
    private String publicId;
    private Long userId;
    private Long petId;
    private Long statItemId;
    private int qty = 1; // 수량 필드, 기본값은 1로 설정
}
