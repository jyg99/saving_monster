using UnityEngine;
using UnityEngine.UIElements;

/// <summary>
/// GoalShow 화면 - 회원가입의 마지막 플로우
/// 목표 표시 후 다음 단계로 이동
/// </summary>
[RequireComponent(typeof(UIDocument))]
public class GoalShow : MonoBehaviour, IScreenValidator
{
    private UIDocument doc;
    private Button nextBtn;

    void OnEnable()
    {
        Debug.Log("[GoalShow] 목표 표시 화면 시작");
        
        doc = GetComponent<UIDocument>();
        if (doc == null)
        {
            Debug.LogError("[GoalShow] UIDocument를 찾을 수 없습니다!");
            return;
        }

        SetupUI();
        DisplayGoal();
    }

    void SetupUI()
    {
        var root = doc.rootVisualElement;
        nextBtn = root.Q<Button>("NextBtn");

        if (nextBtn != null)
        {
            nextBtn.clicked += OnNextClicked;
            Debug.Log("[GoalShow] NextBtn 이벤트 연결 완료");
        }
        else
        {
            Debug.LogWarning("[GoalShow] NextBtn을 찾을 수 없습니다.");
        }
    }

    void DisplayGoal()
    {
        // RouteData에서 선택된 수입 정보 가져오기
        var selectedIncomes = RouteData.SelectedIncomes;
        long totalIncome = 0;
        
        if (selectedIncomes != null && selectedIncomes.Count > 0)
        {
            foreach (var income in selectedIncomes)
            {
                totalIncome += income;
            }
        }

        Debug.Log($"[GoalShow] 선택된 수입 총합: {totalIncome:C}");
        Debug.Log($"[GoalShow] 목표 설정 완료 - 더미 화면이므로 바로 다음으로 진행 가능");
        
        // TODO: 실제 목표 UI 표시
    }

    void OnNextClicked()
    {
        Debug.Log("[GoalShow] NextBtn 클릭 -> AppRouter에서 처리됨");
        // AppRouter가 StartValidation을 호출할 예정
    }

    // IScreenValidator 구현
    public void StartValidation(System.Action<bool, string> callback)
    {
        Debug.Log("[GoalShow] 목표 표시 완료 - 항상 성공");
        
        // GoalShow는 단순 표시 화면이므로 항상 성공
        callback(true, "목표 설정 완료");
    }

    void OnDisable()
    {
        if (nextBtn != null)
        {
            nextBtn.clicked -= OnNextClicked;
        }
    }
}
