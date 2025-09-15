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
     *
     * @param publicId 조회할 사용자의 uuid
     * @return 해당 사용자의 Pet 리스트
     */
    // Pet 엔티티의 'user' 필드를 통해 User 엔티티의 'publicId' 필드를 찾도록 수정
    List<Pet> findByUserPublicId(String publicId);

    // ID와 UserId로 존재 여부를 확인하는 메서드
    Optional<Pet> findByIdAndUser_PublicId(Long petId, String publicId);
    /**
     * Pet의 ID와 User의 publicId로 존재 여부를 확인합니다.
     * 'Id'와 'UserPublicId'는 Pet 엔티티의 필드 또는 연관된 필드를 나타냅니다.
     * @param petId 펫의 ID
     * @param publicId 유저의 public ID
     * @return 존재하면 true, 아니면 false
     */
    boolean existsByIdAndUserPublicId(Long petId, String publicId);



}
