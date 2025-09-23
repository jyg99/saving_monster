package com.ssafy.jeolyakmon.shop.dto;

import com.ssafy.jeolyakmon.entity.GifticonProduct;
import com.ssafy.jeolyakmon.entity.GifticonProvider;
import lombok.AccessLevel;
import lombok.AllArgsConstructor;
import lombok.Builder;
import lombok.Getter;
import lombok.NoArgsConstructor;
import lombok.Setter;

import java.time.Instant;
import java.time.LocalDateTime;

@Getter
@Setter
@Builder
public class GifticonProductCreateDTO {

    private String name;
    private Long priceCrystal;
    private String imageUrl;
    private Integer stock; // 초기 재고
    private Long providerId; // 어떤 제공업체의 상품인지 ID로 받음
    private String sku; // 상품 고유 식별 코드
    private Long faceValueMinor; // 상품권 액면가
    private Boolean active;

    /**
     * DTO와 Provider 엔티티를 사용하여 GifticonProduct 엔티티를 생성합니다.
     * @param provider 이 상품에 연결될 GifticonProvider 엔티티
     * @return 생성된 GifticonProduct 엔티티 객체
     */
    public GifticonProduct toEntity(GifticonProvider provider) {
        return GifticonProduct.builder()
                .name(this.name)
                .priceCrystal(this.priceCrystal)
                .imageUrl(this.imageUrl)
                .provider(provider) // 연관관계 설정
                .sku(this.sku)
                .faceValueMinor(this.faceValueMinor)
                .active(this.active)
                .createdAt(LocalDateTime.now())
                .build();
    }
}
