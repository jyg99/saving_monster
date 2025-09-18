using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.EventSystems;

public class DefeatManager : MonoBehaviour
{
    // 이 오브젝트 및 하위 UI에만 입력을 받도록 하는 방법은
    // Canvas 내에서 InputBlocker(투명패널)로 다른 입력 차단하거나,
    // EventSystem에서 클릭 이벤트를 DefeatManager 범위 안에서만 처리하는 것입니다.
    public GameObject blockPanel;

    // 리트라이, 홈 버튼은 Inspector에서 버튼 OnClick에 연결하세요

    void Start()
    {
        // 필요 시 초기화
        blockPanel.SetActive(true);
    }

    void Update()
    {
        
    }


    // 리트라이 버튼에 연결할 함수
    public void OnRetryButton()
    {
        gameObject.SetActive(false); // 자신 비활성화 -> defeat 패널 닫힘
        blockPanel.SetActive(false);
        // 필요한 재시작 로직 추가 가능
    }

    // 홈 버튼에 연결할 함수
    public void OnHomeButton()
    {
        SceneManager.LoadScene("2.Main"); // 메인 씬 이름에 맞게 설정
        blockPanel.SetActive(false);
    }
    
    
}