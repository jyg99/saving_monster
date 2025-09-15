package com.ssafy.jeolyakmon.shop.repository;

import com.ssafy.jeolyakmon.entity.GifticonInventory;
import org.springframework.data.jpa.repository.JpaRepository;

import java.util.List;

public interface GifticonInventoryRepository extends JpaRepository<GifticonInventory,Long> {
    /**
     * 특정 사용자가 보유한 모든 기프티콘 인벤토리 목록을 조회합니다.
     * Spring Data JPA의 쿼리 생성 규칙에 따라, 'user' 필드의 'id' 값을 기준으로 검색하는 쿼리를 자동으로 생성합니다.
     *
     * @param userId 인벤토리를 조회할 사용자의 ID
     * @return 해당 사용자의 GifticonInventory 목록
     */
    List<GifticonInventory> findByUser_Id(Long userId);
    List<GifticonInventory> findbyPublicId(String publicId);
}
