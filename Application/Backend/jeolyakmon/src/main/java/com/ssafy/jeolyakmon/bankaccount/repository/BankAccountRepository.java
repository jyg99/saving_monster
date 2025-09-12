package com.ssafy.jeolyakmon.bankaccount.repository;

import com.ssafy.jeolyakmon.entity.BankAccount;
import com.ssafy.jeolyakmon.entity.User;
import org.springframework.data.jpa.repository.JpaRepository;
import java.util.*;

public interface BankAccountRepository extends JpaRepository<BankAccount, Long> {

    List<BankAccount> findByUserId(Long userId);

    boolean existsByUserIdAndBankCodeAndAccountNo(Long userId, String bankCode, String accountNo);


}
