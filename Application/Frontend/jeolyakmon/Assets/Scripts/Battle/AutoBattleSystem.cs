using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using DG.Tweening;
public class AutoBattleSystem : MonoBehaviour
{
    public UnitController playerUnit;
    public UnitController monsterUnit;
    public GameObject resultWindow;
    public GameObject battleWindow;
    public GameObject dialogWindow;
    public ResultWindowController resultWindowController;
    

    public GameObject uiPanel;
    public GameObject player;
    public TextMeshProUGUI rewardCrystalText;
    public TextMeshProUGUI rewardExpText;
    public TextMeshProUGUI rewardLevelText;
    public GameObject clearPanel;
    public GameObject defeatPanel;
    public GameObject battlePanel;
    public GameObject gameOverPanel;
    [Header("UI References")]
    public TextMeshProUGUI battleLogText; // 인스펙터에서 LogText 연결

    public WalletViewer walletViewer;
    public PlayerDataManager playerDataManager;
    // VFX & SFX
    [Header("VFX and SFX")]
    public GameObject playerAttackVFXPrefab;
    public AudioClip playerAttackSFX;
    public GameObject monsterAttackVFXPrefab;
    public AudioClip monsterAttackSFX;
    private AudioSource audioSource;
    public RectTransform vfxParent;
    public RectTransform monsterParent;
    public Canvas uiCanvas; // UI 캔버스 참조 추가 (Inspector에 연결)
    public GameObject enemyHPbar;
    public StatAllocationPanel  statAllocationPanel;
    //
    //최종 스탯은 스탯업글패널에서 가져오기
    //
    private GameObject spawnedMonsterUI;
    public RectTransform monsterPos;
    private bool isBattling = false;
    
    private int levelBeforeBattle;
    
    private bool isGameOver = false;
    
    public void StartAutoBattle(PetStatsResponseDTO playerServerStats, MonsterData monsterData)
    {
        if (isBattling) return;
        battleWindow.SetActive(true);
        enemyHPbar.SetActive(true);
        levelBeforeBattle = playerDataManager.level;
        Debug.Log($"전투 시작 전 레벨: {levelBeforeBattle}");
        // 로그 텍스트 초기화
        battleLogText.text = ""; 

        playerUnit.SetupAsPlayer(playerServerStats);
        monsterUnit.SetupAsMonster(monsterData);

        // 몬스터 프리팹을 UI 캔버스 하위에 생성
        if (monsterData.monsterPrefab != null && uiCanvas != null)
        {
            spawnedMonsterUI = Instantiate(monsterData.monsterPrefab, uiCanvas.transform);
            // 위치, 크기 조정 필요 시 여기서 수행
            RectTransform rt = spawnedMonsterUI.GetComponent<RectTransform>();
            if (rt != null)
            {
                rt.anchoredPosition = monsterPos.anchoredPosition; // 중앙에 위치시키기 예시
                rt.localScale = Vector3.one;
            }
        }
        
        StartCoroutine(BattleRoutine(monsterData.monsterName));
    }

    //public void ShowBattle()
    //{
    //battleWindow.SetActive(true);
    //}
    
    private IEnumerator BattleRoutine(string monsterName)
    {
        isBattling = true;
        dialogWindow.SetActive(true);
        yield return ShowMessage($"전투 시작! 상대: {monsterName}", 0.5f);

        while (playerUnit.IsAlive() && monsterUnit.IsAlive())
        {
            // --- 플레이어 턴 ---
            yield return ShowMessage("플레이어의 턴!", 0.2f);
            // 플레이어 공격 VFX/SFX 실행
            PlayVFXAndSFX(playerAttackVFXPrefab, playerAttackSFX,0);
            //print(playerDataManager.attack);
            //print(playerDataManager.bonusAttack);
            int playerDamage = playerDataManager.attack+playerDataManager.bonusAttack;
            int playerCrit=playerDataManager.crit+playerDataManager.bonusCrit;
            if (playerCrit >= 100) playerCrit = 100;
            bool isCritHit=false;
            float roll = UnityEngine.Random.Range(0f, 100f);
            if(roll<playerCrit) isCritHit = true;
            if (isCritHit)
            {
                playerDamage= (int)(playerDamage*1.5);
                //crit effect
                monsterUnit.TakeDamage(playerDamage);
            }
            else monsterUnit.TakeDamage(playerDamage);
            
            // 데미지 메시지를 잠시 보여줌
            yield return ShowMessage($"몬스터에게 {playerDamage}의 데미지!", 0.3f);

            if (!monsterUnit.IsAlive()) break;

            // --- 몬스터 턴 ---
            yield return ShowMessage("몬스터의 턴!", 0.2f);
            PlayVFXAndSFX(monsterAttackVFXPrefab, monsterAttackSFX,1);
            int monsterDamage = Mathf.Max(0, monsterUnit.Attack - playerDataManager.defense-playerDataManager.bonusDefense);
            if (monsterDamage == 0) monsterDamage = 1; //최소데미지
            playerUnit.TakeDamage(monsterDamage);
            
            yield return ShowMessage($"플레이어에게 {monsterDamage}의 데미지!", 0.3f);
        }
        isBattling = false;
        HandleBattleResult();
    }
    
    

