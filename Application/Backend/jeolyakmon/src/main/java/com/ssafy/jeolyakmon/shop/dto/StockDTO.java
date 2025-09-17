package com.ssafy.jeolyakmon.shop.dto;

import lombok.AllArgsConstructor;
import lombok.Getter;
import lombok.NoArgsConstructor;

@Getter
@AllArgsConstructor
@NoArgsConstructor
public class StockDTO {

    private Long productId;
    private Integer stock;

}
