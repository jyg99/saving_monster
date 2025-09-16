package com.ssafy.jeolyakmon.shop.repository;

import com.ssafy.jeolyakmon.entity.GifticonInventory;
import org.springframework.data.jpa.repository.JpaRepository;
import org.springframework.data.jpa.repository.Query;
import org.springframework.data.repository.query.Param;

import java.util.List;

public interface GifticonInventoryRepository extends JpaRepository<GifticonInventory,Long> {

    /**
     * User의 publicId로 GifticonInventory 목록을 조회합니다.
     * Spring Data JPA가 메서드 이름을 분석하여 아래와 같은 JPQL을 자동으로 생성합니다.
     * JPQL: select gi from GifticonInventory gi where gi.user.publicId = ?1
     */
    List<GifticonInventory> findByUser_PublicId(String publicId);

}
