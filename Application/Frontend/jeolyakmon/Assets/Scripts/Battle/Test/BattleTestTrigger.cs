using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
public class BattleTestTrigger : MonoBehaviour
{
    [Header("연결 대상")]
    [Tooltip("씬에 있는 AutoBattleSystem을 연결하세요.")]
    public AutoBattleSystem autoBattleSystem;

    [Header("테스트 데이터")]
    [Tooltip("전투를 테스트할 몬스터 데이터를 연결하세요.")]
    public MonsterData testMonsterData;
    [Header("API Config")]
    [Tooltip("api url 연결")]

    private PetStatsResponseDTO playerServerStats;
    private bool isReady = false; // 플레이어 스탯을 성공적으로 받아왔는지 여부

    public GameObject battleReadyPopup;
    public GameObject battlePanel;
    void Start()
    {
        // 이 스크립트가 시작되면 자동으로 플레이어 스탯을 요청합니다.
        RequestPlayerStats();
    }

    /// <summary>
    /// 서버에 플레이어 스탯을 요청합니다.
    /// </summary>
    public void RequestPlayerStats()
    {
        isReady = false;
        //string publicId = "4"; // 테스트용 임시 ID
        long petId = GameManager.instance.selectedPetId;
        
        string endpoint = $"pets/{GameManager.instance.uuid}/stats/{petId}";
        StartCoroutine(ApiHelper.GetRequest(endpoint, (json, success) => {
            if (success)
            {
                playerServerStats = JsonUtility.FromJson<PetStatsResponseDTO>(json);
                isReady = true;
                Debug.Log("플레이어 스탯 수신 완료. 이제 전투를 시작할 수 있습니다.");
            }
            else
            {
                Debug.LogError("플레이어 스탯 정보 수신 실패: " + json);
            }
        }));
    }

    /// <summary>
    /// UI 버튼이나 다른 이벤트에서 호출할 전투 시작 함수입니다.
    /// </summary>
    public void TriggerBattle()
    {
        if (!isReady) {
            Debug.LogError("아직 플레이어 스탯을 받아오지 못했습니다. 잠시 후 다시 시도해주세요.");
            return;
        }
        if (autoBattleSystem == null) {
            Debug.LogError("AutoBattleSystem이 연결되지 않았습니다.");
            return;
        }
        if (testMonsterData == null) {
            Debug.LogError("테스트할 몬스터 데이터가 연결되지 않았습니다.");
            return;
        }
        StartCoroutine(ShowBattlePopupAndWait());
    }
    
    private IEnumerator ShowBattlePopupAndWait()
    {
        battleReadyPopup.SetActive(true);

        bool inputReceived = false;
        while (!inputReceived)
        {
            // PC: 마우스 좌클릭 감지
            if (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame)
                inputReceived = true;
            // 모바일: 터치 감지
            else if (Touchscreen.current != null && Touchscreen.current.primaryTouch.press.wasPressedThisFrame)
                inputReceived = true;

            yield return null;
        }

        battleReadyPopup.SetActive(false);
        battlePanel.SetActive(true);
        
        autoBattleSystem.StartAutoBattle(playerServerStats, testMonsterData);
    }
}
