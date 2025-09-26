using UnityEngine;
using UnityEngine.UI;

public class BattleSceneUI : MonoBehaviour
{
    [SerializeField] private Button backToMenuButton;
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        if (backToMenuButton != null)
        {
            // OptionScene의 '뒤로가기' 버튼이 클릭되면,
            // GameManager의 싱글톤 인스턴스를 찾아 메인 메뉴 로드 함수를 호출
            backToMenuButton.onClick.AddListener(() => {
               UIController.instance.LoadMainMenuScene();
            });
        }
    }

    // Update is called once per frame
    void Update()
    {
        
    }
}
