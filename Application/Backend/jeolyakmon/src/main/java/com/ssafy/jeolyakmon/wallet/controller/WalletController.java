package com.ssafy.jeolyakmon.wallet.controller;

import com.ssafy.jeolyakmon.wallet.dto.*;
import com.ssafy.jeolyakmon.wallet.service.WalletService;
import java.util.List;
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
     * GET /api/wallets/{publicId}
     */
    @GetMapping("/{publicId}")
    public ResponseEntity<WalletResponseDTO> getWallet(@PathVariable String publicId) {
        WalletResponseDTO responseDTO = walletService.getWallet(publicId);
        return ResponseEntity.ok(responseDTO);
    }

    /**
     * 특정 사용자의 지갑 정보 수정
     * PUT /api/wallets/{publicId}
     */
    @PutMapping("/{publicId}")
    public ResponseEntity<WalletResponseDTO> updateWallet(@PathVariable String publicId,
                                                          @RequestBody WalletUpdateRequestDTO requestDTO) {
        WalletResponseDTO updatedWallet = walletService.updateWallet(publicId, requestDTO);
        return ResponseEntity.ok(updatedWallet);
    }

    /**
     * 특정 사용자의 지갑 정보 삭제
     * DELETE /api/wallets/{userId}
     */
    @DeleteMapping("/{publicId}")
    public ResponseEntity<Void> deleteWallet(@PathVariable String publicId) {
        walletService.deleteWallet(publicId);
        return ResponseEntity.noContent().build(); // 성공 시 204 No Content 응답
    }

    // ===========================================
    //         GameCash 관련 API
    // ===========================================

    /**
     * 특정 사용자의 게임 캐시(gameCash) 조회
     * GET /api/wallets/{publicId}/game-cash
     */
    @GetMapping("/{publicId}/game-cash")
    public ResponseEntity<WalletAssetDTO> getGameCash(@PathVariable String publicId) {
        WalletAssetDTO responseDTO = walletService.getGameCash(publicId);
        return ResponseEntity.ok(responseDTO);
    }

    /**
     * 특정 사용자의 게임 캐시(gameCash) 수정
     * PUT /api/wallets/{userId}/game-cash
     */
    @PutMapping("/{publicId}/game-cash")
    public ResponseEntity<WalletAssetDTO> updateGameCash(@PathVariable String publicId,
                                                         @RequestBody WalletAssetDTO requestDTO) {
        WalletAssetDTO updatedAsset = walletService.updateGameCash(publicId, requestDTO);
        return ResponseEntity.ok(updatedAsset);
    }

    // ===========================================
    //         Crystal 관련 API
    // ===========================================

    /**
     * 특정 사용자의 크리스탈(crystal) 조회
     * GET /api/wallets/{userId}/crystal
     */
    @GetMapping("/{publicId}/crystal")
    public ResponseEntity<WalletAssetDTO> getCrystal(@PathVariable String publicId) {
        WalletAssetDTO responseDTO = walletService.getCrystal(publicId);
        return ResponseEntity.ok(responseDTO);
    }

    /**
     * 특정 사용자의 크리스탈(crystal) 수정
     * PUT /api/wallets/{userId}/crystal
     */
    @PutMapping("/{publicId}/crystal")
    public ResponseEntity<WalletAssetDTO> updateCrystal(@PathVariable String publicId,
                                                        @RequestBody WalletAssetDTO requestDTO) {
        WalletAssetDTO updatedAsset = walletService.updateCrystal(publicId, requestDTO);
        return ResponseEntity.ok(updatedAsset);
    }

    /**
     * 게임 캐시 증가
     * POST /api/wallets/{publicId}/cash/increase
     */
    @PostMapping("/{publicId}/cash/increase")
    public ResponseEntity<WalletResponseDTO> increaseGameCash(@PathVariable String publicId, @RequestBody WalletAssetUpdateDTO requestDTO) {
        WalletResponseDTO responseDTO = walletService.increaseGameCash(publicId, requestDTO);
        return ResponseEntity.ok(responseDTO);
    }

    /**
     * 게임 캐시 감소
     * POST /api/wallets/{userId}/cash/decrease
     */
    @PostMapping("/{publicId}/cash/decrease")
    public ResponseEntity<WalletResponseDTO> decreaseGameCash(@PathVariable String publicId, @RequestBody WalletAssetUpdateDTO requestDTO) {
        WalletResponseDTO responseDTO = walletService.decreaseGameCash(publicId, requestDTO);
        return ResponseEntity.ok(responseDTO);
    }

    @PostMapping("/{publicId}/crystal/increase")
    public ResponseEntity<WalletResponseDTO> increaseCrystal(@PathVariable String publicId, @RequestBody WalletAssetUpdateDTO requestDTO) {
        WalletResponseDTO responseDTO = walletService.increaseCrystal(publicId,requestDTO);
        return ResponseEntity.ok(responseDTO);
    }
    @PostMapping("/{publicId}/crystal/decrease")
    public ResponseEntity<WalletResponseDTO> decreaseCrystal(@PathVariable String publicId, @RequestBody WalletAssetUpdateDTO requestDTO) {
        WalletResponseDTO responseDTO = walletService.decreaseCrystal(publicId,requestDTO);
        return ResponseEntity.ok(responseDTO);
    }

    @GetMapping("/{publicId}/pending")
    public ResponseEntity<PendingCashListResponse> getPending(@PathVariable String publicId) {
        PendingCashListResponse res = walletService.getPendingList(publicId);
        return ResponseEntity.ok(res);
    }


    @PostMapping("/{publicId}/claim")
    public ResponseEntity<CashClaimResponse> claim(@PathVariable String publicId, @RequestBody CashClaimRequest req) {

        List<Long> ids = (req == null) ? List.of() : req.getIds();
        CashClaimResponse res = walletService.claim(publicId, ids);
        return ResponseEntity.ok(res);
    }
}
