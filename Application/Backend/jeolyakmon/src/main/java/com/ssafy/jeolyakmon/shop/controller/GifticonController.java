package com.ssafy.jeolyakmon.shop.controller;

import com.ssafy.jeolyakmon.shop.dto.GifticonInventoryDTO;
import com.ssafy.jeolyakmon.shop.dto.GifticonPurchaseRequestDTO;
import com.ssafy.jeolyakmon.shop.service.GifticonService;
import lombok.RequiredArgsConstructor;
import org.springframework.http.HttpStatus;
import org.springframework.http.ResponseEntity;
import org.springframework.web.bind.annotation.*;

import java.util.List;

@RestController
@RequestMapping("/api/gifticons")
@RequiredArgsConstructor
public class GifticonController {
    private final GifticonService gifticonService;

    // 1. 각 유저의 기프티콘 인벤토리 조회
    @GetMapping("/inventory/{publicId}")
    public ResponseEntity<List<GifticonInventoryDTO>> getUserInventory(@PathVariable String publicId) {
        return ResponseEntity.ok(gifticonService.getUserInventory(publicId));
    }

    // 2. 유저에게 기프티콘 발급 (구매)
    @PostMapping("/purchase")
    public ResponseEntity<List<GifticonInventoryDTO>> purchaseGifticon(@RequestBody GifticonPurchaseRequestDTO requestDTO) {
        return ResponseEntity.status(HttpStatus.CREATED).body(gifticonService.purchaseGifticon(requestDTO));
    }
}
