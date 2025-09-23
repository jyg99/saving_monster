using UnityEngine;

[System.Serializable]
public class MonsterStat
{
    public int maxHp;
    public int currentHp;
    public int attack;
    public int defense;
    public int crystalYield; // 몬스터가 주는 보상
    public int expGained;
    public int crit;
    /// <summary>
    /// Scriptable Object 데이터로 스탯을 설정합니다.
    /// </summary>
    public void InitializeFromData(MonsterData monsterData)
    {
        maxHp = monsterData.maxHp;
        currentHp = monsterData.maxHp;
        attack = monsterData.attack;
        defense = monsterData.defense;
        crystalYield = monsterData.crystalYield;
        expGained = monsterData.expGained;
    }
    
    public void TakeDamage(int damage)
    {
        currentHp -= damage;
        currentHp = Mathf.Max(0, currentHp);
    }
    
    public bool IsAlive()
    {
        return currentHp > 0;
    }
}