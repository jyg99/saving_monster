package com.ssafy.jeolyakmon.user.repository;

import com.ssafy.jeolyakmon.entity.UserDevice;
import org.springframework.data.jpa.repository.JpaRepository;

import java.util.Optional;

public interface UserDeviceRepository extends JpaRepository<UserDevice, Long> {
    Optional<UserDevice> findByUserIdAndDeviceIdAndRevokedFalse(Long userId, String deviceId);
    boolean existsByUserIdAndDeviceId(Long userId, String deviceId);
}