using UnityEngine;
using UnityEngine.UI;

public class UnitController : MonoBehaviour
{
    public enum UnitType { Player, Monster }
    [Tooltip("이 유닛이 플레이어인지 몬스터인지 설정하세요.")]
    public UnitType unitType;
    
    // 인스펙터에서 해당 유닛 타입에 맞는 스탯 컴포넌트를 연결
    public PetStats playerStats;
    public MonsterStat monsterStats;
    
    public Image hpBarFill;

    // --- 초기화 함수들 ---
    public void SetupAsPlayer(PetStatsResponseDTO serverStats)
    {
        if (unitType != UnitType.Player) return;
        playerStats.InitializeFromServer(serverStats);
        UpdateHpBar();
    }
    
    public void SetupAsMonster(MonsterData monsterData)
    {
        if (unitType != UnitType.Monster) return;
        monsterStats.InitializeFromData(monsterData);
        UpdateHpBar();
    }

    // --- 공용 로직 ---
    public bool IsAlive()
    {
        return unitType == UnitType.Player ? playerStats.IsAlive() : monsterStats.IsAlive();
    }

    public void TakeDamage(int damage)
    {
        if (unitType == UnitType.Player)
        {
            playerStats.TakeDamage(damage);
        }
        else
        {
            monsterStats.TakeDamage(damage);
        }
        UpdateHpBar();
    }
    
    public void UpdateHpBar()
    {
        if (hpBarFill == null) return;
        
        float currentHp = (unitType == UnitType.Player) ? playerStats.currentHp : monsterStats.currentHp;
        float maxHp = (unitType == UnitType.Player) ? playerStats.maxHp : monsterStats.maxHp;
        
        if (maxHp > 0)
        {
            hpBarFill.fillAmount = currentHp / maxHp;
        }
    }

    // 공격력을 가져오는 프로퍼티 (외부에서 사용하기 편하도록)
    public int Attack
    {
        get { return unitType == UnitType.Player ? playerStats.attack : monsterStats.attack; }
    }

    // 방어력을 가져오는 프로퍼티
    public int Defense
    {
        get { return unitType == UnitType.Player ? playerStats.defense : monsterStats.defense; }
    }
    // 크리율을 가져오는 프로퍼티
    public int Critical
    {
        get { return unitType == UnitType.Player ? playerStats.crit : monsterStats.crit; }
    }
}