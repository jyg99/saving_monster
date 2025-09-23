package com.ssafy.jeolyakmon.shop.service;

import com.ssafy.jeolyakmon.entity.GifticonInstance;
import com.ssafy.jeolyakmon.entity.GifticonProduct;
import com.ssafy.jeolyakmon.entity.GifticonProvider;
import com.ssafy.jeolyakmon.entity.GifticonStatus; // GifticonStatus Enum 임포트
import com.ssafy.jeolyakmon.shop.dto.*;
import com.ssafy.jeolyakmon.shop.repository.GifticonInstanceRepository;
import com.ssafy.jeolyakmon.shop.repository.GifticonProductRepository;
import com.ssafy.jeolyakmon.shop.repository.GifticonProviderRepository;
import jakarta.persistence.EntityNotFoundException;
import lombok.RequiredArgsConstructor;
import org.springframework.stereotype.Service;
import org.springframework.transaction.annotation.Transactional;

import java.time.Instant;
import java.time.LocalDateTime;
import java.util.List;
import java.util.stream.Collectors;

@Service
@RequiredArgsConstructor
public class AdminGifticonServiceImpl implements AdminGifticonService {

    private final GifticonProductRepository productRepository;
    private final GifticonProviderRepository providerRepository;
    private final GifticonInstanceRepository instanceRepository;

    /**
     * 특정 상품의 현재 구매 가능한 재고를 동적으로 조회합니다.
     */
    @Override
    @Transactional(readOnly = true)
    public StockDTO getStock(Long productId) {
        GifticonProduct product = findProductById(productId);

        // GifticonInstance 테이블에서 해당 상품에 대해 'AVAILABLE' 상태인 인스턴스의 개수를 카운트
        long availableStock = instanceRepository.countByProductAndStatus(product, GifticonStatus.AVAILABLE);
        return new StockDTO(productId, (int) availableStock);
    }

    /**
     * 새로운 기프티콘 상품 종류를 시스템에 등록합니다.
     */
    @Override
    @Transactional
    public GifticonProductDTO addProduct(GifticonProductCreateDTO dto) {
        GifticonProvider provider = providerRepository.findById(dto.getProviderId())
                .orElseThrow(() -> new EntityNotFoundException("제공업체를 찾을 수 없습니다. ID: " + dto.getProviderId()));

        GifticonProduct newProduct = dto.toEntity(provider);
        productRepository.save(newProduct);

        // 상품 종류만 생성된 시점이므로, 재고는 0으로 DTO를 생성하여 반환합니다.
        return GifticonProductDTO.fromEntity(newProduct, 0);
    }

    /**
     * 특정 상품에 대해 개별 기프티콘 인스턴스(실물 재고)들을 입고 처리합니다.
     */
    @Override
    @Transactional
    public void addInstances(Long productId, List<String> serialNumbers) {
        GifticonProduct product = findProductById(productId);

        List<GifticonInstance> instances = serialNumbers.stream()
                .map(serial -> GifticonInstance.builder()
                        .product(product)
                        .serialNumber(serial)
                        .status(GifticonStatus.AVAILABLE) // 초기 상태는 '구매 가능'
                        .issuedAt(LocalDateTime.now())
                        .build())
                .collect(Collectors.toList());

        instanceRepository.saveAll(instances);
    }

    /**
     * 특정 상품을 비활성화합니다.
     * 이 메서드는 트랜잭션 내에서 실행되며, 메서드 종료 시 변경된 내용이 자동으로 DB에 반영됩니다.
     * @param productId 비활성화할 상품의 ID
     */
    @Override
    @Transactional
    public void deactivateProduct(Long productId) {
        // 1. 내부 헬퍼 메서드를 이용해 상품 엔티티를 조회합니다.
        GifticonProduct product = findProductById(productId);

        // 2. 조회된 엔티티의 active 상태를 false로 변경합니다.
        product.setActive(false);

        // 3. @Transactional 어노테이션에 의해, 이 메서드가 성공적으로 끝나면
        //    JPA의 변경 감지(Dirty Checking) 기능이 동작하여
        //    별도의 save() 호출 없이도 UPDATE 쿼리가 자동으로 실행됩니다.
    }

    /**
     * 새로운 기프티콘 제공업체를 등록합니다.
     */
    @Override
    @Transactional
    public ProviderDTO addProvider(ProviderCreateDTO dto) {
        GifticonProvider newProvider = dto.toEntity();
        providerRepository.save(newProvider);
        return ProviderDTO.fromEntity(newProvider);
    }

    /**
     * ID로 상품을 찾고, 없을 경우 EntityNotFoundException을 던지는 내부 헬퍼 메서드.
     */
    private GifticonProduct findProductById(Long productId) {
        return productRepository.findById(productId)
                .orElseThrow(() -> new EntityNotFoundException("기프티콘 상품을 찾을 수 없습니다. ID: " + productId));
    }
}
