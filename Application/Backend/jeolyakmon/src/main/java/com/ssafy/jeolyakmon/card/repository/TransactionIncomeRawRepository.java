package com.ssafy.jeolyakmon.card.repository;

import com.ssafy.jeolyakmon.card.service.AmountMerchantView;
import com.ssafy.jeolyakmon.entity.TransactionIncomeRaw;
import org.springframework.data.jpa.repository.JpaRepository;
import java.util.*;

public interface TransactionIncomeRawRepository extends JpaRepository<TransactionIncomeRaw, Long> {

    List<AmountMerchantView> findByUser_IdOrderBySpendDateDescSpendTimeDesc(Long userId);

}