using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class PetCreationManager : MonoBehaviour
{
    // "펫과 지갑 생성이 모두 완료되었습니다"를 알리는 이벤트
    public static event Action OnCreationProcessComplete;
    
    [Header("UI Elements")]
    public TMP_InputField petNameInputField; // 펫 이름을 입력받는 UI InputField
    public Button confirmButton;             // 확인 버튼

    [Header("API Settings")]
    [SerializeField]
    private string publicId;
    private const string PET_SPECIES = "물속성 절약몬"; // 펫 종류 하드코딩

    // --- 데이터 구조 정의 ---

    // POST /api/pets/{publicId} Request Body
    [Serializable]
    private class PetCreateRequest
    {
        public string name;
        public string species;
    }

    // GET /api/pets/{publicId} Response
    [Serializable]
    public class PetData
    {
        public int id;
        public string name;
        public string species;
        // 필요한 다른 필드들...
    }
    
    // POST /api/wallets Request Body
    [Serializable]
    private class WalletCreateRequest
    {
        public string publicId;
    }


    void Start()
    {
        // GameManager에서 userPublicId 가져오기
        publicId = GameManager.instance.userPublicId;
        
        // 확인 버튼에 리스너 연결
        if (confirmButton != null)
        {
            confirmButton.onClick.AddListener(OnConfirmButtonClicked);
        }
    }
    
    private void OnConfirmButtonClicked()
    {
        string petName = petNameInputField.text;
        if (string.IsNullOrEmpty(petName))
        {
            Debug.LogWarning("펫 이름을 입력해주세요.");
            return;
        }

        // 전체 생성 프로세스 시작
        StartCoroutine(CreatePetAndWalletFlow(petName));
        
    }

    // 1. 펫 생성 -> 2. 펫 조회 및 ID 저장 -> 3. 지갑 생성 순서로 진행되는 코루틴
    private IEnumerator CreatePetAndWalletFlow(string petName)
    {
        // --- 1. 펫 생성 (POST) ---
        string createPetEndpoint = $"pets/{publicId}";
        PetCreateRequest petRequestBody = new PetCreateRequest
        {
            name = petName,
            species = PET_SPECIES
        };
        string petJsonBody = JsonUtility.ToJson(petRequestBody);

        yield return StartCoroutine(ApiHelper.PostRequest(createPetEndpoint, petJsonBody, OnPetCreated));
    }

    // 펫 생성 콜백
    private void OnPetCreated(string response, bool success)
    {
        if (!success)
        {
            Debug.LogError("펫 생성 실패: " + response);
            return;
        }
        Debug.Log("펫 생성 성공! 펫 목록 조회를 시작합니다.");
        
        // --- 2. 펫 정보 조회 (GET) ---
        string getPetsEndpoint = $"pets/{publicId}";
        StartCoroutine(ApiHelper.GetRequest(getPetsEndpoint, OnPetsReceived));
    }

    // 펫 정보 조회 콜백
    private void OnPetsReceived(string json, bool success)
    {
        if (!success)
        {
            Debug.LogError("펫 정보 조회 실패: " + json);
            return;
        }

        try
        {
            PetData[] pets = JsonHelper.FromJson<PetData>(json);
            if (pets != null && pets.Length > 0)
            {
                // --- 3. petId 저장 ---
                int firstPetId = pets[0].id;
                GameManager.instance.selectedPetId = firstPetId;
                Debug.Log($"펫 ID 저장 완료: {GameManager.instance.selectedPetId}. 이제 지갑 생성을 시작합니다.");
                OnCreationProcessComplete?.Invoke();
                // --- 4. 지갑 생성 (POST) ---
                StartCoroutine(CreateWallet());
            }
            else
            {
                Debug.LogWarning("조회된 펫 정보가 없습니다.");
            }
        }
        catch (Exception e)
        {
            Debug.LogError("펫 정보 JSON 파싱 실패: " + e.Message);
        }
    }
    
    // 지갑 생성 코루틴
    private IEnumerator CreateWallet()
    {
        string createWalletEndpoint = "wallets";
        WalletCreateRequest walletRequestBody = new WalletCreateRequest
        {
            publicId = this.publicId
        };
        string walletJsonBody = JsonUtility.ToJson(walletRequestBody);
        
        yield return StartCoroutine(ApiHelper.PostRequest(createWalletEndpoint, walletJsonBody, OnWalletCreated));
    }

    // 지갑 생성 콜백
    private void OnWalletCreated(string response, bool success)
    {
        if (!success)
        {
            Debug.LogError("지갑 생성 실패: " + response);
            this.gameObject.SetActive(false);
            return;
        }
        Debug.Log("지갑 생성 성공! 모든 과정이 완료되었습니다. 응답: " + response);
        //UIController.instance.w
        UIController.instance.walletPanel.GetComponent<WalletViewer>().RefreshWallet();
        this.gameObject.SetActive(false);
        
    }
    
    void OnDestroy()
    {
        if (confirmButton != null)
        {
            confirmButton.onClick.RemoveListener(OnConfirmButtonClicked);
        }
    }
}
