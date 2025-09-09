package com.ssafy.jeolyakmon.pet.dto;

import lombok.Data;
@Data
public class PetCreateRequestsDTO {
    private Long userId;
    private String name;
    private String species;
}
