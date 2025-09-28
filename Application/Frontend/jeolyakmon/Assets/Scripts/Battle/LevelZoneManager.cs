using UnityEngine;
using TMPro;

public class LevelZoneManager : MonoBehaviour
{
    public Transform player; // 플레이어 Transform을 에디터에서 할당하거나 동적으로 찾기
    public Transform levelZone; // "LevelZone" 게임오브젝트 할당

    void Start()
    {
        AudioManager.instance.PlayFieldBGM();
        // LevelZone 하위 게임오브젝트 반복
        foreach (Transform zoneChild in levelZone)
        {
            // 이름에서 숫자 부분(레벨) 추출 (예: "00300" -> 300)
            if (int.TryParse(zoneChild.name, out int level))
            {
                // zoneChild 하위에 TMP 오브젝트 찾기 (예: 이름 "TMP")
                TextMeshPro tmp = zoneChild.GetComponentInChildren<TextMeshPro>();
                if (tmp != null)
                {
                    tmp.text = $"적정레벨 {level}";
                }
                else
                {
                    Debug.LogWarning($"{zoneChild.name} 하위에 TMP 컴포넌트가 없습니다.");
                }
            }
            else
            {
                Debug.LogWarning($"{zoneChild.name} 이름에서 레벨 추출 실패");
            }
        }
    }

    void Update()
    {
        // player 위치가 어떤 zoneChild 2D Sprite위에 있는지 확인
        Vector3 playerPos = player.position;

        foreach (Transform zoneChild in levelZone)
        {
            // 2D Collider (예: BoxCollider2D) 확인
            Collider2D collider = zoneChild.GetComponent<Collider2D>();
            if (collider != null)
            {
                if (collider.OverlapPoint(playerPos))
                {
                    Debug.Log($"플레이어가 {zoneChild.name} 영역 내에 있습니다.");
                    int fieldLevel = int.Parse(zoneChild.name);
                    PlayerDataManager.instance.fieldLevel = fieldLevel;
                    // 필요시 추가 로직 여기에 작성
                }
            }
            else
            {
                Debug.LogWarning($"{zoneChild.name}에 Collider2D가 없습니다.");
            }
        }
    }
}