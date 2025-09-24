using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
public class AccumulatedSaving : MonoBehaviour
{
    [Serializable]
    public class TotalSavingResponseDTO
    {
        public int totalSaving;
    }

    public TextMeshProUGUI savingText;
    private TotalSavingResponseDTO totalSavingResponse;
    private bool isReady = false;
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        RequestTotalSaving();
    }

    private void OnEnable()
    {
        RequestTotalSaving();
    }

    // Update is called once per frame
    public void RequestTotalSaving()
    {
        isReady = false;
        string endpoint = $"reports/{GameManager.instance.uuid}/totalSaving"; // 경로 소문자 일치

        StartCoroutine(ApiHelper.GetRequest(endpoint, (json, success) =>
        {
            if (success)
            {
                totalSavingResponse = JsonUtility.FromJson<TotalSavingResponseDTO>(json);
                isReady = true;
                Debug.Log($"Total Saving 수신 완료: {totalSavingResponse.totalSaving}");
                // 예) totalSavingResponse.totalSaving 값을 활용하는 함수 호출
                savingText.text = totalSavingResponse.totalSaving.ToString()+"원";
            }
            else
            {
                Debug.LogError("Total Saving 정보 수신 실패: " + json);
            }
        }));
    }

    private int ExtractAppropriateLevelFromSaving(int totalSaving)
    {
        // totalSaving 값을 적정 레벨로 변환하는 로직 필요 (예: 레벨 = totalSaving / 1000)
        return totalSaving / 1000; 
    }
}
