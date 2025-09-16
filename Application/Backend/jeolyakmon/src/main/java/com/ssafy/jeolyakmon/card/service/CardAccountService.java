package com.ssafy.jeolyakmon.card.service;

import com.ssafy.jeolyakmon.card.repository.CardAccountRepository;
import com.ssafy.jeolyakmon.entity.BankAccount;
import com.ssafy.jeolyakmon.entity.Card;
import com.ssafy.jeolyakmon.entity.User;
import lombok.RequiredArgsConstructor;
import org.springframework.stereotype.Service;
import java.util.*;

@Service
@RequiredArgsConstructor
public class CardAccountService {

    private final CardAccountRepository cardAccountRepository;


    public List<String> findAllAccount(Long userId){

        if (userId == null) return List.of();
        return cardAccountRepository.findCardNosByUserId(userId);

    }

    public int insertAll(User user, List<Map<String,String>> list){
        List<Card> save = new ArrayList<>();

        for(Map<String,String> mp : list){


            Card card = new Card();

            card.setUserId(user.getId());
            card.setSelected((byte)0);
            card.setIssuer(mp.get("cardIssuerName").trim());
            card.setCvc(mp.get("cvc").trim());
            card.setCardNo(mp.get("cardNo").trim());
            card.setAccountNo(Long.valueOf(mp.get("withdrawalAccountNo").trim()));

            save.add(card);
        }

        if (save.isEmpty()) return 0;
        cardAccountRepository.saveAll(save);
        return save.size();


    }


}
