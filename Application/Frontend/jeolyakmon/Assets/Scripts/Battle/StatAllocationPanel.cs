using TMPro;
using System;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;

public class StatAllocationPanel : MonoBehaviour
{
    public AutoBattleSystem  autoBattleSystem;
    
    public PlayerDataManager playerDataManager;
    [HideInInspector]
    public int[] baseStats = new int[5];       // 실제 스탯: HP, ATK, DEF, SPD, LUK
    [HideInInspector]
    public int[] expectedStats = new int[5];   // 임시 배분 표시용
    [HideInInspector]
    public int[] allocatedTmp = new int[5];    // 지금 임시로 할당한 수치

    public Button[] fullButtons= new Button[5];
    public Button[] halfButtons= new Button[5];
    public Button[] statButtons= new Button[5];
    
    public Button okButton;
    public Button cancelButton;
    public Button returnButton;
    
    public TextMeshProUGUI[] expectedStatsText = new TextMeshProUGUI[5];
    public TextMeshProUGUI[] allocatedStatsText = new TextMeshProUGUI[5];

    public TextMeshProUGUI statText;

    private int statPoint;
    
    private void Start()
    {
        statPoint = playerDataManager.currentStatPoints;

        baseStats[0] = playerDataManager.hp;
        baseStats[1] = playerDataManager.attack;
        baseStats[2] = playerDataManager.defense;
        baseStats[3] = playerDataManager.spd;
        baseStats[4] = playerDataManager.crit;

        // expectedStats, allocatedTmp 초기화
        for (int i = 0; i < baseStats.Length; i++)
        {
            expectedStats[i] = baseStats[i];
            allocatedTmp[i] = 0;
        }
        
        
        // Half 버튼 클릭 이벤트 연결
        for (int i = 0; i < halfButtons.Length; i++)
        {
            int index = i;
            halfButtons[i].onClick.AddListener(() => OnHalfClicked(index));
        }

        // Full 버튼 클릭 이벤트 연결
        for (int i = 0; i < fullButtons.Length; i++)
        {
            int index = i;
            fullButtons[i].onClick.AddListener(() => OnFullClicked(index));
        }

        // statButtons 길게 누르기 이벤트 연결 - HoldButtonHandler 컴포넌트 추가 및 설정
        for (int i = 0; i < statButtons.Length; i++)
        {
            int index = i;
            HoldButtonHandler holdHandler = statButtons[i].gameObject.AddComponent<HoldButtonHandler>();
            holdHandler.statIndex = index;
            holdHandler.statAllocationPanel = this;
        }
        
        okButton.onClick.AddListener(OnConfirm);
        cancelButton.onClick.AddListener(OnCancel);
        returnButton.onClick.AddListener(OnReturn);
        RefreshUI();
        
        // 버튼 배열 null 체크 예시
        for (int i = 0; i < fullButtons.Length; i++)
        {
            if (fullButtons[i] == null)
                Debug.LogWarning($"fullButtons[{i}]가 할당되지 않았습니다.");
        }
    }

    private void OnEnable()
    {
        statPoint = playerDataManager.currentStatPoints;
        RefreshUI();
    }

    public void OnHalfClicked(int statIndex)
    {
        int half = statPoint / 2;
        allocatedTmp[statIndex] += half;
        statPoint -= half;
        expectedStats[statIndex] = allocatedTmp[statIndex];
        RefreshUI();
    }

    public void OnFullClicked(int statIndex)
    {
        allocatedTmp[statIndex] += statPoint;
        expectedStats[statIndex] = allocatedTmp[statIndex];
        statPoint = 0;
        RefreshUI();
    }

    public void OnCancel()
    {
        for (int i = 0; i < allocatedTmp.Length; ++i)
        {
            statPoint += allocatedTmp[i];
            allocatedTmp[i] = 0;
            expectedStats[i] = baseStats[i];
        }
        RefreshUI();
    }

    public void OnReturn()
    {
        RefreshUI();
        this.gameObject.SetActive(false);
    }

    public void OnConfirm()
    {
        for (int i = 0; i < baseStats.Length; ++i)
        {
            baseStats[i] += allocatedTmp[i];
            playerDataManager.currentStatPoints-=allocatedTmp[i];
            allocatedTmp[i] = 0;
            expectedStats[i] = baseStats[i];
        }
        RefreshUI();
    }

    // 누르고 있을 때 이벤트: 1씩 할당
    public void OnStatButtonHold(int statIndex)
    {
        if (statPoint > 0)
        {
            allocatedTmp[statIndex] += 1;
            statPoint -= 1;
            expectedStats[statIndex] = allocatedTmp[statIndex];
            RefreshUI();
        }
    }

    public void RefreshUI()
    {
        for (int i = 0; i < baseStats.Length; i++)
        {
            expectedStatsText[i].text = baseStats[i].ToString();
            allocatedStatsText[i].text = allocatedTmp[i].ToString();
            allocatedStatsText[i].color = new Color32(173, 216, 230, 255);
            //
            
        }

        playerDataManager.bonusHp = expectedStats[0];
        playerDataManager.bonusAttack = expectedStats[1];
        playerDataManager.bonusDefense = expectedStats[2];
        playerDataManager.bonusSpd=expectedStats[3];
        playerDataManager.bonusCrit=expectedStats[4];
        
        statText.text = $"Stat Points: {statPoint}";

        // Half 버튼 활성화 조건
        foreach (var btn in halfButtons)
        {
            btn.interactable = statPoint > 0;
        }

        // Full 버튼 활성화 조건
        foreach (var btn in fullButtons)
        {
            btn.interactable = statPoint > 0;
        }

        // OK/Cancel 버튼 활성화 조건
        bool hasAllocation = false;
        for (int i = 0; i < allocatedTmp.Length; i++)
        {
            if (allocatedTmp[i] > 0)
            {
                hasAllocation = true;
                break;
            }
        }
        okButton.interactable = hasAllocation;
        cancelButton.interactable = hasAllocation;
    }
}
