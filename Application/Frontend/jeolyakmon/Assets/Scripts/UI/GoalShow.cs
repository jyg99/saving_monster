using System;
using System.Collections;
using System.Text;
using UnityEngine;
using UnityEngine.Networking;
using UnityEngine.UIElements;

/// <summary>
/// GoalShow 화면 - 회원가입의 마지막 플로우
/// 목표 표시 후 다음 단계로 이동
/// </summary>
[RequireComponent(typeof(UIDocument))]
public class GoalShow : MonoBehaviour, IScreenValidator
{
    [Serializable]
    public class BudgetRequest
    {
        public string public_id;
        public long money;
    }

    [Serializable]
    public class BudgetResponse
    {
        public long income;
        public long totalMonthBudget;
        public long dayIncomeBudget;
        public long weekIncomeBudget;
    }

    private UIDocument doc;
    private Button nextBtn;
    private Label statusLabel;
    private Label monthBudgetLabel;
    private Label weekBudgetLabel;
    private Label dayBudgetLabel;
    
    private bool isApiCompleted = false;
    private BudgetResponse budgetData;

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
        statusLabel = root.Q<Label>("StatusLabel");
        monthBudgetLabel = root.Q<Label>("MonthBudgetLabel");
        weekBudgetLabel = root.Q<Label>("WeekBudgetLabel");
        dayBudgetLabel = root.Q<Label>("DayBudgetLabel");

        if (nextBtn != null)
        {
            nextBtn.clicked += OnNextClicked;
            nextBtn.SetEnabled(false); // API 완료까지 비활성화
            Debug.Log("[GoalShow] NextBtn 이벤트 연결 완료");
        }
        else
        {
            Debug.LogWarning("[GoalShow] NextBtn을 찾을 수 없습니다.");
        }

        if (statusLabel != null)
        {
            statusLabel.text = "목표 산출 중...";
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
        
        if (totalIncome > 0)
        {
            // API 요청 시작
            StartCoroutine(RequestBudgetFromApi(totalIncome));
        }
        else
        {
            Debug.LogError("[GoalShow] 수입 정보가 없습니다.");
            ShowError("수입 정보를 찾을 수 없습니다.");
        }
    }

    void OnNextClicked()
    {
        Debug.Log("[GoalShow] NextBtn 클릭 -> AppRouter에서 처리됨");
        // AppRouter가 StartValidation을 호출할 예정
    }

