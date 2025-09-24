package com.ssafy.jeolyakmon.card.service;

import com.ssafy.jeolyakmon.entity.TransactionsRaw;
import java.time.LocalDate;
import java.util.List;

public interface TransactionService {

    List<TransactionsRaw> processAndSaveTransactions(String publicId , LocalDate startDate, LocalDate endDate);

}
