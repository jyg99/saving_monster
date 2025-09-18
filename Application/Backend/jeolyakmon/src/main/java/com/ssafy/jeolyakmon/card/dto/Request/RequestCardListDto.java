package com.ssafy.jeolyakmon.card.dto.Request;

import lombok.AllArgsConstructor;
import lombok.Getter;
import lombok.NoArgsConstructor;
import lombok.Setter;
import java.util.*;

@Getter
@Setter
@NoArgsConstructor
@AllArgsConstructor
public class RequestCardListDto {

    private String public_id;
    private List<String> cardsNo;

}