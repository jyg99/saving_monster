package com.ssafy.jeolyakmon.shop.service;

import com.ssafy.jeolyakmon.common.repository.UserRepository;
import com.ssafy.jeolyakmon.entity.*;
import com.ssafy.jeolyakmon.shop.dto.GifticonInventoryDTO;
import com.ssafy.jeolyakmon.shop.dto.GifticonPurchaseRequestDTO;
import com.ssafy.jeolyakmon.shop.error.InsufficientFundsException;
import com.ssafy.jeolyakmon.shop.error.InsufficientStockException;
import com.ssafy.jeolyakmon.shop.repository.GifticonInstanceRepository;
import com.ssafy.jeolyakmon.shop.repository.GifticonInventoryRepository;
import com.ssafy.jeolyakmon.shop.repository.GifticonProductRepository;
import com.ssafy.jeolyakmon.wallet.repository.WalletRepository;
import jakarta.persistence.EntityNotFoundException;
import lombok.RequiredArgsConstructor;
import org.springframework.stereotype.Service;
import org.springframework.transaction.annotation.Transactional;

import java.util.ArrayList;
import java.util.List;
import java.util.stream.Collectors;

@Service
@RequiredArgsConstructor
public class GifticonServiceImpl implements GifticonService {
    private final GifticonInventoryRepository inventoryRepository;
    private final GifticonProductRepository productRepository;
    private final WalletRepository walletRepository;
    private final UserRepository userRepository;
    private final GifticonInstanceRepository instanceRepository;

    /**
     * 특정 사용자가 보유한 모든 기프티콘 인벤토리 목록을 조회합니다.
     */
    @Override
    @Transactional(readOnly = true)
    public List<GifticonInventoryDTO> getUserInventory(String publicId) {
        // 1. 특정 사용자의 모든 인벤토리 항목을 조회합니다.
        List<GifticonInventory> inventoryList = inventoryRepository.findByUser_PublicId(publicId);

        // 2. 각 인벤토리 항목을 DTO로 변환합니다.
        return inventoryList.stream()
                .map(inventory -> {
                    // 3. 인벤토리에 포함된 상품(Product) 정보를 가져옵니다.
                    GifticonProduct product = inventory.getGifticonInstance().getProduct();

                    // 4. 해당 상품의 현재 구매 가능한 재고를 동적으로 계산합니다.
                    int availableStock = (int) instanceRepository.countByProductAndStatus(product, GifticonStatus.AVAILABLE);

                    // 5. 인벤토리 엔티티와 계산된 재고를 함께 전달하여 DTO를 생성합니다.
                    return GifticonInventoryDTO.fromEntity(inventory, availableStock);
                })
                .collect(Collectors.toList());
    }


    @Override
    @Transactional
    public List<GifticonInventoryDTO> purchaseGifticon(GifticonPurchaseRequestDTO requestDTO) throws InsufficientFundsException {
        // 1. 사전 검증을 위한 엔티티 조회
        User user = userRepository.findByPublicId(requestDTO.getPublicId())
                .orElseThrow(() -> new EntityNotFoundException("존재하지 않는 사용자입니다. UUID: " + requestDTO.getPublicId()));
        Wallet wallet = walletRepository.findById(user.getId())
                .orElseThrow(() -> new EntityNotFoundException("사용자의 지갑 정보를 찾을 수 없습니다."));
        GifticonProduct product = productRepository.findById(requestDTO.getProductId())
                .orElseThrow(() -> new EntityNotFoundException("존재하지 않는 기프티콘 상품입니다. ID: " + requestDTO.getProductId()));

        int quantity = requestDTO.getQuantity();

        // 2. 총 필요 재화 계산 및 잔액 확인
        long totalCost = product.getPriceCrystal() * quantity;
        wallet.decreaseCrystal(totalCost); // 잔액 부족 시 여기서 예외 발생 및 롤백

        // 3. 구매 가능한 전체 재고 수량 확인
        long availableStock = instanceRepository.countByProductAndStatus(product, GifticonStatus.AVAILABLE);
        if (availableStock < quantity) {
            throw new InsufficientStockException("상품 재고가 요청하신 수량보다 부족합니다. (요청: " + quantity + ", 현재: " + availableStock + ")");
        }

        List<GifticonInventory> newInventories = new ArrayList<>();
        // 4. 요청 수량만큼 구매 로직 반복
        for (int i = 0; i < quantity; i++) {
            // 4-1. 구매 가능한 인스턴스를 찾아 락을 검
            GifticonInstance instance = instanceRepository.findFirstByProductAndStatusOrderByIdAsc(product, GifticonStatus.AVAILABLE)
                    .orElseThrow(() -> new InsufficientStockException("처리 중 재고 부족 문제가 발생했습니다.")); // 동시성 문제로 이 예외가 발생할 수 있음

            // 4-2. 인스턴스 상태 변경
            instance.setStatus(GifticonStatus.ASSIGNED);

            // 4-3. 사용자 인벤토리에 추가 (아직 DB에 저장하지 않고 리스트에만 담음)
            newInventories.add(new GifticonInventory(user, instance));
        }

        // 5. 생성된 모든 인벤토리 항목을 한 번에 저장
        inventoryRepository.saveAll(newInventories);

        // 6. DTO로 변환하여 반환
        int finalStock = (int) instanceRepository.countByProductAndStatus(product, GifticonStatus.AVAILABLE);
        return newInventories.stream()
                .map(inventory -> GifticonInventoryDTO.fromEntity(inventory, finalStock))
                .collect(Collectors.toList());
    }

}
