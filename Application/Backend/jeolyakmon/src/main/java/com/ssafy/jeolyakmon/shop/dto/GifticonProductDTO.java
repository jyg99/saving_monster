package com.ssafy.jeolyakmon.shop.dto;

import com.ssafy.jeolyakmon.entity.GifticonProduct;
import lombok.Builder;
import lombok.Getter;
import lombok.Setter;

@Getter
@Setter
@Builder // Builder 패턴을 사용하기 위해 추가
public class GifticonProductDTO {

    private Long id;
    private String name;
    private Long priceCrystal;
    private String imageUrl;
    private int stock; // 동적으로 계산된 재고 수량
    private ProviderDTO provider;

    /**
     * GifticonProduct 엔티티와 동적으로 계산된 재고 수량을 바탕으로 DTO를 생성합니다.
     *
     * @param entity 변환할 GifticonProduct 엔티티
     * @param stock  외부에서 계산된 현재 구매 가능한 재고 수량
     * @return 생성된 GifticonProductDTO 객체
     */
    public static GifticonProductDTO fromEntity(GifticonProduct entity, int stock) {
        if (entity == null) {
            return null;
        }

        // Builder 패턴을 사용하여 객체를 생성하면 가독성과 안정성이 향상됩니다.
        return GifticonProductDTO.builder()
                .id(entity.getId())
                .name(entity.getName())
                .priceCrystal(entity.getPriceCrystal())
                .imageUrl(entity.getImageUrl())
                .stock(stock) // 엔티티의 필드가 아닌, 파라미터로 받은 재고 값을 사용합니다.
                .provider(ProviderDTO.fromEntity(entity.getProvider()))
                .build();
    }
}
