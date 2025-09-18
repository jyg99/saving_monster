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
    [Serializable] public class CardListResponse { public List<CardData> REC; }

    [Header("데이터 소스 선택")]
    [SerializeField] private bool useApi = true; // false면 더미 JSON 사용

    [Header("API 설정")]
    [SerializeField] private string apiUrl = "http://localhost:8080/api/card/init";
    [SerializeField, TextArea] private string apiRequestBody = @"{ ""public_id"": ""10"" }";
    [SerializeField] private string bearerToken = "";
    [SerializeField] private int requestTimeoutSec = 10;

    UIDocument _doc;
    VisualElement _scope;
    ListView _list;
    Toggle _selectAll;
    VisualElement _selWrap;
    Label _selHelper;

    readonly List<CardData> _items = new();
    readonly List<CardData> _selected = new();

    public IReadOnlyList<CardData> SelectedCards => _selected;
    public event Action<IReadOnlyList<CardData>> OnSelectionChangedMulti;

    void Awake()
    {
        Debug.Log("[CardSelect] Awake");
    }

    void OnEnable()
    {
        Debug.Log("[CardSelect] OnEnable");

        _doc = GetComponent<UIDocument>();
        var root = _doc.rootVisualElement;
        if (root == null)
        {
            Debug.LogError("[CardSelect] rootVisualElement is null");
            return;
        }

        // UXML 컨테이너 name과 일치하도록 수정(IncomeSelect UXML이면 "IncomeSelect")
        _scope = root.Q<VisualElement>("CardSelect") ?? root;

        _selectAll = _scope.Q<Toggle>("SelectAllToggle");
        _list      = _scope.Q<ListView>("CardList");
        _selWrap   = _scope.Q<VisualElement>("SelWrap");
        _selHelper = _scope.Q<Label>("SelHelper");

        if (_list == null)
        {
            Debug.LogError("[CardSelect] CardList not found in scope");
            return;
        }

        // ListView 설정
        _list.selectionType   = SelectionType.Multiple;
        _list.itemsSource     = _items;
        _list.fixedItemHeight = 96;
        _list.makeItem        = MakeRow;
        _list.bindItem        = BindRow;
        _list.selectionChanged += sel => HandleSelection(sel);

        if (_selectAll != null)
            _selectAll.RegisterValueChangedCallback(OnSelectAllChanged);

        RenderSelected();

        if (useApi)
        {
            Debug.Log("[CardSelect] Start API fetch");
            StartCoroutine(FetchCardsFromApi());
        }
        else
        {
            Debug.Log("[CardSelect] Use dummy JSON");
            string dummyJson = @"
            {
              ""REC"": [
                { ""cardNo"": ""1003198565339181"", ""cvc"": ""149"", ""cardIssuerName"": ""롯데카드"", ""cardName"": ""디지로카 SEOUL"", ""cardExpiryDate"": ""20290409"" },
                { ""cardNo"": ""1005518816096479"", ""cvc"": ""725"", ""cardIssuerName"": ""신한카드"", ""cardName"": ""신한 TRAVEL 카드"", ""cardExpiryDate"": ""20290403"" },
                { ""cardNo"": ""2001112233445566"", ""cvc"": ""111"", ""cardIssuerName"": ""KB국민카드"", ""cardName"": ""KB 스타 GOLD"", ""cardExpiryDate"": ""20251231"" }
              ]
            }";
            SetCardsFromJson(dummyJson);
        }
    }

    // ================== 네트워크 ==================

    private IEnumerator FetchCardsFromApi()
    {
        if (string.IsNullOrWhiteSpace(apiUrl))
        {
            Debug.LogError("[CardSelect] apiUrl is empty");
            yield break;
        }

        byte[] bodyRaw = System.Text.Encoding.UTF8.GetBytes(apiRequestBody);
        using (var req = new UnityWebRequest(apiUrl, "POST"))
        {
            req.uploadHandler   = new UploadHandlerRaw(bodyRaw);
            req.downloadHandler = new DownloadHandlerBuffer();
            req.SetRequestHeader("Content-Type", "application/json");
            if (!string.IsNullOrEmpty(bearerToken))
                req.SetRequestHeader("Authorization", $"Bearer {bearerToken}");
            req.timeout = Mathf.Max(1, requestTimeoutSec);

            Debug.Log($"[CardSelect] POST {apiUrl}\nREQ body: {apiRequestBody}");
            yield return req.SendWebRequest();

#if UNITY_2020_2_OR_NEWER
            bool hasError = req.result != UnityWebRequest.Result.Success;
#else
            bool hasError = req.isNetworkError || req.isHttpError;
#endif

            if (hasError)
            {
                string body = req.downloadHandler != null ? req.downloadHandler.text : null;

                // 응답 헤더 덤프
                var headers = req.GetResponseHeaders();
                if (headers != null)
                {
                    foreach (var kv in headers)
                        Debug.Log($"[CardSelect] RESP HDR {kv.Key}: {kv.Value}");
                }

                string parsed = TryExtractErrorMessage(body);

                Debug.LogError(
                    "[CardSelect] API 요청 실패\n" +
                    $"- URL: {apiUrl}\n" +
                    $"- Status: {(int)req.responseCode} {req.responseCode}\n" +
                    $"- UnityWebRequest.error: {req.error}\n" +
                    $"- Parsed message: {parsed}\n" +
                    $"- Raw body:\n{body}"
                );
                yield break;
            }

            string json = req.downloadHandler.text;
            Debug.Log($"[CardSelect] API OK, code={(int)req.responseCode}, bytes={(json?.Length ?? 0)}");

            var preview = json != null && json.Length > 200 ? json.Substring(0, 200) + "..." : json;
            Debug.Log($"[CardSelect] body preview: {preview}");

            try
            {
                SetCardsFromJson(json);
            }
            catch (Exception ex)
            {
                Debug.LogError($"[CardSelect] JSON parse error: {ex.Message}\nRAW: {json}");
            }
        }
    }

    private string TryExtractErrorMessage(string json)
    {
        if (string.IsNullOrEmpty(json)) return null;

        // 대표 키들을 우선 추출
        var keys = new[] { "message", "error_description", "detail", "error", "reason" };
        foreach (var key in keys)
        {
            var m = Regex.Match(json, $"\"{key}\"\\s*:\\s*\"(?<msg>.*?)\"", RegexOptions.IgnoreCase | RegexOptions.Singleline);
            if (m.Success) return $"{key}: {m.Groups["msg"].Value}";
        }

        // JSON이 아니거나 구조가 다른 경우 앞 부분 미리보기
        if (json.Length <= 300) return json;
        return json.Substring(0, 300) + "...";
    }

    // ================== UI 바인딩 ==================

    VisualElement MakeRow()
    {
        var row = new VisualElement { name = "card-item" };
        row.AddToClassList("card-item");

        var name = new Label { name = "name" };
        var sub  = new Label { name = "sub"  };
        name.AddToClassList("card-item__name");
        sub.AddToClassList("card-item__sub");

        row.Add(name);
        row.Add(sub);
        return row;
    }

    void BindRow(VisualElement row, int index)
    {
        var d = _items[index];
        row.Q<Label>("name").text = string.IsNullOrEmpty(d.cardName) ? "카드이름" : d.cardName;
        row.Q<Label>("sub").text  = $"{ShortNo(d.cardNo)}, {d.cardIssuerName ?? ""}";
        row.EnableInClassList("selected", _list.selectedIndices.Contains(index));
    }

    void HandleSelection(IEnumerable<object> selected)
    {
        _selected.Clear();
        if (selected != null) _selected.AddRange(selected.OfType<CardData>());
        _list.RefreshItems();
        RenderSelected();
        _selectAll?.SetValueWithoutNotify(_items.Count > 0 && _selected.Count == _items.Count);
        OnSelectionChangedMulti?.Invoke(_selected);
    }

    void RenderSelected()
    {
        if (_selWrap == null) return;

        _selWrap.Clear();
        if (_selected.Count == 0)
        {
            if (_selHelper != null) _selHelper.style.display = DisplayStyle.Flex;  // ★ null-conditional 제거
            return;
        }
        if (_selHelper != null) _selHelper.style.display = DisplayStyle.None;      // ★ null-conditional 제거

        foreach (var c in _selected)
        {
            var chip = new Label { text = $"{c.cardName ?? "카드"} ({ShortNo(c.cardNo)})" };
            chip.AddToClassList("sel-chip");
            chip.RegisterCallback<ClickEvent>(_ =>
            {
                int idx = _items.IndexOf(c);
                if (idx >= 0)
                {
                    var cur = _list.selectedIndices.ToList();
                    cur.Remove(idx);
                    _list.SetSelectionWithoutNotify(cur);
                    HandleSelection(_list.selectedItems);
                }
            });
            _selWrap.Add(chip);
        }
    }

    void OnSelectAllChanged(ChangeEvent<bool> evt)
    {
        if (evt.newValue) _list.SetSelection(Enumerable.Range(0, _items.Count));
        else _list.ClearSelection();
        HandleSelection(_list.selectedItems);
    }

    static string ShortNo(string s)
    {
        if (string.IsNullOrEmpty(s)) return "****-****-****-****";
        return s.Length <= 4 ? s : $"****-****-****-{s[^4..]}";
    }

    // ================== 데이터 주입 ==================

    public void SetCardsFromJson(string json)
    {
        var parsed = string.IsNullOrWhiteSpace(json) ? null : JsonUtility.FromJson<CardListResponse>(json);
        SetCards(parsed?.REC);
    }

    public void SetCards(IEnumerable<CardData> cards)
    {
        _items.Clear();
        if (cards != null) _items.AddRange(cards);
        _list.RefreshItems();
        _list.ClearSelection();
        HandleSelection(_list.selectedItems);
    }
}
