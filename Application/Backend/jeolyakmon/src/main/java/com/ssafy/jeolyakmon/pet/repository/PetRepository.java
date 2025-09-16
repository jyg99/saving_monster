package com.ssafy.jeolyakmon.pet.repository;
import com.ssafy.jeolyakmon.entity.Pet;
import lombok.Builder;
import org.springframework.data.jpa.repository.JpaRepository;
import org.springframework.data.jpa.repository.Query;
import org.springframework.data.repository.query.Param;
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
     * User의 publicId를 사용하여 해당 User가 소유한 모든 Pet 목록을 조회합니다.
     * @param publicId 찾고자 하는 User의 publicId
     * @return Pet 엔티티의 리스트
     */
    @Query("SELECT p FROM Pet p JOIN User u ON p.userId = u.id WHERE u.publicId = :publicId")
    List<Pet> findByUserPublicId(@Param("publicId") String publicId);
    /**
     * Pet의 id와 User의 publicId를 사용하여 Pet 데이터를 조회합니다.
     * @param petId 찾고자 하는 Pet의 ID
     * @param publicId 해당 Pet을 소유한 User의 publicId
     * @return Pet 엔티티 (Optional)
     */
    @Query("SELECT p FROM Pet p JOIN User u ON p.userId = u.id WHERE p.id = :petId AND u.publicId = :publicId")
    Optional<Pet> findByPetIdAndUserPublicId(@Param("petId") Long petId, @Param("publicId") String publicId);
    /**
     * Pet의 ID와 User의 publicId로 존재 여부를 확인합니다.
     * 'Id'와 'UserPublicId'는 Pet 엔티티의 필드 또는 연관된 필드를 나타냅니다.
     * @param petId 펫의 ID
     * @param publicId 유저의 public ID
     * @return 존재하면 true, 아니면 false
     */

    /**
     * Pet의 id와, 해당 Pet의 userId와 일치하는 User의 publicId가 모두 일치하는 데이터가 있는지 확인합니다.
     * @param petId Pet의 ID
     * @param publicId User의 publicId
     * @return 존재 여부 (true/false)
     */
    @Query("SELECT CASE WHEN COUNT(p) > 0 THEN true ELSE false END " +
            "FROM Pet p JOIN User u ON p.userId = u.id " +
            "WHERE p.id = :petId AND u.publicId = :publicId")
    boolean existsByPetIdAndUserPublicId(@Param("petId") Long petId, @Param("publicId") String publicId);

}
