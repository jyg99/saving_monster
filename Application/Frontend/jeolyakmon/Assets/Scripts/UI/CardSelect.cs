// Assets/Scripts/UI/CardSelect.cs
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using UnityEngine;
using UnityEngine.Networking;
using UnityEngine.UIElements;

[RequireComponent(typeof(UIDocument))]
public class CardSelect : MonoBehaviour
{
    // ====== 모델 ======
    [Serializable]
    public class CardData
    {
        public string cardNo, cardName, cardIssuerName, cardExpiryDate;
        public string cvc, cardUniqueNo, cardIssuerCode, baselinePerformance, maxBenefitLimit,
                      cardDescription, withdrawalAccountNo, withdrawalDate;
    }

    // JsonUtility가 루트 배열을 직접 못 읽어서 래퍼 사용
    [Serializable]
    private class Wrapper<T> { public T[] Items; }

    // ====== 인스펙터 ======
    [Header("데이터 소스 선택")]
    [SerializeField] private bool useApi = true; // false면 더미 JSON 사용

    [Header("API 설정")]
    [SerializeField] private string apiUrl = "http://localhost:8080/api/card/init";
    [SerializeField, TextArea] private string apiRequestBody = @"{ ""public_id"": ""10"" }";
    [SerializeField] private string bearerToken = "";
    [SerializeField] private int requestTimeoutSec = 10;

    // ====== UI ======
    UIDocument _doc;
    VisualElement _scope;
    ListView _list;
    Toggle _selectAll;           // 선택일괄 토글(있을 때만)
    Button _nextBtn;             // ★ 추가: Next 버튼

    // ====== 상태 ======
    readonly List<CardData> _items = new();
    readonly HashSet<int> _selIndices = new();   // 선택된 인덱스 저장 (우리가 직접 관리)
    readonly List<CardData> _selected = new();   // 공개용 SelectedCards

    public IReadOnlyList<CardData> SelectedCards => _selected;
    public event Action<IReadOnlyList<CardData>> OnSelectionChangedMulti;

    void OnEnable()
    {
        _doc = GetComponent<UIDocument>();
        var root = _doc.rootVisualElement;
        if (root == null) { Debug.LogError("[CardSelect] rootVisualElement is null"); return; }

        _scope     = root.Q<VisualElement>("CardSelect") ?? root;
        _selectAll = _scope.Q<Toggle>("SelectAllToggle");
        _list      = _scope.Q<ListView>("CardList");
        if (_list == null) { Debug.LogError("[CardSelect] CardList not found in scope"); return; }

        // Unity 기본 선택 로직은 끄고, 클릭 토글은 우리가 직접 처리
        _list.selectionType   = SelectionType.None;     // ★ 중요: 기본 선택 해제
        _list.itemsSource     = _items;
        _list.fixedItemHeight = 256;
        _list.makeItem        = MakeRow;
        _list.bindItem        = BindRow;

        _selectAll?.RegisterValueChangedCallback(OnSelectAllChanged);

        // ★ 추가: NextBtn 바인딩
        _nextBtn = _scope.Q<Button>("NextBtn");
        if (_nextBtn == null)
        {
            Debug.LogWarning("[CardSelect] NextBtn not found in scope");
        }
        else
        {
            _nextBtn.clicked -= GoNext; // 중복 방지
            _nextBtn.clicked += GoNext;
            Debug.Log("[CardSelect] NextBtn bound to GoNext()");
        }

        if (useApi) StartCoroutine(FetchCardsFromApi());
        else
        {
            string dummyJson = @"
            [
              { ""cardNo"": ""1003198565339181"", ""cvc"": ""149"", ""cardIssuerName"": ""롯데카드"", ""cardName"": ""디지로카 SEOUL"", ""cardExpiryDate"": ""20290409"" },
              { ""cardNo"": ""1005518816096479"", ""cvc"": ""725"", ""cardIssuerName"": ""신한카드"", ""cardName"": ""신한 TRAVEL 카드"", ""cardExpiryDate"": ""20290403"" },
              { ""cardNo"": ""2001112233445566"", ""cvc"": ""111"", ""cardIssuerName"": ""KB국민카드"", ""cardName"": ""KB 스타 GOLD"", ""cardExpiryDate"": ""20251231"" }
            ]";
            SetCardsFromJson(dummyJson);
        }
    }

