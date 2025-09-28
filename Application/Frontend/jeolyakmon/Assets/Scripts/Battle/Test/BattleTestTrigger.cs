using System;
using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using System.Collections.Generic;
using Random = UnityEngine.Random;

public class BattleTestTrigger : MonoBehaviour
{
    public AutoBattleSystem autoBattleSystem;
    public PlayerDataManager playerDataManager;
    // 테스트할 몬스터 데이터 배열 또는 리스트 (에디터에서 연결)
    public List<MonsterData> allMonsterDataList;

    // 플레이어 스탯 등 기존 변수들
    private PetStatsResponseDTO playerServerStats;
    private bool isReady = false;

    public GameObject battleReadyPopup;
    public GameObject battlePanel;

    // 현재 선택된 몬스터 데이터
    public MonsterData testMonsterData;

    public PlayerController playerController;
    void Start()
    {
        RequestPlayerStats();
    }

    private void OnEnable()
    {
        RequestPlayerStats();
    }
    
    public void RequestPlayerStats()
    {
        isReady = false;
        int petId = GameManager.instance.selectedPetId;
        string endpoint = $"pets/{GameManager.instance.userPublicId}/stats/{petId}";

        StartCoroutine(ApiHelper.GetRequest(endpoint, (json, success) =>
        {
            if (success)
            {
                playerServerStats = JsonUtility.FromJson<PetStatsResponseDTO>(json);
                isReady = true;
                Debug.Log("플레이어 스탯 수신 완료.");
                SelectMonsterBasedOnLevel(ExtractAppropriateLevelFromPlayerStats());
            }
            else
            {
                Debug.LogError("플레이어 스탯 정보 수신 실패: " + json);
            }
        }));
    }

    private int ExtractAppropriateLevelFromPlayerStats()
    {
        // 예를 들어 playerDataManager 내에 level 필드가 있다고 가정
        return playerDataManager != null ? playerDataManager.fieldLevel : 1;
    }

    /// <summary>
    /// 적정레벨에 따라 몬스터를 필터링하고 랜덤 선택 후 testMonsterData에 세팅
    /// </summary>
    /// <param name="playerLevel"></param>
    private void SelectMonsterBasedOnLevel(int playerLevel)
    {
        // 적정 레벨과 가까운 몬스터 필터 (예: ±20 레벨 범위 내 몬스터들)
        List<MonsterData> filteredMonsters = allMonsterDataList.FindAll(m =>
        {
            // 몬스터 이름이나 maxHp, attack 등으로 레벨 판별 가능
            // 여기서는 임의로 monsterName에 숫자 레벨 포함 가정
            if (int.TryParse(m.monsterName, out int monsterLevel))
            {
                Debug.Log("몬스터를 찾았습니다. 몬스터의 레벨"+monsterLevel);
                return Mathf.Abs(monsterLevel - PlayerDataManager.instance.fieldLevel) <= 20;
            }
            
            return false;
        });

        if (filteredMonsters.Count == 0)
        {
            Debug.LogWarning("해당 레벨대에 맞는 몬스터가 없습니다. 기본 몬스터 할당.");
            testMonsterData = allMonsterDataList[0]; // 기본 선택
        }
        else
        {
            int randIndex = Random.Range(0, filteredMonsters.Count);
            testMonsterData = filteredMonsters[randIndex];
        }
    }

    public void TriggerBattle()
    {

        // 매 배틀 호출 시 즉시 몬스터 재선택
        SelectMonsterBasedOnLevel(ExtractAppropriateLevelFromPlayerStats());
        
        if (!isReady)
        {
            Debug.LogError("아직 플레이어 스탯을 받아오지 못했습니다.");
            return;
        }
        if (autoBattleSystem == null)
        {
            Debug.LogError("AutoBattleSystem이 연결되지 않았습니다.");
            return;
        }
        if (testMonsterData == null)
        {
            Debug.LogError("테스트할 몬스터 데이터가 없습니다.");
            return;
        }
        //플레이어 멈춰야됨
        if (playerController != null)
        {
            playerController.StopMovement();  // 이동 정지 호출
        }
        StartCoroutine(ShowBattlePopupAndWait());
    }

    private IEnumerator ShowBattlePopupAndWait()
    {
        battleReadyPopup.SetActive(true);

        bool inputReceived = false;
        while (!inputReceived)
        {
            if (UnityEngine.InputSystem.Mouse.current != null && UnityEngine.InputSystem.Mouse.current.leftButton.wasPressedThisFrame)
                inputReceived = true;
            else if (UnityEngine.InputSystem.Touchscreen.current != null && UnityEngine.InputSystem.Touchscreen.current.primaryTouch.press.wasPressedThisFrame)
                inputReceived = true;

            yield return null;
        }

        battleReadyPopup.SetActive(false);
        battlePanel.SetActive(true);

        autoBattleSystem.StartAutoBattle(playerServerStats, testMonsterData);
        
        if (playerController != null)
        {
            playerController.ResumeMovement();  // 이동 재개 호출
        }
    }
}
