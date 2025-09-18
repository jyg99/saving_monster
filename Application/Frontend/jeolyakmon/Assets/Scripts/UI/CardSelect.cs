using System;
using System.Collections;   
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UIElements;
using UnityEngine.Networking; // API 호출용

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
    [SerializeField] private bool useApi = true; // false면 dummyJson, true면 API 호출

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

    void OnEnable()
    {
        _doc = GetComponent<UIDocument>();
        _scope = _doc.rootVisualElement.Q<VisualElement>("CardSelect") ?? _doc.rootVisualElement;

        _selectAll = _scope.Q<Toggle>("SelectAllToggle");
        _list      = _scope.Q<ListView>("CardList");
        _selWrap   = _scope.Q<VisualElement>("SelWrap");
        _selHelper = _scope.Q<Label>("SelHelper");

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
            // API에서 가져오기
            StartCoroutine(FetchCardsFromApi());
        }
        else
        {
            // 더미 JSON에서 가져오기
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

    // === API POST 호출 전용 ===
    private IEnumerator FetchCardsFromApi()
    {
        if (string.IsNullOrWhiteSpace(apiUrl))
        {
            Debug.LogError("[CardSelect] apiUrl이 비어있습니다.");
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
            req.timeout = requestTimeoutSec;

            yield return req.SendWebRequest();

#if UNITY_2020_2_OR_NEWER
            bool hasError = req.result != UnityWebRequest.Result.Success;
#else
            bool hasError = req.isNetworkError || req.isHttpError;
#endif

            if (hasError)
            {
                Debug.LogError($"[CardSelect] API 요청 실패: {req.responseCode} {req.error}");
                yield break;
            }

            string json = req.downloadHandler.text;
            try
            {
                SetCardsFromJson(json);
            }
            catch (Exception ex)
            {
                Debug.LogError($"[CardSelect] JSON 파싱 실패: {ex.Message}\n원문: {json}");
            }
        }
    }

    // === UI 바인딩 ===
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
        string masked = ShortNo(d.cardNo);
        row.Q<Label>("sub").text  = $"{masked}, {d.cardIssuerName ?? ""}";
        row.EnableInClassList("selected", _list.selectedIndices.Contains(index));
    }

    void HandleSelection(IEnumerable<object> selected)
    {
        _selected.Clear();
        if (selected != null) _selected.AddRange(selected.OfType<CardData>());
        _list.RefreshItems();
        RenderSelected();
        if (_selectAll != null)
            _selectAll.SetValueWithoutNotify(_items.Count > 0 && _selected.Count == _items.Count);
        OnSelectionChangedMulti?.Invoke(_selected);
    }

    void RenderSelected()
    {
        if (_selWrap == null) return;
        _selWrap.Clear();
        if (_selected.Count == 0)
        {
            if (_selHelper != null) _selHelper.style.display = DisplayStyle.Flex;
            return;
        }
        if (_selHelper != null) _selHelper.style.display = DisplayStyle.None;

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
        if (evt.newValue)
            _list.SetSelection(Enumerable.Range(0, _items.Count));
        else
            _list.ClearSelection();
        HandleSelection(_list.selectedItems);
    }

    static string ShortNo(string s)
    {
        if (string.IsNullOrEmpty(s)) return "****-****-****-****";
        return s.Length <= 4 ? s : $"****-****-****-{s[^4..]}";
    }

    // ====== 외부 주입 API ======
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
