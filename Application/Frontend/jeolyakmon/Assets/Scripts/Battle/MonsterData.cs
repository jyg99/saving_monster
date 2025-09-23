using UnityEngine;

// CreateAssetMenu를 사용하면 프로젝트 창에서 쉽게 이 데이터 에셋을 생성할 수 있습니다.
[CreateAssetMenu(fileName = "New MonsterData", menuName = "Game Data/Monster Data")]
public class MonsterData : ScriptableObject
{
    [Header("기본 정보")]
    public string monsterName;
    public GameObject monsterPrefab; // 몬스터의 시각적 모델 프리팹 (선택 사항)

    [Header("전투 능력치")]
    public int maxHp;
    public int attack;
    public int defense;

    [Header("보상")]
    public int crystalYield; // 승리 시 제공할 크리스탈
    public int expGained;
}