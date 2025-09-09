package com.ssafy.jeolyakmon.pet.repository;
import com.ssafy.jeolyakmon.entity.Pet;
import lombok.Builder;
import org.springframework.data.jpa.repository.JpaRepository;
import org.springframework.stereotype.Repository;
import java.util.List;
import java.util.Optional;

@Repository
public interface PetRepository extends JpaRepository<Pet, Long> {
    // JpaRepository가 기본적으로 제공하는 메서드들
    // - save(Pet): 저장 및 수정
    // - findById(Long id): ID로 조회
    // - findAll(): 모든 데이터 조회
    // - deleteById(Long id): ID로 삭제
    // - existsById(Long id): 존재 여부 확인
    // - count(): 전체 개수 조회

    /**
     * 특정 사용자의 모든 펫을 조회하는 커스텀 쿼리 메서드.
     * 메서드 이름 규칙에 따라 Spring Data JPA가 자동으로 쿼리를 생성합니다.
     * "findBy" + "UserId" -> WHERE user_id = ?
     *
     * @param userId 조회할 사용자의 ID
     * @return 해당 사용자의 Pet 리스트
     */
    List<Pet> findByUserId(Long userId);

    /**
     * (예시) 특정 종(species)에 해당하는 펫들을 찾는 메서드
     */
    List<Pet> findBySpecies(String species);

    /**
     * (예시) 특정 사용자의 특정 이름을 가진 펫을 찾는 메서드 (고유하다고 가정)
     */
    Optional<Pet> findByUserIdAndName(Long userId, String name);
}
