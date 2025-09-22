using UnityEngine;
using UnityEngine.SceneManagement;
using TMPro;
using UnityEngine.UI;
public class PlayerDataManager : MonoBehaviour
{
    // --- 싱글톤 구현 ---
    public static PlayerDataManager Instance { get; private set; }

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(this.gameObject);
            return;
        }
        Instance = this;
        DontDestroyOnLoad(this.gameObject);
    }
    // --- 싱글톤 끝 ---

    [Header("플레이어 상태")]
    public int battlePoints = 30;

    [Header("UI 연결")]
    public GameObject gameOverPopup; // 배틀 포인트 소진 시 띄울 팝업

    public TextMeshProUGUI battlePointText;

    void Start()
    {
        // 시작 시 팝업은 비활성화
        if (gameOverPopup != null)
        {
            // 팝업 내부의 버튼에 리스너를 추가하는 로직이 여기에 들어가면 좋음
            // 예: gameOverPopup.GetComponentInChildren<Button>().onClick.AddListener(GoToMainMenu);
            gameOverPopup.SetActive(false);
        }
    }

    /// <summary>
    /// 전투 패배 시 호출되는 함수
    /// </summary>
    public void OnBattleLost()
    {
        battlePoints -= 3;
        
        // TODO: UI에 남은 배틀 포인트 표시
        Debug.Log($"패배... 배틀 포인트 3 감소. 남은 포인트: {battlePoints}");

        if (battlePoints <= 0)
        {
            ShowGameOverPopup();
        }
    }

    private void ShowGameOverPopup()
    {
        if (gameOverPopup != null)
        {
            // TODO: 팝업 텍스트 설정 (예: "배틀 포인트를 모두 소모했습니다.")
            gameOverPopup.SetActive(true);
        }
    }

    /// <summary>
    /// 메인 메뉴 씬으로 돌아가는 함수 (팝업 버튼에서 호출)
    /// </summary>
    public void GoToMainMenu()
    {
        // 씬 이름은 실제 프로젝트의 메인 메뉴 씬 이름으로 변경해야 합니다.
        SceneManager.LoadScene("MainScene");
    }
}