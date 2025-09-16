package com.ssafy.jeolyakmon.wallet.repository;

import com.ssafy.jeolyakmon.entity.User;
import com.ssafy.jeolyakmon.entity.Wallet;
import org.springframework.data.jpa.repository.JpaRepository;
import org.springframework.data.jpa.repository.Query;
import org.springframework.data.repository.query.Param;

import java.util.Optional;

public interface WalletRepository extends JpaRepository<Wallet, Long> {
    /**
     * User의 publicId로 Wallet이 존재하는지 확인합니다.
     * 엔티티의 필드 이름 'users'를 정확히 따라 메서드 이름을 작성합니다.
     */
    boolean existsByUsers_PublicId(String publicId);

    /**
     * User의 publicId로 Wallet 정보를 조회합니다.
     */
    Optional<Wallet> findByUsers_PublicId(String publicId);

    /**
     * User의 publicId로 Wallet 정보를 삭제합니다.
     * (참고: @Transactional 어노테이션이 서비스 레이어에 필요할 수 있습니다)
     */
    void deleteByUsers_PublicId(String publicId);
}
