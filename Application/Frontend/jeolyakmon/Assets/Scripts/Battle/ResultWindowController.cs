using UnityEngine;
using UnityEngine.UI;
using TMPro;
using UnityEngine.SceneManagement; // 씬 전환을 위해 추가

public class ResultWindowController : MonoBehaviour
{
    [Header("공통 UI")]
    public GameObject windowPanel; // 자기 자신(결과 창 패널)

    [Header("승리 UI 요소")]
    public GameObject victoryGroup;
    public TextMeshProUGUI victoryRewardText;
    public Button closeButton;

    [Header("패배 UI 요소")]
    public GameObject defeatGroup;
    public Button goToMainButton;
    [Header("전투 다이얼로그")]
    public GameObject dialogueGroup;
    void Awake()
    {
        // 버튼에 리스너(클릭 시 실행될 함수)를 미리 연결해 둡니다.
        closeButton.onClick.AddListener(CloseWindow);
        goToMainButton.onClick.AddListener(GoToMainScene);
        
        // 시작 시에는 창을 닫아 둡니다.
        windowPanel.SetActive(false);
    }

    /// <summary>
    /// 승리 화면을 설정하고 보여줍니다.
    /// </summary>
    ///
    public void HideDialogueGroup()
    {
        dialogueGroup.SetActive(false);
    }
    public void ShowVictory(int crystalAmount)
    {
        // 패배 UI는 끄고, 승리 UI는 켭니다.
        defeatGroup.SetActive(false);
        victoryGroup.SetActive(true);
        
        // 보상 텍스트를 업데이트합니다.
        victoryRewardText.text = $"획득 크리스탈: {crystalAmount}";
        
        // 창을 활성화합니다.
        windowPanel.SetActive(true);
    }

    /// <summary>
    /// 패배 화면을 설정하고 보여줍니다.
    /// </summary>
    public void ShowDefeat()
    {
        // 승리 UI는 끄고, 패배 UI는 켭니다.
        victoryGroup.SetActive(false);
        defeatGroup.SetActive(true);

        // 창을 활성화합니다.
        windowPanel.SetActive(true);
    }

    /// <summary>
    /// 결과 창을 닫습니다.
    /// </summary>
    public void CloseWindow()
    {
        windowPanel.SetActive(false);
    }

    /// <summary>
    /// 메인 씬으로 돌아갑니다.
    /// </summary>
    public void GoToMainScene()
    {
        // "MainScene"은 실제 메인 씬의 이름으로 변경해야 합니다.
        SceneManager.LoadScene("2.Main");
    }
    public void GoToMap()
    {
        SceneManager.LoadScene("4.Map");
    }
    
}