package com.ssafy.jeolyakmon.wallet.service;

import com.ssafy.jeolyakmon.wallet.dto.*;
import java.util.List;

public interface WalletService {
    WalletResponseDTO createWallet(WalletCreateRequestDTO requestDTO);
    WalletResponseDTO getWallet(String publicId);
    WalletResponseDTO updateWallet(String publicId, WalletUpdateRequestDTO requestDTO);
    void deleteWallet(String publicId);


    // GameCash 조회 및 수정
    WalletAssetDTO getGameCash(String publicId);
    WalletAssetDTO updateGameCash(String publicId, WalletAssetDTO requestDTO);

    // Crystal 조회 및 수정
    WalletAssetDTO getCrystal(String publicId);
    WalletAssetDTO updateCrystal(String publicId, WalletAssetDTO requestDTO);

    WalletResponseDTO increaseGameCash(String publicId, WalletAssetUpdateDTO requestDTO);
    WalletResponseDTO decreaseGameCash(String publicId, WalletAssetUpdateDTO requestDTO);
    WalletResponseDTO increaseCrystal(String publicId, WalletAssetUpdateDTO requestDTO);
    WalletResponseDTO decreaseCrystal(String publicId, WalletAssetUpdateDTO requestDTO);

    PendingCashListResponse getPendingList(String publicId);
    CashClaimResponse claim(String publicId, List<Long> ids);
}