    private void PlayVFXAndSFX(GameObject vfxPrefab, AudioClip sfxClip,int mode)
    {
        if (mode == 0) //플레이어의 공격
        {
            if (vfxPrefab != null && vfxParent != null)
            {
                GameObject vfx = Instantiate(vfxPrefab, uiCanvas.transform);
                RectTransform rt = vfx.GetComponent<RectTransform>();
                if (rt != null)
                {
                    // 몬스터 UI 위치에 맞추기 (monsterPos는 RectTransform)
                    rt.anchoredPosition = monsterPos.anchoredPosition;
                    rt.localScale = Vector3.one*8;
                }
                Destroy(vfx, 0.5f);
            }
            spawnedMonsterUI.GetComponent<RectTransform>().DOShakeAnchorPos(0.3f);
            if (sfxClip != null)
            {
                audioSource.PlayOneShot(sfxClip);
            }
        }
        else if (mode == 1) //몬스터의 공격
        {
            if (vfxPrefab != null && vfxParent != null)
            {
                GameObject vfx = Instantiate(vfxPrefab,  uiCanvas.transform);
                RectTransform rt = vfx.GetComponent<RectTransform>();
                if (rt != null)
                {
                    rt.anchoredPosition = vfxParent.anchoredPosition;
                    rt.localScale = Vector3.one * 4;
                }
                Destroy(vfx, 0.3f);
            }

            if (sfxClip != null)
            {
                audioSource.PlayOneShot(sfxClip);
            }
        }
        
    }

    private void HandleBattleResult()
    {
        dialogWindow.SetActive(false);
        // 배틀포인트 0 이하 확인
        
        
        
        // 몬스터 UI 제거
        if (spawnedMonsterUI != null)
        {
            Destroy(spawnedMonsterUI);
            //체력바도 같이 false
            enemyHPbar.SetActive(false);
            spawnedMonsterUI = null;
        }
        
        if (!monsterUnit.IsAlive())
        {
            if (playerDataManager != null)
            {
                int expGained = monsterUnit.monsterStats.expGained;
                playerDataManager.AddExp(expGained);
            }
            
            int crystalGained = monsterUnit.monsterStats.crystalYield;
            rewardCrystalText.text = crystalGained.ToString();
            int levelAfterBattle = playerDataManager.level;
            int leveledUp = levelAfterBattle - levelBeforeBattle;

            rewardExpText.text = monsterUnit.monsterStats.expGained.ToString();                // 획득 경험치 표시
            rewardLevelText.text = $"+{leveledUp}"; 
            // 최종 결과 메시지를 보여주고 결과 창 열기
            StartCoroutine(ShowFinalResult($"승리! 크리스탈 {crystalGained}개 획득!", true, crystalGained));
            
        }
        else
        {
            defeatPanel.SetActive(true);
            //패배 시 켜지는 윈도우
            StartCoroutine(ShowFinalResult("패배... 플레이어가 쓰러졌습니다.", false, 0));
        }
        // 결과 창 띄워주기
    }
    
    private IEnumerator ShowMessage(string message, float duration)
    {
        battleLogText.text = message;
        yield return new WaitForSeconds(duration);
    }

    /// <summary>
    /// 최종 결과 메시지를 표시하고 결과 창을 처리하는 코루틴
    /// </summary>
    ///
    ///
    
    private IEnumerator ShowFinalResult(string message, bool isVictory, int crystalAmount)
    {
     
        battleLogText.text = message;
        yield return new WaitForSeconds(0.5f); // 최종 메시지를 잠시 보여줌

        if (isVictory)
        {
            //battleWindow.SetActive(false);
            //resultWindowController.ShowVictory(crystalAmount); 
            PlayerDataManager.instance.gainedCrystal+=crystalAmount;
            clearPanel.SetActive(true);
            string endpoint = $"wallets/{GameManager.instance.userPublicId}/crystal/increase";

            // 요청 Body 예시: {"amount": crystalAmount}
            string jsonBody = JsonUtility.ToJson(new CrystalIncreaseRequest { amount = crystalAmount });
            playerDataManager.OnBattleWin();
            bool apiSuccess = false;
            yield return StartCoroutine(ApiHelper.PostRequest(endpoint, jsonBody, (response, success) =>
            {
                apiSuccess = success;
                if(!success)
                {
                    Debug.LogError("크리스탈 증가 API 실패: " + response);
                }
            }));

            if(apiSuccess)
            {
                //지갑 갱신
                walletViewer.RefreshWallet();
            }
            else
            {
                // API 실패 시 UI 처리 (필요시)
                Debug.LogWarning("크리스탈 증가 API 실패로 결과 창 미출력");
            }
            
        }
        else
        {
            if (playerDataManager != null)
            {
                playerDataManager.OnBattleLost();
            }
        }
        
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
        
        //터치 감지 시, 플레이어 살리고 ui살리기. 결과화면끄기,배틀패널끄기,인카운터 게이지 초기화
        resultWindow.SetActive(false);
        battlePanel.SetActive(false);
        player.SetActive(true);
        uiPanel.SetActive(true);
        
        if (PlayerDataManager.instance.isGameOver)
        {
            // 게임오버 패널 활성화
            gameOverPanel.SetActive(true);
            isGameOver = false; // 재사용시 초기화
        }
    }
    


    [Serializable]
    private class CrystalIncreaseRequest
    {
        public int amount;
    }
    
    
}
