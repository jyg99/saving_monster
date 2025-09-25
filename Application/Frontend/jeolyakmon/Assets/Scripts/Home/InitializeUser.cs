using System;
using System.Collections;
using UnityEngine;

public class InitializeUser : MonoBehaviour
{
    [System.Serializable]
    public class WalletDto
    {
        public int userId;
        public int gameCash;
        public int crystal;
    }

    [SerializeField] private GameObject petCreatePanel;
    [SerializeField]  private StatViewer statViewer;
    private void Start()
    {
        string publicId = GameManager.instance.userPublicId;
        StartCoroutine(LoadWalletAndProceed(publicId));
    }

    public IEnumerator LoadWalletAndProceed(string publicId)
    {
        string endpoint = $"wallets/{publicId}";
        yield return ApiHelper.GetRequest(endpoint, (response, isSuccess) =>
        {
            if (!isSuccess)
            {
                // 에러 처리 (네트워크 문제 등)
                ShowPetCreateScreen(); // 서버가 404/500 등인 경우에도 펫 생성 제안 가능
                return;
            }

            // JSON 파싱
            WalletDto wallet = JsonUtility.FromJson<WalletDto>(response);

            // 정상적인 지갑 데이터가 왔는지 판별
            if (wallet == null || (wallet.userId == 0 && wallet.gameCash == 0 && wallet.crystal == 0))
            {
                // 지갑이 없거나 빈 객체라면
                ShowPetCreateScreen();
            }
            else
            {
                // 지갑 있음 → 펫 스탯 로드
                StartCoroutine(LoadPetAndStat(publicId));
            }
        });
    }

// 보여주기용 함수 예시
    void ShowPetCreateScreen()
    {
        // 펫 생성 창 오픈 관련 코드
        petCreatePanel.SetActive(true);
        
    }

    [Serializable]
    public class Pet
    {
        public int id;
        public int userId;
        public string name;
        public string species;
        // ...
    }

    public IEnumerator LoadPetAndStat(string publicId)
    {
        string endpoint = $"pets/{publicId}";
        yield return ApiHelper.GetRequest(endpoint, (response, isSuccess) =>
        {
            if (!isSuccess)
            {
                Debug.LogError("펫 조회 실패: " + response);
                return;
            }

            // 배열 파싱을 위해 JsonHelper 또는 MiniJSON 추천
            Pet[] pets = JsonHelper.FromJson<Pet>(response);
            if (pets == null || pets.Length == 0)
            {
                Debug.LogWarning("펫 데이터 없음");
                // (필요하면 펫 생성 창 띄우기)
                return;
            }

            // id가 가장 작은 펫 찾기
            Pet minPet = pets[0];
            foreach (var pet in pets)
            {
                if (pet.id < minPet.id)
                    minPet = pet;
            }

            // ---> 여기서 petId를 GameManager에 저장!
            GameManager.instance.selectedPetId = minPet.id;
            statViewer.RefreshStat();
        });
    }
    


    
}
