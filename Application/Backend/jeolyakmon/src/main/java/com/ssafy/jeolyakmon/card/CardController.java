package com.ssafy.jeolyakmon.card;


import com.ssafy.jeolyakmon.card.dto.Request.DaySpendDto;
import com.ssafy.jeolyakmon.card.dto.Request.RequestCardDto;
import com.ssafy.jeolyakmon.card.service.CardService;
import lombok.RequiredArgsConstructor;
import org.springframework.http.ResponseEntity;
import org.springframework.stereotype.Controller;
import org.springframework.web.bind.annotation.PostMapping;
import org.springframework.web.bind.annotation.RequestBody;
import org.springframework.web.bind.annotation.RequestMapping;
import java.util.*;

@Controller
@RequiredArgsConstructor
@RequestMapping("/api/card")
public class CardController {

    private final CardService cardService;

    @PostMapping("/init")
    public ResponseEntity<List<Map<String,String>>> init(@RequestBody RequestCardDto requestDto){

        List<Map<String,String>> list = cardService.findAll(requestDto.getPublic_id());

        return ResponseEntity.ok(list);
    }

    @PostMapping("/dayspend")
    public ResponseEntity<List<DaySpendDto>> DaySpend(@RequestBody RequestCardDto requestDto){

        List<DaySpendDto> list = cardService.findDaySpend(requestDto.getPublic_id());

        for(DaySpendDto dto : list){
            System.out.println("Dayspend 설명");
            System.out.println("amount : " + dto.getAmount());
            System.out.println("cat_type : " + dto.getCatType());
            System.out.println("cat_type : " + dto.getSpendTime());
            System.out.println("merchant_type : " + dto.getMerchantName());
        }

        return ResponseEntity.ok(list);
    }
}