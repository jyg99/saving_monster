using System;
using UnityEngine;

[System.Serializable]
public class PetStats
{
    public int maxHp;
    public int currentHp;
    public int attack;
    public int defense;
    public int crit;
    /// <summary>
    /// 서버에서 받은 데이터로 스탯을 초기화합니다.
    /// </summary>
    public void InitializeFromServer(PetStatsResponseDTO serverStats)
    {
        maxHp = serverStats.hp;
        currentHp = serverStats.hp; // 전투 시작 시 체력은 최대치
        attack = serverStats.atk; // 기초 공격력
        defense = serverStats.def; // 기초 방어력
        crit = serverStats.crit;
    }

    /// <summary>
    /// 기본값으로 스탯을 초기화합니다. (주로 몬스터용)
    /// </summary>
    public void Initialize()
    {
        currentHp = maxHp;
    }

    public void TakeDamage(int damage)
    {
        currentHp -= damage;
        currentHp = Mathf.Max(0, currentHp);
        // HP가 변경될 때마다 HP 바 업데이트를 위해 이벤트를 발생시키는 것이 좋음
    }
    
    public void AddExp(int amount)
    {
        Debug.Log($"경험치 {amount} 획득!");
        // 경험치 증가 및 레벨업 관련 로직
    }

    public Boolean IsAlive()
    {
        return currentHp > 0;
    }
}