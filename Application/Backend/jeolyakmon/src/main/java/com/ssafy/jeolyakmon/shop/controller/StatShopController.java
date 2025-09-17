package com.ssafy.jeolyakmon.shop.controller;

import com.ssafy.jeolyakmon.shop.dto.StatPurchaseRequestDTO;
import com.ssafy.jeolyakmon.shop.dto.StatPurchaseResponseDTO;
import com.ssafy.jeolyakmon.shop.service.StatShopService;
import org.springframework.http.HttpStatus;
import org.springframework.http.ResponseEntity;
import org.springframework.web.bind.annotation.PostMapping;
import org.springframework.web.bind.annotation.RequestBody;
import org.springframework.web.bind.annotation.RequestMapping;
import org.springframework.web.bind.annotation.RestController;

@RestController
@RequestMapping("api/shop")
public class StatShopController {

    private final StatShopService statShopService;

    // 생성자 주입
    public StatShopController(StatShopService statShopService) {
        this.statShopService = statShopService;
    }

    @PostMapping("/stat-purchases")
    public ResponseEntity<StatPurchaseResponseDTO> purchaseStat(@RequestBody StatPurchaseRequestDTO requestDto) {
        // 서비스 레이어에 요청 DTO를 전달하고, 결과 DTO를 받음
        StatPurchaseResponseDTO responseDto = statShopService.purchaseStat(requestDto);

        // 성공 응답 (201 Created)과 함께 결과 데이터를 반환
        // 생성된 리소스의 URI를 Location 헤더에 포함할 수도 있음
        return ResponseEntity.status(HttpStatus.CREATED).body(responseDto);
    }
}