package com.ssafy.jeolyakmon.shop.dto;
import com.ssafy.jeolyakmon.entity.GifticonProvider;
import lombok.AccessLevel;
import lombok.AllArgsConstructor;
import lombok.Builder;
import lombok.Getter;
import lombok.NoArgsConstructor;
import lombok.Setter;

import java.time.Instant;
import java.time.LocalDateTime;

@Getter
@Setter
@Builder
@AllArgsConstructor
@NoArgsConstructor(access = AccessLevel.PROTECTED)
public class ProviderCreateDTO {

    private String name;

    /**
     * DTO를 사용하여 GifticonProvider 엔티티를 생성합니다.
     * @return 생성된 GifticonProvider 엔티티 객체
     */
    public GifticonProvider toEntity() {
        return GifticonProvider.builder()
                .name(this.name)
                .createdAt(LocalDateTime.now())
                .build();
    }
}
