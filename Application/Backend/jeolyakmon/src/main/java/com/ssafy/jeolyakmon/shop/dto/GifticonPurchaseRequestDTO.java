package com.ssafy.jeolyakmon.shop.dto;
import lombok.Getter;
import lombok.Setter;

@Getter
@Setter
public class GifticonPurchaseRequestDTO {

    private String publicId;
    private Long productId;
    private int quantity ; // 기본 구매 수량은 1로 설정

}
