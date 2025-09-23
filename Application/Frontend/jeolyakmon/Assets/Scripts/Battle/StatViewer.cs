using System;
using TMPro;
using UnityEngine;

public class StatViewer : MonoBehaviour
{
    [Serializable]
    public class PetStatsResponse
    {
        public int petId;
        public int hp;
        public int atk;
        public int def;
        public int spd;
        public int crit;
        public string updatedAt;
    }
    public TextMeshProUGUI hpText;
    public TextMeshProUGUI atkText;
    public TextMeshProUGUI defText;
    public TextMeshProUGUI spdText;
    public TextMeshProUGUI critText;
    private void Start()
    {
        string publicId = GameManager.instance.uuid;
        int petId = GameManager.instance.selectedPetId;
        string endpoint = $"pets/{publicId}/stats/{petId}"; // petId 1 고정

        StartCoroutine(ApiHelper.GetRequest(endpoint, OnApiResponse));
    }

    private void OnApiResponse(string response, bool success)
    {
        if (success)
        {
            // JSON을 PetStatsResponse 객체로 변환
            PetStatsResponse petStats = JsonUtility.FromJson<PetStatsResponse>(response);
            
            // TextMeshProUGUI에 출력할 내용 구성
            string displayText = $"Pet ID: {petStats.petId}\n" +
                                 $"HP: {petStats.hp}\n" +
                                 $"ATK: {petStats.atk}\n" +
                                 $"DEF: {petStats.def}\n" +
                                 $"SPD: {petStats.spd}\n" +
                                 $"CRIT: {petStats.crit}\n" +
                                 $"Updated At: {petStats.updatedAt}";

            // UI에 텍스트 적용 (메인 스레드에서 실행됨)
            hpText.text = petStats.hp.ToString();
            atkText.text = petStats.atk.ToString();
            defText.text = petStats.def.ToString();
            spdText.text = petStats.spd.ToString();
            critText.text = petStats.crit.ToString();
        }
        else
        {
            hpText.text = "Failed to load pet stats: " + response;
        }
    }
    public void RefreshStat()
    {
        string publicId = GameManager.instance.uuid;
        string endpoint = $"pets/{publicId}/stats/1"; // petId 1 고정
        StartCoroutine(ApiHelper.GetRequest(endpoint, OnApiResponse));
    }
}
