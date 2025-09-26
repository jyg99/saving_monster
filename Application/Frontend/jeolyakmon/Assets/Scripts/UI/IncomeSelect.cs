// Assets/Scripts/UI/IncomeSelect.cs
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Text;                 // Encoding.UTF8
using System.Text.RegularExpressions;
using UnityEngine;
using UnityEngine.Networking;
using UnityEngine.UIElements;
using UnityEngine.SceneManagement;

[RequireComponent(typeof(UIDocument))]
public class IncomeSelect : MonoBehaviour, IScreenValidator
{
    // ====== 모델 ======
    [Serializable]
    public class IncomeData
    {
        public long amount;
        public string merchantName;
        // date와 time은 새로운 API에서 제공하지 않으므로 제거
    }

    // JsonUtility 루트 배열 파싱용 래퍼
    [Serializable] private class Wrapper<T> { public T[] Items; }

    // PlayerPrefs용 숫자 리스트 래퍼
    [Serializable] private class LongListWrapper { public List<long> items; }

    // ====== 인스펙터 ======
    [Header("API 설정")]
    [SerializeField] private int requestTimeoutSec = 10;

    // ====== UI ======
    UIDocument _doc;
    VisualElement _scope;
    ScrollView _list;
    Toggle _selectAll;
    Button _nextBtn;

    // ====== 상태 ======
    readonly List<IncomeData> _items = new();
    readonly HashSet<int> _selIndices = new();   // 우리가 직접 관리하는 선택 인덱스
    readonly List<IncomeData> _selected = new(); // 공개용 SelectedIncomes

    public IReadOnlyList<IncomeData> SelectedIncomes => _selected;
    public event Action<IReadOnlyList<IncomeData>> OnSelectionChangedMulti;

    // IncomeSelect.cs - OnEnable() 교체본
void OnEnable()
{
    // [0] 가장 먼저: RouteData에서 cardNos를 즉시 읽고 디버그 출력
    // CardSelect 기능이 제거되었으므로 카드 선택 관련 코드 제거

    // 이하 기존 초기화 로직 유지
    _doc = GetComponent<UIDocument>();
    var root = _doc.rootVisualElement;
    if (root == null) { Debug.LogError("[IncomeSelect] rootVisualElement is null"); return; }

    _scope     = root.Q<VisualElement>("IncomeSelect") ?? root;

    var scrollView = _scope.Q<ScrollView>("CardList");
    _nextBtn       = _scope.Q<Button>("NextBtn");

    if (scrollView == null) { Debug.LogError("[IncomeSelect] CardList ScrollView not found in scope"); return; }
    
    _list = scrollView; // ScrollView를 _list로 사용

    // NextBtn은 AppRouter에서 처리됨

    // API에서 수입 데이터 가져오기
    StartCoroutine(FetchIncomesFromApi());
    
    // 초기 선택 정보 업데이트
    UpdateSelectionDisplay();
}



