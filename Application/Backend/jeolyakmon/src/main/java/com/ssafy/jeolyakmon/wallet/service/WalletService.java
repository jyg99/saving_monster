package com.ssafy.jeolyakmon.wallet.service;

import com.ssafy.jeolyakmon.wallet.dto.*;

public interface WalletService {
    WalletResponseDTO createWallet(WalletCreateRequestDTO requestDTO);
    WalletResponseDTO getWallet(Long userId);
    WalletResponseDTO updateWallet(Long userId, WalletUpdateRequestDTO requestDTO);
    void deleteWallet(Long userId);


    // GameCash 조회 및 수정
    WalletAssetDTO getGameCash(Long userId);
    WalletAssetDTO updateGameCash(Long userId, WalletAssetDTO requestDTO);

    // Crystal 조회 및 수정
    WalletAssetDTO getCrystal(Long userId);
    WalletAssetDTO updateCrystal(Long userId, WalletAssetDTO requestDTO);

    WalletResponseDTO increaseGameCash(Long userId, WalletAssetUpdateDTO requestDTO);
    WalletResponseDTO decreaseGameCash(Long userId, WalletAssetUpdateDTO requestDTO);
    WalletResponseDTO increaseCrystal(Long userId, WalletAssetUpdateDTO requestDTO);
    WalletResponseDTO decreaseCrystal(Long userId, WalletAssetUpdateDTO requestDTO);
}
