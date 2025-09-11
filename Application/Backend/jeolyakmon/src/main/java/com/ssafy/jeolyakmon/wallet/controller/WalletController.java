package com.ssafy.jeolyakmon.wallet.controller;

import com.ssafy.jeolyakmon.wallet.dto.*;
import com.ssafy.jeolyakmon.wallet.service.WalletService;
import lombok.RequiredArgsConstructor;
import org.springframework.http.HttpStatus;
import org.springframework.http.ResponseEntity;
import org.springframework.web.bind.annotation.*;

@RestController
@RequestMapping("/api/wallets")
@RequiredArgsConstructor
public class WalletController {

    private final WalletService walletService;

    /**
     * 지갑 생성
     * POST /api/wallets
     */
    @PostMapping
    public ResponseEntity<WalletResponseDTO> createWallet(@RequestBody WalletCreateRequestDTO requestDTO) {
        WalletResponseDTO createdWallet = walletService.createWallet(requestDTO);
        return ResponseEntity.status(HttpStatus.CREATED).body(createdWallet);
    }

    /**
     * 특정 사용자의 지갑 정보 조회
     * GET /api/wallets/{userId}
     */
    @GetMapping("/{userId}")
    public ResponseEntity<WalletResponseDTO> getWallet(@PathVariable Long userId) {
        WalletResponseDTO responseDTO = walletService.getWallet(userId);
        return ResponseEntity.ok(responseDTO);
    }

    /**
     * 특정 사용자의 지갑 정보 수정
     * PUT /api/wallets/{userId}
     */
    @PutMapping("/{userId}")
    public ResponseEntity<WalletResponseDTO> updateWallet(@PathVariable Long userId,
                                                          @RequestBody WalletUpdateRequestDTO requestDTO) {
        WalletResponseDTO updatedWallet = walletService.updateWallet(userId, requestDTO);
        return ResponseEntity.ok(updatedWallet);
    }

    /**
     * 특정 사용자의 지갑 정보 삭제
     * DELETE /api/wallets/{userId}
     */
    @DeleteMapping("/{userId}")
    public ResponseEntity<Void> deleteWallet(@PathVariable Long userId) {
        walletService.deleteWallet(userId);
        return ResponseEntity.noContent().build(); // 성공 시 204 No Content 응답
    }

    // ===========================================
    //         GameCash 관련 API
    // ===========================================

    /**
     * 특정 사용자의 게임 캐시(gameCash) 조회
     * GET /api/wallets/{userId}/game-cash
     */
    @GetMapping("/{userId}/game-cash")
    public ResponseEntity<WalletAssetDTO> getGameCash(@PathVariable Long userId) {
        WalletAssetDTO responseDTO = walletService.getGameCash(userId);
        return ResponseEntity.ok(responseDTO);
    }

    /**
     * 특정 사용자의 게임 캐시(gameCash) 수정
     * PUT /api/wallets/{userId}/game-cash
     */
    @PutMapping("/{userId}/game-cash")
    public ResponseEntity<WalletAssetDTO> updateGameCash(@PathVariable Long userId,
                                                         @RequestBody WalletAssetDTO requestDTO) {
        WalletAssetDTO updatedAsset = walletService.updateGameCash(userId, requestDTO);
        return ResponseEntity.ok(updatedAsset);
    }

    // ===========================================
    //         Crystal 관련 API
    // ===========================================

    /**
     * 특정 사용자의 크리스탈(crystal) 조회
     * GET /api/wallets/{userId}/crystal
     */
    @GetMapping("/{userId}/crystal")
    public ResponseEntity<WalletAssetDTO> getCrystal(@PathVariable Long userId) {
        WalletAssetDTO responseDTO = walletService.getCrystal(userId);
        return ResponseEntity.ok(responseDTO);
    }

    /**
     * 특정 사용자의 크리스탈(crystal) 수정
     * PUT /api/wallets/{userId}/crystal
     */
    @PutMapping("/{userId}/crystal")
    public ResponseEntity<WalletAssetDTO> updateCrystal(@PathVariable Long userId,
                                                        @RequestBody WalletAssetDTO requestDTO) {
        WalletAssetDTO updatedAsset = walletService.updateCrystal(userId, requestDTO);
        return ResponseEntity.ok(updatedAsset);
    }

    /**
     * 게임 캐시 증가
     * POST /api/wallets/{userId}/cash/increase
     */
    @PostMapping("/{userId}/cash/increase")
    public ResponseEntity<WalletResponseDTO> increaseGameCash(@PathVariable Long userId, @RequestBody WalletAssetUpdateDTO requestDTO) {
        WalletResponseDTO responseDTO = walletService.increaseGameCash(userId, requestDTO);
        return ResponseEntity.ok(responseDTO);
    }

    /**
     * 게임 캐시 감소
     * POST /api/wallets/{userId}/cash/decrease
     */
    @PostMapping("/{userId}/cash/decrease")
    public ResponseEntity<WalletResponseDTO> decreaseGameCash(@PathVariable Long userId, @RequestBody WalletAssetUpdateDTO requestDTO) {
        WalletResponseDTO responseDTO = walletService.decreaseGameCash(userId, requestDTO);
        return ResponseEntity.ok(responseDTO);
    }

    @PostMapping("/{userId}/crystal/increase")
    public ResponseEntity<WalletResponseDTO> increaseCrystal(@PathVariable Long userId, @RequestBody WalletAssetUpdateDTO requestDTO) {
        WalletResponseDTO responseDTO = walletService.increaseCrystal(userId,requestDTO);
        return ResponseEntity.ok(responseDTO);
    }
    @PostMapping("/{userId}/crystal/decrease")
    public ResponseEntity<WalletResponseDTO> decreaseCrystal(@PathVariable Long userId, @RequestBody WalletAssetUpdateDTO requestDTO) {
        WalletResponseDTO responseDTO = walletService.decreaseCrystal(userId,requestDTO);
        return ResponseEntity.ok(responseDTO);
    }
}
