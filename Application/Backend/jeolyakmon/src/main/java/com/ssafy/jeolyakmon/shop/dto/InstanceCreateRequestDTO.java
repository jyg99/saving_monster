package com.ssafy.jeolyakmon.shop.dto;

import lombok.Getter;
import lombok.NoArgsConstructor;
import lombok.Setter;

import java.util.List;

/**
 * 기프티콘 인스턴스(실물 재고) 생성을 위한 요청 DTO입니다.
 * 입고할 기프티콘들의 시리얼 번호 목록을 담습니다.
 */
@Getter
@Setter
@NoArgsConstructor
public class InstanceCreateRequestDTO {

    private List<String> serialNumbers;
}