    // ================== 네트워크 ==================
    private IEnumerator FetchIncomesFromApi()
    {
        Debug.Log("[IncomeSelect] JWT 토큰 기반 수입 데이터 로딩 시작");
        
        // GameManager에서 baseUrl 가져오기
        string baseUrl = GameManager.instance?.baseUrl ?? "https://j13c106.p.ssafy.io/api/";
        string fullUrl = baseUrl.TrimEnd('/') + "/card/income";

        // GameManager에서 publicId 가져오기
        if (GameManager.instance == null)
        {
            Debug.LogError("[IncomeSelect] GameManager 인스턴스가 없습니다. API 호출 중단");
            Debug.LogWarning("[IncomeSelect] 사용자 안내: 앱을 다시 시작해주세요");
            SetIncomes(new List<IncomeData>());
            yield break;
        }
        
        string publicId = GameManager.instance.GetPublicId();
        if (string.IsNullOrEmpty(publicId))
        {
            Debug.LogError("[IncomeSelect] publicId를 가져올 수 없습니다. 로그인이 필요합니다");
            Debug.LogWarning("[IncomeSelect] 사용자 안내: 로그인 후 다시 시도해주세요");
            SetIncomes(new List<IncomeData>());
            yield break;
        }
        
        Debug.Log($"[IncomeSelect] 사용할 publicId: {publicId}");
        
        // 새로운 API 스펙에 맞는 요청 바디 생성
        string body = $"{{\"public_id\":\"{publicId}\"}}";
        
        Debug.Log($"[IncomeSelect] POST {fullUrl}");
        Debug.Log($"[IncomeSelect] REQ body: {body}");

        byte[] bodyRaw = Encoding.UTF8.GetBytes(body);
        using (var req = new UnityWebRequest(fullUrl, "POST"))
        {
            req.uploadHandler   = new UploadHandlerRaw(bodyRaw);
            req.downloadHandler = new DownloadHandlerBuffer();
            req.SetRequestHeader("Content-Type", "application/json");
            req.SetRequestHeader("Accept", "application/json");

            // TokenManager를 통한 자동 인증 헤더 추가
            ApiHelper.AddAuthorizationHeader(req);

            req.timeout = Mathf.Max(1, requestTimeoutSec);

            Debug.Log($"[IncomeSelect] POST {fullUrl}\nREQ body: {body}");

            yield return req.SendWebRequest();

#if UNITY_2020_2_OR_NEWER
            bool hasError = req.result != UnityWebRequest.Result.Success;
#else
            bool hasError = req.isNetworkError || req.isHttpError;
#endif
            if (hasError)
            {
                string resBody = req.downloadHandler?.text ?? "No response body";
                Debug.LogError($"[IncomeSelect] API 요청 실패\n" +
                               $"- URL: {fullUrl}\n" +
                               $"- Status: {req.responseCode}\n" +
                               $"- Error: {req.error}\n" +
                               $"- Response: {resBody}");
                               
                // 실패 시 빈 데이터로 처리
                Debug.Log("[IncomeSelect] API 실패 - 빈 데이터로 초기화");
                Debug.LogWarning("[IncomeSelect] 사용자 안내: 수입 데이터를 불러올 수 없습니다. 네트워크 연결을 확인해주세요");
                SetIncomes(new List<IncomeData>());
                yield break;
            }

            string json = req.downloadHandler.text;
            Debug.Log($"[IncomeSelect] ✅ API 성공 응답: {json}");
            
            try 
            { 
                SetIncomesFromJson(json); 
            }
            catch (Exception ex) 
            { 
                Debug.LogError($"[IncomeSelect] JSON parse error: {ex.Message}\nRAW: {json}");
                // JSON 파싱 실패 시 빈 데이터로 처리
                Debug.Log("[IncomeSelect] JSON 파싱 실패 - 빈 데이터로 초기화");
                Debug.LogWarning("[IncomeSelect] 사용자 안내: 수입 데이터 형식이 올바르지 않습니다. 나중에 다시 시도해주세요");
                SetIncomes(new List<IncomeData>());
            }
        }
    }

    private string TryExtractErrorMessage(string json)
    {
        if (string.IsNullOrEmpty(json)) return null;
        var keys = new[] { "message", "error_description", "detail", "error", "reason" };
        foreach (var key in keys)
        {
            var m = Regex.Match(json, $"\"{key}\"\\s*:\\s*\"(?<msg>.*?)\"", RegexOptions.IgnoreCase | RegexOptions.Singleline);
            if (m.Success) return $"{key}: {m.Groups["msg"].Value}";
        }
        return json.Length <= 300 ? json : json.Substring(0, 300) + "...";
    }

    private string EscapeJsonString(string s)
    {
        if (string.IsNullOrEmpty(s)) return "";
        return s.Replace("\\", "\\\\").Replace("\"", "\\\"");
    }

    // ================== ScrollView 콘텐츠 관리 ==================
    void RebuildScrollViewContent()
    {
        if (_list == null) return;
        
        // 기존 콘텐츠 제거
        _list.Clear();
        
        // 새 카드들 추가
        for (int i = 0; i < _items.Count; i++)
        {
            var card = CreateIncomeCard(i);
            _list.Add(card);
        }
    }
    
    VisualElement CreateIncomeCard(int index)
    {
        var card = new VisualElement { name = "income-item" };
        card.AddToClassList("income-card");
        card.userData = index;

        var d = _items[index];
        string title = string.IsNullOrEmpty(d.merchantName) ? "입금" : d.merchantName;
        string amt   = FormatAmount(d.amount);

        var name = new Label { text = title, name = "name" };
        var sub  = new Label { text = amt, name = "sub" };
        name.AddToClassList("income-card-name");
        sub.AddToClassList("income-card-amount");

        card.Add(name);
        card.Add(sub);

        // 클릭으로 토글
        card.RegisterCallback<ClickEvent>(_ => ToggleIndex(index));
        
        // 초기 선택 상태 적용
        bool isSel = _selIndices.Contains(index);
        card.EnableInClassList("selected", isSel);

        return card;
    }

