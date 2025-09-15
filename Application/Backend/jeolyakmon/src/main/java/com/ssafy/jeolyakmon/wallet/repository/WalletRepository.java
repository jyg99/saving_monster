package com.ssafy.jeolyakmon.wallet.repository;

import com.ssafy.jeolyakmon.entity.User;
import com.ssafy.jeolyakmon.entity.Wallet;
import org.springframework.data.jpa.repository.JpaRepository;
import java.util.Optional;

public interface WalletRepository extends JpaRepository<Wallet, Long> {
    // JpaRepository<Wallet, Long>의 Long이 @Id 필드의 타입이므로,
    // findById(userId)를 호출하면 user_id로 지갑을 찾을 수 있습니다.
    Optional<Wallet> findById(Long id);
    Optional<Wallet> findByPublicId(String publicId);

    boolean existsByPublicId(String publicId);

    void deleteByPublicId(String publicId);
}
