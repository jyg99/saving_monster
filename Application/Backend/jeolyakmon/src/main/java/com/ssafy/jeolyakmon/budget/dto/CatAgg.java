package com.ssafy.jeolyakmon.budget.dto;

public class CatAgg {
    public int count;
    public long totalAmount;

    public CatAgg() { this(0, 0L); }
    public CatAgg(int count, long totalAmount) {
        this.count = count;
        this.totalAmount = totalAmount;
    }

    @Override public String toString() {
        return "count=" + count + ", totalAmount=" + totalAmount;
    }
}
