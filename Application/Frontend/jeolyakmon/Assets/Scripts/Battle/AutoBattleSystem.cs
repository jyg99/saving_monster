using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using System.Collections.Generic;

public class AutoBattleSystem : MonoBehaviour
{
    public UnitController playerUnit;
    public UnitController monsterUnit;
    public GameObject resultWindow;
    public GameObject battleWindow;
    
    public ResultWindowController resultWindowController;
    
    [Header("UI References")]
    public TextMeshProUGUI battleLogText; // 인스펙터에서 LogText 연결
    
    private bool isBattling = false;

    public void StartAutoBattle(PetStatsResponseDTO playerServerStats, MonsterData monsterData)
    {
        if (isBattling) return;

        // 로그 텍스트 초기화
        battleLogText.text = ""; 

        playerUnit.SetupAsPlayer(playerServerStats);
        monsterUnit.SetupAsMonster(monsterData);

        resultWindowController.gameObject.SetActive(false); // 결과 창 비활성화
        
        StartCoroutine(BattleRoutine(monsterData.monsterName));
    }

    //public void ShowBattle()
    //{
    //battleWindow.SetActive(true);
    //}
    
    private IEnumerator BattleRoutine(string monsterName)
    {
        isBattling = true;
        yield return ShowMessage($"전투 시작! 상대: {monsterName}", 1.0f);

        while (playerUnit.IsAlive() && monsterUnit.IsAlive())
        {
            // --- 플레이어 턴 ---
            yield return ShowMessage("플레이어의 턴!", 0.5f);
            
            int playerDamage = playerUnit.Attack;
            monsterUnit.TakeDamage(playerDamage);
            
            // 데미지 메시지를 잠시 보여줌
            yield return ShowMessage($"몬스터에게 {playerDamage}의 데미지!", 1.0f);

            if (!monsterUnit.IsAlive()) break;

            // --- 몬스터 턴 ---
            yield return ShowMessage("몬스터의 턴!", 0.5f);
            
            int monsterDamage = Mathf.Max(0, monsterUnit.Attack - playerUnit.Defense);
            playerUnit.TakeDamage(monsterDamage);
            
            yield return ShowMessage($"플레이어에게 {monsterDamage}의 데미지!", 1.0f);
        }
        isBattling = false;
        HandleBattleResult();
    }

    private void HandleBattleResult()
    {
        if (!monsterUnit.IsAlive())
        {
            int crystalGained = monsterUnit.monsterStats.crystalYield;
            
            // 최종 결과 메시지를 보여주고 결과 창 열기
            StartCoroutine(ShowFinalResult($"승리! 크리스탈 {crystalGained}개 획득!", true, crystalGained));
            
            
        }
        else
        {
            StartCoroutine(ShowFinalResult("패배... 플레이어가 쓰러졌습니다.", false, 0));
        }
    }
    
    private IEnumerator ShowMessage(string message, float duration)
    {
        battleLogText.text = message;
        yield return new WaitForSeconds(duration);
    }

    /// <summary>
    /// 최종 결과 메시지를 표시하고 결과 창을 처리하는 코루틴
    /// </summary>
    private IEnumerator ShowFinalResult(string message, bool isVictory, int crystalAmount)
    {
        battleLogText.text = message;
        yield return new WaitForSeconds(1.5f); // 최종 메시지를 잠시 보여줌

        if (isVictory)
        {
            resultWindowController.ShowVictory(crystalAmount);
        }
        else
        {
            // 패배 로직 (배틀 포인트 차감 등)
            if (PlayerDataManager.Instance != null)
            {
                PlayerDataManager.Instance.OnBattleLost();
            }
            // 패배 시 전투 창만 닫고, 별도 결과 창은 띄우지 않음
            battleWindow.SetActive(false);
        }
    }
}
