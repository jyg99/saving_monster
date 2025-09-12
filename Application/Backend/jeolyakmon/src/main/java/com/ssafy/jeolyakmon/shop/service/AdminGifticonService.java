package com.ssafy.jeolyakmon.shop.service;

import com.ssafy.jeolyakmon.shop.dto.*;

import java.util.List;

/**
 * 관리자 대상의 기프티콘 관련 비즈니스 로직을 정의하는 인터페이스입니다.
 * 상품 종류(Product) 등록, 제공업체(Provider) 등록,
 * 개별 기프티콘 인스턴스(Instance) 입고 및 재고 조회를 담당합니다.
 */
public interface AdminGifticonService {

    /**
     * 새로운 기프티콘 상품 종류를 시스템에 등록합니다.
     * 이 단계에서는 재고가 없는 '상품 껍데기'만 생성됩니다.
     * @param dto 상품 생성에 필요한 정보 (이름, 가격, 이미지 URL 등)
     * @return 생성된 상품의 상세 정보가 담긴 DTO
     */
    GifticonProductDTO addProduct(GifticonProductCreateDTO dto);

    /**
     * 새로운 기프티콘 제공업체를 시스템에 추가합니다.
     * @param dto 제공업체 생성에 필요한 정보 (이름)
     * @return 생성된 제공업체의 정보가 담긴 DTO
     */
    ProviderDTO addProvider(ProviderCreateDTO dto);

    /**
     * 특정 상품에 대해 개별 기프티콘 인스턴스(실물 재고)들을 입고 처리합니다.
     * @param productId 인스턴스를 추가할 상품의 ID
     * @param serialNumbers 입고할 기프티콘들의 고유 시리얼 번호 리스트
     */
    void addInstances(Long productId, List<String> serialNumbers);

    /**
     * 특정 기프티콘 상품의 현재 구매 가능한 재고를 조회합니다.
     * @param productId 재고를 조회할 상품의 ID
     * @return 상품 ID와 현재 구매 가능한 재고 수량이 담긴 DTO
     */
    StockDTO getStock(Long productId);

    /**
     * 특정 상품을 비활성화하여 판매 목록에서 제외합니다.
     * @param productId 비활성화할 상품의 ID
     */
    void deactivateProduct(Long productId);

}
