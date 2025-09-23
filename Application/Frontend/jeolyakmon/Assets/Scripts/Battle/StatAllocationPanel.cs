using TMPro;
using System;
using UnityEngine;
using UnityEngine.UI;

public class StatAllocationPanel : MonoBehaviour
{
    public PlayerDataManager playerDataManager;
    
    public int[] baseStats = new int[5];       // 실제 스탯: HP, ATK, DEF, SPD, LUK
    public int[] expectedStats = new int[5];   // 임시 배분 표시용
    public int[] allocatedTmp = new int[5];    // 지금 임시로 할당한 수치

    private void Start()
    {
        int statPoint=playerDataManager.statPoint;
        
    }

    public void OnHalfClicked(int statIndex)
    {
        int half = statPoint / 2;
        allocatedTmp[statIndex] += half;
        statPoint -= half;
        expectedStats[statIndex] = baseStats[statIndex] + allocatedTmp[statIndex];
        RefreshUI();
    }

    public void OnFullClicked(int statIndex)
    {
        allocatedTmp[statIndex] += statPoint;
        expectedStats[statIndex] = baseStats[statIndex] + allocatedTmp[statIndex];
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

    public void OnConfirm()
    {
        for (int i = 0; i < baseStats.Length; ++i)
        {
            baseStats[i] += allocatedTmp[i];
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
            expectedStats[statIndex] = baseStats[statIndex] + allocatedTmp[statIndex];
            RefreshUI();
        }
    }
    // 아래 RefreshUI() : UI 표시 갱신 (수치, expected 등)
}
