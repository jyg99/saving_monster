package com.ssafy.jeolyakmon.shop.controller;

import com.ssafy.jeolyakmon.shop.dto.*;
import com.ssafy.jeolyakmon.shop.service.AdminGifticonService;
import lombok.RequiredArgsConstructor;
import org.springframework.http.HttpStatus;
import org.springframework.http.ResponseEntity;
import org.springframework.web.bind.annotation.*;

import java.util.List;

@RestController
@RequestMapping("/api/admin/gifticons")
@RequiredArgsConstructor
public class AdminGifticonController {

    private final AdminGifticonService adminService;

    // --- 상품(Product) 관련 API ---

    /**
     * 새로운 기프티콘 상품 종류를 등록합니다.
     */
    @PostMapping("/products")
    public ResponseEntity<GifticonProductDTO> addProduct(@RequestBody GifticonProductCreateDTO dto) {
        GifticonProductDTO createdProduct = adminService.addProduct(dto);
        return ResponseEntity.status(HttpStatus.CREATED).body(createdProduct);
    }

    /**
     * 특정 상품을 비활성화하여 판매를 중단시킵니다.
     */
    @PatchMapping("/products/{productId}/deactivate")
    public ResponseEntity<Void> deactivateProduct(@PathVariable Long productId) {
        adminService.deactivateProduct(productId);
        return ResponseEntity.ok().build();
    }


    // --- 재고(Instance) 관련 API ---

    /**
     * 특정 상품의 현재 구매 가능한 재고를 조회합니다.
     */
    @GetMapping("/products/{productId}/stock")
    public ResponseEntity<StockDTO> getStock(@PathVariable Long productId) {
        StockDTO stockInfo = adminService.getStock(productId);
        return ResponseEntity.ok(stockInfo);
    }

    /**
     * 특정 상품에 대한 실물 재고(기프티콘 인스턴스)를 입고 처리합니다.
     */
    @PostMapping("/products/{productId}/instances")
    public ResponseEntity<Void> addInstances(@PathVariable Long productId, @RequestBody InstanceCreateRequestDTO dto) {
        adminService.addInstances(productId, dto.getSerialNumbers());
        return ResponseEntity.status(HttpStatus.CREATED).build();
    }


    // --- 제공업체(Provider) 관련 API ---

    /**
     * 새로운 제공업체를 등록합니다.
     */
    @PostMapping("/providers")
    public ResponseEntity<ProviderDTO> addProvider(@RequestBody ProviderCreateDTO dto) {
        ProviderDTO createdProvider = adminService.addProvider(dto);
        return ResponseEntity.status(HttpStatus.CREATED).body(createdProvider);
    }
}
