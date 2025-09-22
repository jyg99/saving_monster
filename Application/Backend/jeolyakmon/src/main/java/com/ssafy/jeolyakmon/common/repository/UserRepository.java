package com.ssafy.jeolyakmon.common.repository;

import com.ssafy.jeolyakmon.entity.User;
import java.util.List;
import org.springframework.data.jpa.repository.JpaRepository;
import org.springframework.data.jpa.repository.Query;
import org.springframework.data.repository.query.Param;

import java.util.Optional;

public interface UserRepository extends JpaRepository<User, Long> {


    Optional<User> findByPublicId(String publicId);

    @Query("select u.userKey from User u where u.publicId = :publicId")
    Optional<String> findUserKeyByPublicId(@Param("publicId") String publicId);

    @Query("select u.id from User u where u.publicId = :publicId")
    Optional<Long> findIdByPublicId(@Param("publicId") String publicId);

    boolean existsByPublicId(String publicId);

    @Query("select u.id from User u order by u.id")
    List<Long> findAllIds();
}
