using UnityEngine;
using UnityEngine.SceneManagement;
using TMPro;
using System;
using UnityEngine.UI;
public class PlayerDataManager : MonoBehaviour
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
    
    [Header("플레이어 상태")]
    public int battlePoints = 30;

    [Header("UI 연결")]
    public GameObject gameOverPopup;
    public TextMeshProUGUI battlePointText;

    public TextMeshProUGUI lvText;
    public TextMeshProUGUI expText;
    
    public int level = 1;
    public int exp;           // 전체 누적 경험치 (옵션)
    public int currentExp;    // 현재 레벨에서 쌓인 경험치
    public int currentStatPoints;

    public int hp;
    public int attack;
    public int defense;
    public int spd;
    public int crit;

    public int bonusHp;
    public int bonusAttack;
    public int bonusDefense;
    public int bonusSpd;
    public int bonusCrit;

    public int fieldLevel;
    
    public static PlayerDataManager instance;
    public bool isGameOver;
    public int gainedCrystal=0;
    public void RefreshStat()
    {
        string publicId = GameManager.instance.userPublicId;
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
            attack = petStats.atk;
            defense = petStats.def;
            spd = petStats.spd;
            crit = petStats.crit;
            hp = petStats.hp;
        }
        else
        {
            Debug.Log(response);
        }
    }
    
    public GameObject statPanel;
    public void OpenStatPanel()
    {
        statPanel.SetActive(true);
    }
    
    void Awake()
    {
        if (instance == null)
        {
            instance = this;
        }
        else
        {
            Destroy(gameObject); // 중복 인스턴스가 있으면 파괴
        }
    }

    private void Start()
    {
        string publicId = GameManager.instance.userPublicId;
        int petId = GameManager.instance.selectedPetId;
        string endpoint = $"pets/{publicId}/stats/{petId}"; // petId 1 고정

        StartCoroutine(ApiHelper.GetRequest(endpoint, OnApiResponse));
        if (gameOverPopup != null)
        {
            gameOverPopup.SetActive(false);
        }
        UpdateBattlePointUI();
        UpdateLevelUI();
    }

    public void UpdateBattlePointUI()
    {
        if (battlePointText != null)
            battlePointText.text = "배틀포인트: " + battlePoints;
    }

    public void UpdateLevelUI()
    {
        lvText.text = level.ToString();
        expText.text = $"{currentExp} / {GetExpToLevelUp(level)}";
        // 레벨과 경험치 UI가 필요하면 여기에 갱신 로직 추가
        // 예: levelText.text = "Level: " + level;
        // 예: expText.text = $"EXP: {currentExp} / {GetExpToLevelUp(level)}";
    }

    public void OnBattleWin()
    {
        battlePoints -= 1;
        UpdateBattlePointUI();
        if (battlePoints <= 0)
        {
            isGameOver = true;
        }
    }

    public void OnBattleLost()
    {
        battlePoints -= 3;
        UpdateBattlePointUI();
        Debug.Log($"패배... 배틀 포인트 3 감소. 남은 포인트: {battlePoints}");

        if (battlePoints <= 0)
        {
            isGameOver = true;
        }
    }



    public void GoToMainMenu()
    {
        SceneManager.LoadScene("MainScene");
    }

    /// <summary>
    /// 레벨업에 필요한 경험치 계산 (레벨 별로 증가)
    /// </summary>
    public int GetExpToLevelUp(int level)
    {
        return 100 * level * level; // 예: 1레벨->100, 2레벨->400, 3레벨->900 ...
    }

    /// <summary>
    /// 경험치 획득 후 호출 (예: 전투 승리 보상)
    /// 경험치 누적 후 레벨업 체크
    /// </summary>
    public void AddExp(int amount)
    {
        currentExp += amount;
        exp += amount; // 누적 경험치 증가 (옵션)

        while (currentExp >= GetExpToLevelUp(level))
        {
            currentExp -= GetExpToLevelUp(level);
            LevelUp();
        }

        UpdateLevelUI();
    }

    private void LevelUp()
    {
        level++;
        currentStatPoints += 5; // 레벨업 보상 스탯포인트 5점 추가
        
        Debug.Log($"레벨업! 현재 레벨: {level}, 획득 스탯포인트: {currentStatPoints}");
    }
    

}
