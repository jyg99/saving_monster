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
    void Awake()
    {
        // PetCreationManager의 이벤트에 'RefreshStat' 메서드를 구독(등록)
        PetCreationManager.OnCreationProcessComplete += RefreshStat;
    }
    void OnDestroy()
    {
        // 씬이 파괴될 때 구독 해제 (메모리 누수 방지)
        PetCreationManager.OnCreationProcessComplete -= RefreshStat;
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
        string publicId = GameManager.instance.userPublicId;
        // 이제 selectedPetId 대신 PetCreationManager가 설정한 petId를 사용합니다.
        int petId = GameManager.instance.selectedPetId; 

        // petId가 유효한지 확인 (초기값 0이 아닌지)
        if (petId <= 0)
        {
            Debug.LogWarning("아직 유효한 petId가 설정되지 않았습니다. 스탯 요청을 중단합니다.");
            return;
        }

        Debug.Log($"{petId}번 펫의 스탯 정보를 요청합니다.");
        string endpoint = $"pets/{publicId}/stats/{petId}";
        StartCoroutine(ApiHelper.GetRequest(endpoint, OnApiResponse));
    }
}
