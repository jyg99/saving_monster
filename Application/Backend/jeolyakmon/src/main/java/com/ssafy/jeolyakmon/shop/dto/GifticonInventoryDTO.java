package com.ssafy.jeolyakmon.shop.dto;

import com.ssafy.jeolyakmon.entity.GifticonInventory;
import com.ssafy.jeolyakmon.entity.GifticonProduct; // Product 엔티티 임포트
import lombok.AccessLevel;
import lombok.AllArgsConstructor;
import lombok.Getter;
import lombok.NoArgsConstructor;

@Getter
@AllArgsConstructor
@NoArgsConstructor(access = AccessLevel.PROTECTED)
public class GifticonInventoryDTO {

    private Long inventoryId;
    private GifticonProductDTO product;
    private String serialNumber;
    /**
     * GifticonInventory 엔티티를 GifticonInventoryDTO로 변환합니다.
     * 이 과정에서 연관된 상품의 실시간 재고 정보도 함께 주입받아 처리합니다.
     *
     * @param entity       변환할 GifticonInventory 엔티티
     * @param productStock 외부에서 동적으로 계산된 상품의 현재 구매 가능 재고 수량
     * @return 변환된 GifticonInventoryDTO 객체
     */
    public static GifticonInventoryDTO fromEntity(GifticonInventory entity, int productStock) {
        if (entity == null) {
            return null;
        }

        // 1. 인벤토리 엔티티에서 고유한 기프티콘 인스턴스(Instance)를 가져옵니다.
        // 2. 인스턴스에서 다시 상품 종류(Product) 엔티티를 가져옵니다.
        GifticonProduct productEntity = entity.getGifticonInstance().getProduct();

        // 3. 상품 엔티티와 외부에서 주입받은 재고 수량을 사용하여 GifticonProductDTO를 생성합니다.
        GifticonProductDTO productDTO = GifticonProductDTO.fromEntity(productEntity, productStock);

        // 4. 최종적으로 GifticonInventoryDTO를 생성하여 반환합니다.
        return new GifticonInventoryDTO(
                entity.getId(),
                productDTO,
                entity.getGifticonInstance().getSerialNumber()
        );
    }
}
