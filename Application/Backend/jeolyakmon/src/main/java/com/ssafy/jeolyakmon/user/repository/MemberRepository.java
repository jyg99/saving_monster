package com.ssafy.jeolyakmon.user.repository;

import com.ssafy.jeolyakmon.entity.User;
import org.springframework.data.jpa.repository.JpaRepository;
import org.springframework.stereotype.Repository;

import java.util.Optional;

@Repository
public interface MemberRepository extends JpaRepository<User, Long> {
    Optional<User> findByPublicId(String publicId);
}
