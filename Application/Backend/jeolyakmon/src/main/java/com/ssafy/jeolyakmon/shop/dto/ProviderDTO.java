package com.ssafy.jeolyakmon.shop.dto;

import com.ssafy.jeolyakmon.entity.GifticonProvider;
import lombok.AccessLevel;
import lombok.AllArgsConstructor;
import lombok.Getter;
import lombok.NoArgsConstructor;

@Getter
@AllArgsConstructor
@NoArgsConstructor(access = AccessLevel.PROTECTED)
public class ProviderDTO {

    private Long id;
    private String name;

    /**
     * GifticonProvider 엔티티를 ProviderDTO로 변환하는 정적 팩토리 메서드입니다.
     * @param entity 변환할 GifticonProvider 엔티티
     * @return 변환된 ProviderDTO 객체
     */
    public static ProviderDTO fromEntity(GifticonProvider entity) {
        if (entity == null) {
            return null;
        }
        return new ProviderDTO(entity.getId(), entity.getName());
    }
}