    private IEnumerator RequestBudgetFromApi(long totalIncome)
    {
        Debug.Log($"[GoalShow] 예산 API 요청 시작 - 수입: {totalIncome}원");
        
        // GameManager에서 publicId와 baseUrl 가져오기
        if (GameManager.instance == null)
        {
            Debug.LogError("[GoalShow] GameManager 인스턴스를 찾을 수 없습니다.");
            ShowError("시스템 오류가 발생했습니다.");
            yield break;
        }
        
        string publicId = GameManager.instance.GetPublicId();
        if (string.IsNullOrEmpty(publicId))
        {
            Debug.LogError("[GoalShow] publicId를 가져올 수 없습니다.");
            ShowError("사용자 정보를 확인할 수 없습니다.");
            yield break;
        }
        
        string baseUrl = GameManager.instance.baseUrl ?? "https://j13c106.p.ssafy.io/api/";
        string fullUrl = baseUrl.TrimEnd('/') + "/card/init/budgets";
        
        // 요청 바디 생성
        var requestData = new BudgetRequest
        {
            public_id = publicId,
            money = totalIncome
        };
        
        string jsonBody = JsonUtility.ToJson(requestData);
        Debug.Log($"[GoalShow] API 요청: {fullUrl}");
        Debug.Log($"[GoalShow] 요청 바디: {jsonBody}");
        
        byte[] bodyRaw = Encoding.UTF8.GetBytes(jsonBody);
        
        using (var request = new UnityWebRequest(fullUrl, "POST"))
        {
            request.uploadHandler = new UploadHandlerRaw(bodyRaw);
            request.downloadHandler = new DownloadHandlerBuffer();
            request.SetRequestHeader("Content-Type", "application/json");
            request.SetRequestHeader("Accept", "application/json");
            
            // TokenManager를 통한 자동 인증 헤더 추가
            ApiHelper.AddAuthorizationHeader(request);
            
            request.timeout = 10;
            
            yield return request.SendWebRequest();
            
#if UNITY_2020_2_OR_NEWER
            bool hasError = request.result != UnityWebRequest.Result.Success;
#else
            bool hasError = request.isNetworkError || request.isHttpError;
#endif
            
            if (hasError)
            {
                string errorMsg = $"API 요청 실패: {request.responseCode} - {request.error}";
                Debug.LogError($"[GoalShow] {errorMsg}");
                ShowError("예산 계산 중 오류가 발생했습니다.");
            }
            else
            {
                string responseText = request.downloadHandler.text;
                Debug.Log($"[GoalShow] API 응답: {responseText}");
                
                try
                {
                    var response = JsonUtility.FromJson<BudgetResponse>(responseText);
                    if (response != null)
                    {
                        budgetData = response;
                        Debug.Log($"[GoalShow] 받은 예산 정보:");
                        Debug.Log($"  - 수입: {budgetData.income:N0}원");
                        Debug.Log($"  - 한달 생활비: {budgetData.totalMonthBudget:N0}원");
                        Debug.Log($"  - 주간 권장: {budgetData.weekIncomeBudget:N0}원");
                        Debug.Log($"  - 하루 권장: {budgetData.dayIncomeBudget:N0}원");
                        ShowSuccess(budgetData);
                    }
                    else
                    {
                        Debug.LogError("[GoalShow] API 응답 파싱 실패");
                        ShowError("예산 정보를 처리할 수 없습니다.");
                    }
                }
                catch (Exception ex)
                {
                    Debug.LogError($"[GoalShow] JSON 파싱 오류: {ex.Message}");
                    ShowError("응답 데이터 처리 중 오류가 발생했습니다.");
                }
            }
        }
    }
    
    private void ShowSuccess(BudgetResponse data)
    {
        isApiCompleted = true;
        
        if (monthBudgetLabel != null)
        {
            monthBudgetLabel.text = $"{data.totalMonthBudget:N0}원";
        }
        
        if (weekBudgetLabel != null)
        {
            weekBudgetLabel.text = $"{data.weekIncomeBudget:N0}원";
        }
        
        if (dayBudgetLabel != null)
        {
            dayBudgetLabel.text = $"{data.dayIncomeBudget:N0}원";
        }
        
        if (statusLabel != null)
        {
            statusLabel.text = "목표 산출 완료!";
        }
        
        if (nextBtn != null)
        {
            nextBtn.SetEnabled(true);
        }
        
        Debug.Log($"[GoalShow] 예산 표시 완료 - 한달: {data.totalMonthBudget:N0}원");
    }
    
    private void ShowError(string message)
    {
        if (statusLabel != null)
        {
            statusLabel.text = message;
        }
        
        if (nextBtn != null)
        {
            nextBtn.SetEnabled(true); // 오류 상황에서도 진행 가능하도록
        }
        
        Debug.LogWarning($"[GoalShow] 오류 표시: {message}");
    }

    // IScreenValidator 구현
    public void StartValidation(System.Action<bool, string> callback)
    {
        Debug.Log("[GoalShow] 목표 표시 검증 시작");
        
        if (isApiCompleted)
        {
            Debug.Log("[GoalShow] API 완료됨 - 검증 성공");
            callback(true, "목표 설정 완료");
        }
        else
        {
            Debug.Log("[GoalShow] API 미완료 - 검증 성공 (강제)");
            callback(true, "목표 확인 완료");
        }
    }

    void OnDisable()
    {
        if (nextBtn != null)
        {
            nextBtn.clicked -= OnNextClicked;
        }
    }
}