    void OnDisable()
    {
        if (_nextBtn != null) _nextBtn.clicked -= GoNext;
    }

    // ================== 네트워크 ==================
    private IEnumerator FetchCardsFromApi()
    {
        if (string.IsNullOrWhiteSpace(apiUrl)) { Debug.LogError("[CardSelect] apiUrl is empty"); yield break; }

        // baseUrl을 기준으로 최종 URL을 구성한다 (apiUrl에 절대경로가 들어와도 /api/ 이하를 추출)
        string baseUrl = GameManager.instance?.baseUrl ?? "http://J13C106.p.ssafy.io:8080/api/";
        string endpoint = apiUrl;
        try
        {
            int idx = apiUrl.IndexOf("/api/", System.StringComparison.OrdinalIgnoreCase);
            if (idx >= 0)
            {
                endpoint = apiUrl.Substring(idx + 5); // '/api/' 이후
            }
            else if (apiUrl.StartsWith("http", System.StringComparison.OrdinalIgnoreCase))
            {
                var uri = new System.Uri(apiUrl);
                endpoint = uri.AbsolutePath.TrimStart('/');
            }
            else
            {
                endpoint = apiUrl.TrimStart('/');
            }
        }
        catch { endpoint = apiUrl.TrimStart('/'); }

        string fullUrl = baseUrl.TrimEnd('/') + "/" + endpoint;

        byte[] bodyRaw = System.Text.Encoding.UTF8.GetBytes(apiRequestBody ?? "");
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

            yield return req.SendWebRequest();

#if UNITY_2020_2_OR_NEWER
            bool hasError = req.result != UnityWebRequest.Result.Success;
#else
            bool hasError = req.isNetworkError || req.isHttpError;
#endif
            if (hasError)
            {
                string body = req.downloadHandler != null ? req.downloadHandler.text : null;
                var headers = req.GetResponseHeaders();
                if (headers != null) foreach (var kv in headers) Debug.Log($"[CardSelect] RESP HDR {kv.Key}: {kv.Value}");
                string parsed = TryExtractErrorMessage(body);
                Debug.LogError("[CardSelect] API 요청 실패\n" +
                               $"- URL: {fullUrl}\n" +
                               $"- Status: {(int)req.responseCode} {req.responseCode}\n" +
                               $"- UnityWebRequest.error: {req.error}\n" +
                               $"- Parsed message: {parsed}\n" +
                               $"- Raw body:\n{body}");
                yield break;
            }

            string json = req.downloadHandler.text;
            var preview = json != null && json.Length > 200 ? json.Substring(0, 200) + "..." : json;
            Debug.Log($"[CardSelect] body preview: {preview}");

            try { SetCardsFromJson(json); }
            catch (Exception ex) { Debug.LogError($"[CardSelect] JSON parse error: {ex.Message}\nRAW: {json}"); }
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

    // ================== ListView 행 구성 ==================
    VisualElement MakeRow()
    {
        var row = new VisualElement { name = "card-item" };
        row.AddToClassList("card"); // 기본 상태

        var name = new Label { name = "name" };
        var sub  = new Label { name = "sub"  };
        name.AddToClassList("card__name");
        sub.AddToClassList("card__sub");

        row.Add(name);
        row.Add(sub);

        // 클릭으로 토글 (기본 선택 로직은 꺼놨으므로 우리가 직접 토글)
        row.RegisterCallback<ClickEvent>(evt =>
        {
            // 현재 바인딩된 index를 userData로 저장해둠
            if (row.userData is int idx)
            {
                ToggleIndex(idx);
            }
        });

        return row;
    }

    void BindRow(VisualElement row, int index)
    {
        // 가상화 되므로, 현재 인덱스를 row.userData에 저장해둔다
        row.userData = index;

        var d = _items[index];
        row.Q<Label>("name").text = string.IsNullOrEmpty(d.cardName) ? "카드이름" : d.cardName;
        row.Q<Label>("sub").text  = $"{ShortNo(d.cardNo)}, {d.cardIssuerName ?? ""}";

        bool isSel = _selIndices.Contains(index);
        row.EnableInClassList("selected-card", isSel);
        row.EnableInClassList("card", !isSel);
    }

    // 인덱스 토글 → 선택 세트/목록 갱신, 행만 리프레시, SelectAll 동기화, 콜백 호출
    void ToggleIndex(int idx)
    {
        if (idx < 0 || idx >= _items.Count) return;

        if (_selIndices.Contains(idx)) _selIndices.Remove(idx);
        else                           _selIndices.Add(idx);

        // 선택 목록 재구성
        _selected.Clear();
        foreach (var i in _selIndices) _selected.Add(_items[i]);

        // 해당 행만 새로 고침 (전체 RefreshItems보다 가볍다)
        _list.RefreshItem(idx);

        // SelectAll 토글 동기화
        _selectAll?.SetValueWithoutNotify(_items.Count > 0 && _selIndices.Count == _items.Count);

        OnSelectionChangedMulti?.Invoke(_selected);
    }

    void OnSelectAllChanged(ChangeEvent<bool> evt)
    {
        if (evt.newValue) // 모두 선택
        {
            _selIndices.Clear();
            for (int i = 0; i < _items.Count; i++) _selIndices.Add(i);
        }
        else // 모두 해제
        {
            _selIndices.Clear();
        }

        // 선택 목록 재구성
        _selected.Clear();
        foreach (var i in _selIndices) _selected.Add(_items[i]);

        _list.RefreshItems();
        OnSelectionChangedMulti?.Invoke(_selected);
    }

    static string ShortNo(string s)
    {
        if (string.IsNullOrEmpty(s)) return "****-****-****-****";
        return s.Length <= 4 ? s : $"****-****-****-{s[^4..]}";
    }

    // ================== 데이터 주입 ==================
    public void SetCardsFromJson(string json)
    {
        if (string.IsNullOrWhiteSpace(json)) { SetCards(null); return; }
        try
        {
            string wrapped = "{\"Items\":" + json + "}";
            var w = JsonUtility.FromJson<Wrapper<CardData>>(wrapped);
            var list = (w?.Items != null) ? new List<CardData>(w.Items) : new List<CardData>();
            SetCards(list);
        }
        catch (Exception ex)
        {
            Debug.LogError($"[CardSelect] SetCardsFromJson parse error: {ex.Message}\nRAW: {json}");
            SetCards(null);
        }
    }

    public void SetCards(IEnumerable<CardData> cards)
    {
        _items.Clear();
        if (cards != null) _items.AddRange(cards);

        // 기존 선택 초기화
        _selIndices.Clear();
        _selected.Clear();

        _list.RefreshItems();
        OnSelectionChangedMulti?.Invoke(_selected);
    }

    // ================== Next 이동 & 전달 ==================
    void GoNext()
    {
        // 1) 선택된 카드들의 cardNo만 수집
        var cardNos = _selIndices
            .Where(i => i >= 0 && i < _items.Count)
            .Select(i => _items[i]?.cardNo)
            .Where(s => !string.IsNullOrEmpty(s))
            .Distinct()
            .ToList();

        // 2) RouteData에 저장
        RouteData.SelectedCardNos = new List<string>(cardNos);

        // 3) 로그
        Debug.Log($"[CardSelect] Next → RouteData.SelectedCardNos[{cardNos.Count}] = [{string.Join(", ", cardNos)}]");

        // 4) 다음 라우트로 이동
        var router = UnityEngine.Object.FindFirstObjectByType<AppRouter>();
        if (router != null)
        {
            router.Navigate("IncomeSelect");
        }
        else
        {
            Debug.LogWarning("[CardSelect] AppRouter not found. Navigation skipped.");
        }
    }
} // 여기서 클래스 종료
