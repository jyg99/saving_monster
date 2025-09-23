using UnityEngine;
using UnityEngine.UI;
using System;
using TMPro;

public class ChipItemView : MonoBehaviour
{
    [SerializeField] private Button button;
    [SerializeField] private TMP_Text label;
    [SerializeField] private Image background; // 선택 상태 시각화용

    public int Id { get; private set; }
    private ChipData data;
    private Action<ChipData, ChipItemView> onSelected;

    private bool isSelected;

    private void Awake()    { Debug.Log($"[ChipItemView] Awake on '{name}'"); }
    private void OnEnable() { Debug.Log($"[ChipItemView] OnEnable on '{name}'"); }
    private void OnDisable(){ Debug.Log($"[ChipItemView] OnDisable on '{name}'"); }
    private void OnDestroy(){ Debug.Log($"[ChipItemView] OnDestroy on '{name}'"); }

    void Start()
    {
        var rt = GetComponent<RectTransform>();
        if (rt)
            Debug.Log($"[ChipItemView] Start → id={Id}, size=({rt.rect.size.x:0.00}, {rt.rect.size.y:0.00}), pos=({rt.position.x:0.00}, {rt.position.y:0.00}, {rt.position.z:0.00})");
    }

    public void Bind(ChipData data, Action<ChipData, ChipItemView> onSelected)
    {
        this.data = data;
        this.onSelected = onSelected;
        Id = data.id;

        if (!label) label = GetComponentInChildren<TMP_Text>(true);
        if (label)
        {
            label.text = data.label;
        }

        if (!button) button = GetComponentInChildren<Button>(true);
        if (button)
        {
            button.onClick.RemoveAllListeners();
            button.onClick.AddListener(() =>
            {
                Debug.Log($"[ChipItemView] Button clicked: id={data.id}, label={data.label}");
                this.onSelected?.Invoke(this.data, this);
            });
        }

        Debug.Log($"[ChipItemView] Bound chip: id={data.id}, label={data.label}, button={(button ? "OK" : "NULL")}, label={(label ? "OK" : "NULL")}");
    }

    public void SetSelected(bool value)
    {
        isSelected = value;
        if (background != null)
        {
            background.color = isSelected ? Color.yellow : Color.white;
        }
        Debug.Log($"[ChipItemView] SetSelected({value}) for id={Id}");
    }

    // 기존 DebugValidate 유지
    public bool DebugValidate(string where, RectTransform viewport = null)
    {
        var rt = GetComponent<RectTransform>();
        bool ok = true;

        if (!label)  Debug.LogWarning($"[ChipItemView] ({where}) MISSING TMP Label on chip id={Id}");
        if (!rt)     Debug.LogWarning($"[ChipItemView] ({where}) MISSING RectTransform on chip id={Id}");

        if (rt)
        {
            Debug.Log($"[ChipItemView] ({where}) id={Id} size=({rt.rect.size.x:0.00}, {rt.rect.size.y:0.00}), anchoredPos={rt.anchoredPosition}, worldPos={rt.position}");
            if (viewport)
            {
                var visible = RectOverlapsViewport(rt, viewport);
                Debug.Log($"[ChipItemView] ({where}) id={Id} visibleInViewport={visible}");
            }
        }

        return ok;
    }

    public void DebugVisibilityDeep(string where)
    {
        var go = gameObject;
        var rt = GetComponent<RectTransform>();
        Debug.Log($"[ChipItemView/Vis] ({where}) id={Id} activeSelf={go.activeSelf}, activeInHierarchy={go.activeInHierarchy}, "
                + $"localScale={(rt? rt.localScale : Vector3.one)}, lossyScale={(rt? rt.lossyScale : Vector3.one)}");

        var graphics = GetComponentsInChildren<Graphic>(true);
        if (graphics != null)
        {
            for (int i = 0; i < graphics.Length; i++)
            {
                var g = graphics[i];
                var c = g.color;
                Debug.Log($"[ChipItemView/Vis] ({where}) Graphic[{i}] '{g.GetType().Name}' on '{g.gameObject.name}' "
                        + $"enabled={g.enabled}, raycastTarget={g.raycastTarget}, colorRGBA=({c.r},{c.g},{c.b},{c.a})");
            }
        }
    }

    private bool RectOverlapsViewport(RectTransform child, RectTransform viewport)
    {
        if (!child || !viewport) return false;

        var childCorners = new Vector3[4];
        child.GetWorldCorners(childCorners);
        var vpCorners = new Vector3[4];
        viewport.GetWorldCorners(vpCorners);

        float cMinX = Mathf.Min(childCorners[0].x, childCorners[2].x);
        float cMaxX = Mathf.Max(childCorners[0].x, childCorners[2].x);
        float cMinY = Mathf.Min(childCorners[0].y, childCorners[2].y);
        float cMaxY = Mathf.Max(childCorners[0].y, childCorners[2].y);

        float vMinX = Mathf.Min(vpCorners[0].x, vpCorners[2].x);
        float vMaxX = Mathf.Max(vpCorners[0].x, vpCorners[2].x);
        float vMinY = Mathf.Min(vpCorners[0].y, vpCorners[2].y);
        float vMaxY = Mathf.Max(vpCorners[0].y, vpCorners[2].y);

        return !(cMaxX < vMinX || cMinX > vMaxX || cMaxY < vMinY || cMinY > vMaxY);
    }
}
