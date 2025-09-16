package com.ssafy.jeolyakmon.card.repository;

import com.ssafy.jeolyakmon.entity.Card;
import org.springframework.data.jpa.repository.JpaRepository;
import org.springframework.data.jpa.repository.Query;
import org.springframework.data.repository.query.Param;

import java.util.*;

public interface CardAccountRepository extends JpaRepository<Card, Long> {
    @Query("select c.cardNo from Card c where c.userId = :userId order by c.id asc")
    List<String> findCardNosByUserId(@Param("userId") Long userId);
}
