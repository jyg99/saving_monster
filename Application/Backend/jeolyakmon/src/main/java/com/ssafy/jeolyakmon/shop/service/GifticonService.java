package com.ssafy.jeolyakmon.shop.service;

import com.ssafy.jeolyakmon.shop.dto.GifticonInventoryDTO;
import com.ssafy.jeolyakmon.shop.dto.GifticonPurchaseRequestDTO;
import com.ssafy.jeolyakmon.shop.error.InsufficientFundsException;

import java.util.List;

/**
 * 사용자 대상의 기프티콘 관련 비즈니스 로직을 정의하는 인터페이스입니다.
 */
public interface GifticonService {

    /**
     * 특정 사용자의 기프티콘 인벤토리 목록을 조회합니다.
     * @param publicId 조회할 사용자의 ID
     * @return 해당 사용자가 보유한 기프티콘 목록 (DTO 리스트)
     */
    List<GifticonInventoryDTO> getUserInventory(String publicId);

    /**
     * 사용자가 기프티콘을 구매합니다.
     * 이 과정에서 재고 확인, 크리스탈 차감, 인벤토리 추가가 수행됩니다.
     * @param requestDTO 구매에 필요한 정보 (사용자 ID, 상품 ID, 수량)
     * @return 구매 후 인벤토리에 추가된 기프티콘 정보 (DTO)
     */
    List<GifticonInventoryDTO> purchaseGifticon(GifticonPurchaseRequestDTO requestDTO) throws InsufficientFundsException;
}
