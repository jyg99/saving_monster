package com.ssafy.jeolyakmon.pet.repository;

import com.ssafy.jeolyakmon.entity.User;
import org.springframework.data.jpa.repository.JpaRepository;
import org.springframework.stereotype.Repository;

import java.util.Optional;

/**
 * User 엔티티에 대한 데이터 접근을 처리하는 JpaRepository
 * JpaRepository<User, Long>를 상속받아 기본적인 CRUD 메서드를 자동으로 제공받습니다.
 */
@Repository
public interface UserRepository extends JpaRepository<User, Long> {
    // JpaRepository가 기본적으로 제공하는 메서드 외에
    // 추가적인 쿼리가 필요할 경우 여기에 메서드를 정의합니다.
    // 예: Optional<User> findByEmail(String email);
}
