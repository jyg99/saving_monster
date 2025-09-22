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
    [Serializable]
    public class CardData
    {
        public string cardNo, cardName, cardIssuerName, cardExpiryDate;
        public string cvc, cardUniqueNo, cardIssuerCode, baselinePerformance, maxBenefitLimit,
                      cardDescription, withdrawalAccountNo, withdrawalDate;
    }

    [Serializable]
    private class Wrapper<T> { public T[] Items; }

    [Header("데이터 소스 선택")]
    [SerializeField] private bool useApi = false;

    [Header("API 설정")]
    [SerializeField] private string apiUrl = "http://localhost:8080/api/card/init";
    [SerializeField, TextArea] private string apiRequestBody = @"{ ""public_id"": ""10"" }";
    [SerializeField] private string bearerToken = "";
    [SerializeField] private int requestTimeoutSec = 10;

    UIDocument _doc;
    VisualElement _scope;
    ListView _list;
    Toggle _selectAll;
    Button _nextBtn;

    readonly List<CardData> _items = new();
    readonly HashSet<int> _selIndices = new();
    readonly List<CardData> _selected = new();

    public IReadOnlyList<CardData> SelectedCards => _selected;
    public event Action<IReadOnlyList<CardData>> OnSelectionChangedMulti;

    ResponsiveComponentResizer _resizer; // 반응형 적용기

    void OnEnable()
    {
        _doc = GetComponent<UIDocument>();
        var root = _doc.rootVisualElement;
        if (root == null) { Debug.LogError("[CardSelect] rootVisualElement is null"); return; }

        _resizer = UnityEngine.Object.FindFirstObjectByType<ResponsiveComponentResizer>();

        _scope     = root.Q<VisualElement>("CardSelect") ?? root;
        _selectAll = _scope.Q<Toggle>("SelectAllToggle");
        _list      = _scope.Q<ListView>("CardList");
        if (_list == null) { Debug.LogError("[CardSelect] CardList not found in scope"); return; }

        // ListView 기본 설정
        _list.selectionType   = SelectionType.None;
        _list.itemsSource     = _items;
        _list.makeItem        = MakeRow;
        _list.bindItem        = BindRow;

        // 한 화면에 3개 보이도록: 가변 높이 + 뷰포트 기준 행 높이 산정
        _list.virtualizationMethod = CollectionVirtualizationMethod.DynamicHeight;
        _list.RegisterCallback<GeometryChangedEvent>(_ =>
        {
            float listH = _list.worldBound.height;
            if (listH <= 0f) return;

            const float gap = 8f; // 행 간격(px)
            float target = Mathf.Floor((listH - gap * 2f) / 3f);
            if (target < 64f) target = 64f;

            var container = _list.Q<VisualElement>("unity-content-container");
            if (container != null)
            {
                foreach (var ve in container.Children())
                {
                    ve.style.minHeight     = target;
                    ve.style.paddingTop    = 6;
                    ve.style.paddingBottom = 6;
                    ve.style.marginBottom  = gap;
                }
            }
        });

        var sv = _list.Q<ScrollView>();
        if (sv != null)
        {
            sv.verticalScrollerVisibility   = ScrollerVisibility.Hidden;
            sv.horizontalScrollerVisibility = ScrollerVisibility.Hidden;
        }

        _selectAll?.RegisterValueChangedCallback(OnSelectAllChanged);

        _nextBtn = _scope.Q<Button>("NextBtn");
        if (_nextBtn != null)
        {
            _nextBtn.clicked -= GoNext;
            _nextBtn.clicked += GoNext;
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

        // 화면 리사이즈/회전에 맞춰 전체 요소 재스케일
        root.RegisterCallback<GeometryChangedEvent>(_ => _resizer?.SendMessage("Apply"));
    }

    void OnDisable()
    {
        if (_nextBtn != null) _nextBtn.clicked -= GoNext;
    }

    private IEnumerator FetchCardsFromApi()
    {
        if (string.IsNullOrWhiteSpace(apiUrl)) { Debug.LogError("[CardSelect] apiUrl is empty"); yield break; }

        string baseUrl = GameManager.instance?.baseUrl ?? "http://J13C106.p.ssafy.io:8080/api/";
        string endpoint = apiUrl;
        try
        {
            int idx = apiUrl.IndexOf("/api/", System.StringComparison.OrdinalIgnoreCase);
            if (idx >= 0) endpoint = apiUrl.Substring(idx + 5);
            else if (apiUrl.StartsWith("http", System.StringComparison.OrdinalIgnoreCase))
                endpoint = new Uri(apiUrl).AbsolutePath.TrimStart('/');
            else endpoint = apiUrl.TrimStart('/');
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

    VisualElement MakeRow()
    {
        var row = new VisualElement { name = "card-item" };
        row.AddToClassList("card");

        var name = new Label { name = "name" };
        var sub  = new Label { name = "sub"  };
        name.AddToClassList("card__name");
        sub.AddToClassList("card__sub");

        row.Add(name);
        row.Add(sub);

        row.RegisterCallback<ClickEvent>(evt =>
        {
            if (row.userData is int idx) ToggleIndex(idx);
        });

        return row;
    }

    void BindRow(VisualElement row, int index)
    {
        row.userData = index;

        var d = _items[index];
        row.Q<Label>("name").text = string.IsNullOrEmpty(d.cardName) ? "카드이름" : d.cardName;
        row.Q<Label>("sub").text  = $"{ShortNo(d.cardNo)}, {d.cardIssuerName ?? ""}";

        bool isSel = _selIndices.Contains(index);
        row.EnableInClassList("selected-card", isSel);
        row.EnableInClassList("card", !isSel);

        float listH = _list.worldBound.height;
        if (listH > 0f)
        {
            const float gap = 8f;
            float target = Mathf.Floor((listH - gap * 2f) / 3f);
            if (target < 64f) target = 64f;
            row.style.minHeight = target;
            row.style.paddingTop = 6;
            row.style.paddingBottom = 6;
            row.style.marginBottom = gap;
        }

        _resizer?.SendMessage("Apply");
    }

    void ToggleIndex(int idx)
    {
        if (idx < 0 || idx >= _items.Count) return;

        if (_selIndices.Contains(idx)) _selIndices.Remove(idx);
        else                           _selIndices.Add(idx);

        _selected.Clear();
        foreach (var i in _selIndices) _selected.Add(_items[i]);

        _list.RefreshItem(idx);
        _selectAll?.SetValueWithoutNotify(_items.Count > 0 && _selIndices.Count == _items.Count);
        OnSelectionChangedMulti?.Invoke(_selected);

        // 선택 상태 바뀌면 스타일도 달라지므로 재계산
        _resizer?.SendMessage("Apply");
    }

    void OnSelectAllChanged(ChangeEvent<bool> evt)
    {
        if (evt.newValue)
        {
            _selIndices.Clear();
            for (int i = 0; i < _items.Count; i++) _selIndices.Add(i);
        }
        else
        {
            _selIndices.Clear();
        }

        _selected.Clear();
        foreach (var i in _selIndices) _selected.Add(_items[i]);

        _list.RefreshItems();
        OnSelectionChangedMulti?.Invoke(_selected);

        _resizer?.SendMessage("Apply");
    }

    static string ShortNo(string s)
    {
        if (string.IsNullOrEmpty(s)) return "****-****-****-****";
        return s.Length <= 4 ? s : $"****-****-****-{s[^4..]}";
    }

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

        _selIndices.Clear();
        _selected.Clear();

        _list.RefreshItems();
        OnSelectionChangedMulti?.Invoke(_selected);

        _resizer?.SendMessage("Apply");
    }

    void GoNext()
    {
        var cardNos = _selIndices
            .Where(i => i >= 0 && i < _items.Count)
            .Select(i => _items[i]?.cardNo)
            .Where(s => !string.IsNullOrEmpty(s))
            .Distinct()
            .ToList();

        RouteData.SelectedCardNos = new List<string>(cardNos);
        Debug.Log($"[CardSelect] Next → RouteData.SelectedCardNos[{cardNos.Count}] = [{string.Join(", ", cardNos)}]");

        var router = UnityEngine.Object.FindFirstObjectByType<AppRouter>();
        if (router != null) router.Navigate("IncomeSelect");
        else Debug.LogWarning("[CardSelect] AppRouter not found. Navigation skipped.");
    }
}
