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
        public string date;
        public string time;
        public string merchantName;
    }

    // JsonUtility 루트 배열 파싱용 래퍼
    [Serializable] private class Wrapper<T> { public T[] Items; }

    // PlayerPrefs용 숫자 리스트 래퍼
    [Serializable] private class LongListWrapper { public List<long> items; }

    // ====== 인스펙터 ======
    [Header("데이터 소스 선택")]
    [SerializeField] private bool useApi = true; // false면 더미 JSON 사용

    [Header("API 설정")]
    [SerializeField] private string apiUrl = "http://localhost:8080/api/card/income";
    [SerializeField] private string bearerToken = "";
    [SerializeField] private int requestTimeoutSec = 10;
    [SerializeField] private string publicId = "10";   // 요청 body의 public_id 값

    // ====== UI ======
    UIDocument _doc;
    VisualElement _scope;
    ListView _list;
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
    var rdCardNos = (RouteData.SelectedCardNos ?? new List<string>())
                    .Where(s => !string.IsNullOrEmpty(s))
                    .ToList();
    Debug.Log($"[IncomeSelect] RouteData.SelectedCardNos[{rdCardNos.Count}] = [{string.Join(", ", rdCardNos)}]");

    // 이하 기존 초기화 로직 유지
    _doc = GetComponent<UIDocument>();
    var root = _doc.rootVisualElement;
    if (root == null) { Debug.LogError("[IncomeSelect] rootVisualElement is null"); return; }

    _scope     = root.Q<VisualElement>("IncomeSelect")
              ?? root.Q<VisualElement>("CardSelect")
              ?? root;

    _selectAll = _scope.Q<Toggle>("SelectAllToggle");
    _list      = _scope.Q<ListView>("CardList");
    _nextBtn   = _scope.Q<Button>("NextBtn");

    if (_list == null) { Debug.LogError("[IncomeSelect] CardList not found in scope"); return; }

    _list.selectionType   = SelectionType.None;
    _list.itemsSource     = _items;
    _list.fixedItemHeight = 256;
    _list.makeItem        = MakeRow;
    _list.bindItem        = BindRow;

    _selectAll?.RegisterValueChangedCallback(OnSelectAllChanged);
    // NextBtn은 AppRouter에서 처리됨

    if (useApi)
    {
        // 기존: RouteData에서 읽어 API 호출
        var cardNos = rdCardNos; // 위에서 읽은 값 재사용
        if (cardNos.Count == 0)
        {
            Debug.Log("[IncomeSelect] RouteData.SelectedCardNos 가 비어 있어 더미 데이터를 사용합니다.");
            // 카드 선택 기능이 비활성화되었으므로 더미 데이터 사용
            string dummyJson = @"
            [
                { ""amount"": 42000, ""date"": ""2025-08-26"", ""time"": ""120530"", ""merchantName"": ""이마트월급3Test1"" },
                { ""amount"": 42000, ""date"": ""2025-08-23"", ""time"": ""120530"", ""merchantName"": ""이마트월급3Test1"" },
                { ""amount"": 42000, ""date"": ""2025-08-15"", ""time"": ""120530"", ""merchantName"": ""이마트월급Test"" },
                { ""amount"": 42000, ""date"": ""2025-08-10"", ""time"": ""120530"", ""merchantName"": ""이마트월급2Test"" }
            ]";
            SetIncomesFromJson(dummyJson);
            return;
        }

        StartCoroutine(FetchIncomesFromApi(cardNos));
    }
    else
    {
        string dummyJson = @"
        [
            { ""amount"": 42000, ""date"": ""2025-08-26"", ""time"": ""120530"", ""merchantName"": ""이마트월급3Test1"" },
            { ""amount"": 42000, ""date"": ""2025-08-23"", ""time"": ""120530"", ""merchantName"": ""이마트월급3Test1"" },
            { ""amount"": 42000, ""date"": ""2025-08-15"", ""time"": ""120530"", ""merchantName"": ""이마트월급Test"" },
            { ""amount"": 42000, ""date"": ""2025-08-10"", ""time"": ""120530"", ""merchantName"": ""이마트월급2Test"" }
        ]";
        SetIncomesFromJson(dummyJson);
    }
}


    // ================== 네트워크 ==================
    private IEnumerator FetchIncomesFromApi(List<string> cardNos)
    {
        if (string.IsNullOrWhiteSpace(apiUrl)) { Debug.LogError("[IncomeSelect] apiUrl is empty"); yield break; }

        // baseUrl을 기준으로 최종 URL을 구성한다
        string baseUrl ="http://localhost:8080/api/";
        string endpoint = apiUrl;
        try
        {
            int idx = apiUrl.IndexOf("/api/", StringComparison.OrdinalIgnoreCase);
            if (idx >= 0)
            {
                endpoint = apiUrl.Substring(idx + 5);
            }
            else if (apiUrl.StartsWith("http", StringComparison.OrdinalIgnoreCase))
            {
                var uri = new Uri(apiUrl);
                endpoint = uri.AbsolutePath.TrimStart('/');
            }
            else
            {
                endpoint = apiUrl.TrimStart('/');
            }
        }
        catch { endpoint = apiUrl.TrimStart('/'); }

        string fullUrl = baseUrl.TrimEnd('/') + "/" + endpoint;

        string arr = (cardNos == null || cardNos.Count == 0)
            ? "[]"
            : "[" + string.Join(",", cardNos.Select(s => $"\"{EscapeJsonString(s)}\"")) + "]";

        string body = "{"
                    + "\"public_id\":\"" + EscapeJsonString(publicId) + "\","
                    + "\"cardsNo\":" + arr
                    + "}";

        byte[] bodyRaw = Encoding.UTF8.GetBytes(body);
        using (var req = new UnityWebRequest(fullUrl, "POST"))
        {
            req.uploadHandler   = new UploadHandlerRaw(bodyRaw);
            req.downloadHandler = new DownloadHandlerBuffer();
            req.SetRequestHeader("Content-Type", "application/json");
            req.SetRequestHeader("Accept", "application/json");

            var trimmedToken = string.IsNullOrWhiteSpace(bearerToken) ? "" : bearerToken.Trim();
            if (!string.IsNullOrEmpty(trimmedToken))
                req.SetRequestHeader("Authorization", $"Bearer {trimmedToken}");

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
                string resp = req.downloadHandler != null ? req.downloadHandler.text : null;
                var headers = req.GetResponseHeaders();
                if (headers != null) foreach (var kv in headers) Debug.Log($"[IncomeSelect] RESP HDR {kv.Key}: {kv.Value}");
                string parsed = TryExtractErrorMessage(resp);
                Debug.LogError("[IncomeSelect] API 요청 실패\n" +
                               $"- URL: {fullUrl}\n" +
                               $"- Status: {(int)req.responseCode} {req.responseCode}\n" +
                               $"- UnityWebRequest.error: {req.error}\n" +
                               $"- Parsed message: {parsed}\n" +
                               $"- Raw body:\n{resp}");
                yield break;
            }

            string json = req.downloadHandler.text;
            var preview = json != null && json.Length > 200 ? json.Substring(0, 200) + "..." : json;
            Debug.Log($"[IncomeSelect] body preview: {preview}");

            try { SetIncomesFromJson(json); }
            catch (Exception ex) { Debug.LogError($"[IncomeSelect] JSON parse error: {ex.Message}\nRAW: {json}"); }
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

    // ================== ListView 행 구성 ==================
    VisualElement MakeRow()
    {
        var row = new VisualElement { name = "income-item" };
        row.AddToClassList("card"); // 기본 카드 스타일 재사용

        var name = new Label { name = "name" }; // merchantName
        var sub  = new Label { name = "sub"  }; // 날짜/시간 + 금액
        name.AddToClassList("card__name");
        sub.AddToClassList("card__sub");

        row.Add(name);
        row.Add(sub);

        // 클릭으로 토글
        row.RegisterCallback<ClickEvent>(_ =>
        {
            if (row.userData is int idx) ToggleIndex(idx);
        });

        return row;
    }

    void BindRow(VisualElement row, int index)
    {
        row.userData = index; // 가상화 대응

        var d = _items[index];
        string title = string.IsNullOrEmpty(d.merchantName) ? "입금" : d.merchantName;
        string date  = string.IsNullOrEmpty(d.date) ? "" : d.date;
        string time  = string.IsNullOrEmpty(d.time) ? "" : d.time;
        string amt   = FormatAmount(d.amount);

        row.Q<Label>("name").text = title;
        row.Q<Label>("sub").text  = $"{date} {time} · {amt}";

        bool isSel = _selIndices.Contains(index);
        row.EnableInClassList("selected-card", isSel);
        row.EnableInClassList("card", !isSel);
    }

    void ToggleIndex(int idx)
    {
        if (idx < 0 || idx >= _items.Count) return;

        if (_selIndices.Contains(idx)) _selIndices.Remove(idx);
        else                           _selIndices.Add(idx);

        // 선택 목록 재구성
        _selected.Clear();
        foreach (var i in _selIndices) _selected.Add(_items[i]);

        _list.RefreshItem(idx); // 해당 행만 갱신
        _selectAll?.SetValueWithoutNotify(_items.Count > 0 && _selIndices.Count == _items.Count);

        OnSelectionChangedMulti?.Invoke(_selected);
    }

    void OnSelectAllChanged(ChangeEvent<bool> evt)
    {
        if (evt.newValue) { _selIndices.Clear(); for (int i = 0; i < _items.Count; i++) _selIndices.Add(i); }
        else              { _selIndices.Clear(); }

        _selected.Clear();
        foreach (var i in _selIndices) _selected.Add(_items[i]);

        _list.RefreshItems();
        OnSelectionChangedMulti?.Invoke(_selected);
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

        _list.RefreshItems();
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
