package com.ssafy.jeolyakmon.shop.service;

import com.ssafy.jeolyakmon.shop.dto.StatPurchaseRequestDTO;
import com.ssafy.jeolyakmon.shop.dto.StatPurchaseResponseDTO;

public interface StatShopService {

    /**
     * 상점에서 스탯 아이템을 구매합니다.
     * 이 과정은 재화 차감, 구매 기록 생성, 펫 스탯 적용을 포함합니다.
     *
     * @param requestDto 구매에 필요한 정보(publicId, petId, statItemId)
     * @return 생성된 구매 기록과 관련된 정보
     */
    StatPurchaseResponseDTO purchaseStat(StatPurchaseRequestDTO requestDto);
}