package com.ssafy.jeolyakmon.bankaccount.service;

import com.ssafy.jeolyakmon.bankaccount.repository.BankAccountRepository;
import com.ssafy.jeolyakmon.entity.BankAccount;
import com.ssafy.jeolyakmon.entity.User;
import lombok.RequiredArgsConstructor;
import lombok.extern.slf4j.Slf4j;
import org.springframework.dao.DataAccessException;
import org.springframework.stereotype.Service;
import org.springframework.transaction.annotation.Transactional;
import org.springframework.transaction.interceptor.TransactionAspectSupport;

import java.util.*;

@Slf4j
@Service
@RequiredArgsConstructor
public class BankAccountService {

    private final BankAccountRepository bankAccountRepository;

    @Transactional
    public boolean addAccount(User user, String account){

        try {
            BankAccount bank = new BankAccount();
            bank.setUserId(user.getId());
            bank.setAccountType("2");
            bank.setBankCode("999");
            bank.setAccountNo(account);

            bankAccountRepository.saveAndFlush(bank);

            return true;

        } catch (DataAccessException e) {
            log.warn("addAccount: DB error. userId={}, account={}, cause={}",
                    user.getId(), account, e.getClass().getSimpleName(), e);
            TransactionAspectSupport.currentTransactionStatus().setRollbackOnly();
            return false;

        } catch (RuntimeException e) {
            log.error("addAccount: unexpected error. userId={}, account={}", user.getId(), account, e);
            TransactionAspectSupport.currentTransactionStatus().setRollbackOnly();
            return false;
        }

    }

    @Transactional
    public int insertAll(User user, List<Map<String,String>> list){

        List<BankAccount> save = new ArrayList<>();

        for(Map<String,String> mp : list){

            BankAccount bankAccount = new BankAccount();

            bankAccount.setUserId(user.getId());
            bankAccount.setAccountType(mp.get("accountTypeCode").trim());
            bankAccount.setBankCode(mp.get("bankCode").trim());
            bankAccount.setAccountNo(mp.get("accountNo").trim());

            save.add(bankAccount);
        }

        if (save.isEmpty()) return 0;
        bankAccountRepository.saveAll(save);
        return save.size();
    }

}