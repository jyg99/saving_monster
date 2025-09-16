package com.ssafy.jeolyakmon.shop.repository;

import com.ssafy.jeolyakmon.entity.Purchase;
import org.springframework.data.jpa.repository.JpaRepository;

public interface PurchaseRepository extends JpaRepository<Purchase, Long> {

}
