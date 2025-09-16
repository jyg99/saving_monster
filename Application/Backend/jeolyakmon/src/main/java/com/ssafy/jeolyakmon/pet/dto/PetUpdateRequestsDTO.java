package com.ssafy.jeolyakmon.pet.dto;
import lombok.Data;

@Data
public class PetUpdateRequestsDTO {
    private String name;
    private String species;
    private int stage;
    private int aurasVisualTier;
}
