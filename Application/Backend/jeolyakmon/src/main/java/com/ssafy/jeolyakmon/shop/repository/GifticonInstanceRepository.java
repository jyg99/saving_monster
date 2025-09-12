package com.ssafy.jeolyakmon.shop.repository;

import com.ssafy.jeolyakmon.entity.GifticonInstance;
import com.ssafy.jeolyakmon.entity.GifticonProduct;
import com.ssafy.jeolyakmon.entity.GifticonStatus;
import org.springframework.data.jpa.repository.JpaRepository;
import org.springframework.data.jpa.repository.Lock;
import jakarta.persistence.LockModeType;

import java.util.Optional;

public interface GifticonInstanceRepository extends JpaRepository<GifticonInstance, Long> {
    /**
     * 특정 상품에 대해 'AVAILABLE' 상태인 인스턴스 중 하나를 찾아 비관적 쓰기 락을 겁니다.
     * 동시성 제어를 위해 구매 로직에서 사용됩니다.
     * @param product 조회할 상품 종류
     * @param status 조회할 인스턴스의 상태
     * @return 찾아낸 첫 번째 GifticonInstance (Optional)
     */
    @Lock(LockModeType.PESSIMISTIC_WRITE)
    Optional<GifticonInstance> findFirstByProductAndStatusOrderByIdAsc(GifticonProduct product, GifticonStatus status);

    /**
     * 특정 상품과 상태에 해당하는 기프티콘 인스턴스의 개수를 조회합니다.
     * 재고 조회 로직에서 사용됩니다.
     * Spring Data JPA가 메서드 이름을 분석하여 count 쿼리를 자동으로 생성합니다.
     *
     * @param product 조회할 상품 종류
     * @param status 조회할 인스턴스의 상태
     * @return 해당 조건에 맞는 인스턴스의 개수 (long)
     */
    long countByProductAndStatus(GifticonProduct product, GifticonStatus status);
}