    void ToggleIndex(int idx)
    {
        if (idx < 0 || idx >= _items.Count) return;

        if (_selIndices.Contains(idx)) _selIndices.Remove(idx);
        else                           _selIndices.Add(idx);

        // 선택 목록 재구성
        _selected.Clear();
        foreach (var i in _selIndices) _selected.Add(_items[i]);

        // 해당 카드의 선택 상태 업데이트
        UpdateCardSelection(idx);
        
        UpdateSelectionDisplay();
        OnSelectionChangedMulti?.Invoke(_selected);
    }
    
    void UpdateCardSelection(int index)
    {
        if (_list == null) return;
        
        // ScrollView에서 해당 인덱스의 카드를 찾아서 선택 상태 업데이트
        foreach (var child in _list.Children())
        {
            if (child.userData is int cardIndex && cardIndex == index)
            {
                bool isSel = _selIndices.Contains(index);
                child.EnableInClassList("selected", isSel);
                break;
            }
        }
    }


    // ================== 선택 정보 업데이트 ==================
    void UpdateSelectionDisplay()
    {
        var selTitle = _scope.Q<Label>("SelTitle");
        var selCount = _scope.Q<Label>("SelCount");
        
        if (selTitle != null && selCount != null)
        {
            long totalAmount = 0;
            foreach (var item in _selected)
            {
                totalAmount += item.amount;
            }
            
            selCount.text = $"{_selected.Count}개 선택됨";
            if (_selected.Count > 0)
            {
                selTitle.text = $"총 {FormatAmount(totalAmount)}";
            }
            else
            {
                selTitle.text = "선택된 수입 정보";
            }
        }
    }

    // ================== 데이터 주입 ==================
    public void SetIncomesFromJson(string json)
    {
        if (string.IsNullOrWhiteSpace(json)) { SetIncomes(null); return; }
        try
        {
            string wrapped = "{\"Items\":" + json + "}";
            var w = JsonUtility.FromJson<Wrapper<IncomeData>>(wrapped);
            var list = (w?.Items != null) ? new List<IncomeData>(w.Items) : new List<IncomeData>();
            SetIncomes(list);
        }
        catch (Exception ex)
        {
            Debug.LogError($"[IncomeSelect] SetIncomesFromJson parse error: {ex.Message}\nRAW: {json}");
            SetIncomes(null);
        }
    }

    public void SetIncomes(IEnumerable<IncomeData> incomes)
    {
        _items.Clear();
        if (incomes != null) _items.AddRange(incomes);

        _selIndices.Clear();
        _selected.Clear();

        RebuildScrollViewContent();
        OnSelectionChangedMulti?.Invoke(_selected);
    }

    // ================== 유틸 ==================
    private static string FormatAmount(long amt)
    {
        // 천단위 콤마 + 원
        return string.Format("{0:#,0}원", amt);
    }

    // IScreenValidator 구현
    public void StartValidation(System.Action<bool, string> callback)
    {
        // 1) 선택된 income들의 amount만 수집
        var amounts = _selIndices
            .Where(i => i >= 0 && i < _items.Count)
            .Select(i => _items[i].amount)
            .ToList();

        // 2) 검증: 최소 1개 이상 선택 필수
        if (amounts.Count == 0)
        {
            Debug.LogWarning("[IncomeSelect] 최소 1개 이상의 수입을 선택해주세요.");
            ShowValidationError("최소 1개 이상의 수입을 선택해주세요.");
            callback(false, "최소 1개 이상의 수입을 선택해주세요.");
            return;
        }

        // 3) RouteData에 저장 (List<long>)
        RouteData.SelectedIncomes = new List<long>(amounts);

        // 4) 성공 콜백
        string message = $"{amounts.Count}개 수입 선택 완료";
        Debug.Log($"[IncomeSelect] 검증 성공: {message}");
        callback(true, message);
    }

    void ShowValidationError(string message)
    {
        Debug.LogWarning($"⚠️ [IncomeSelect] 검증 오류: {message}");
        // TODO: 실제 UI 에러 메시지 표시
    }
}
