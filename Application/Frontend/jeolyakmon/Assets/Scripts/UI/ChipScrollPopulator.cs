using UnityEngine;
using System.Collections.Generic;
using UnityEngine.UI;
using System.Collections;

public class ChipScrollPopulator : MonoBehaviour
{
    [SerializeField] private RectTransform content;
    [SerializeField] private ChipItemView chipPrefab;
    [SerializeField] private ReportListPopulator reportList;

    private readonly List<ChipItemView> spawned = new List<ChipItemView>();
    private ChipItemView current;

    [SerializeField] private ChipData[] weeklyChips = new ChipData[]
    {
        new ChipData{ id=1, label="1" }, new ChipData{ id=2, label="2" },
        new ChipData{ id=3, label="3" }, new ChipData{ id=4, label="4" },
        new ChipData{ id=5, label="5" }, new ChipData{ id=6, label="6" },
        new ChipData{ id=7, label="7" }, new ChipData{ id=8, label="8" },
        new ChipData{ id=9, label="9" }, new ChipData{ id=10, label="10" },
        new ChipData{ id=11, label="11" }, new ChipData{ id=12, label="12" },
    };

    private void Awake()
    {
        Debug.Log($"[ChipScrollPopulator] Awake on '{name}'");
    }

    private void OnEnable()
    {
        Debug.Log($"[ChipScrollPopulator] OnEnable on '{name}'");
        ShowWeekly();
    }

    public void ShowWeekly()
    {
        Populate(weeklyChips);
    }

    private void Populate(ChipData[] items)
    {
        Debug.Log($"[ChipScrollPopulator] Populate start, itemCount={(items!=null ? items.Length : 0)}");

        for (int i = content.childCount - 1; i >= 0; i--)
            Destroy(content.GetChild(i).gameObject);
        spawned.Clear();
        current = null;

        RectTransform viewport = null;
        var scrollRect = content != null ? content.GetComponentInParent<ScrollRect>() : null;
        if (scrollRect != null) viewport = scrollRect.viewport;

        if (items != null)
        {
            foreach (var chip in items)
            {
                var view = Instantiate(chipPrefab, content);
                view.Bind(chip, OnChipSelected);

                view.DebugValidate("Populate", viewport);
                view.DebugVisibilityDeep("Populate");

                spawned.Add(view);
            }
        }

        // === 추가: 1프레임 지연 후 배치 ===
        StartCoroutine(DeferredLayout(viewport));
        // ===============================

        if (spawned.Count > 0)
        {
            SetCurrent(spawned[0]);
        }

        Debug.Log($"[ChipScrollPopulator] Populate complete, spawnedCount={spawned.Count}");
    }

    private IEnumerator DeferredLayout(RectTransform viewport)
    {
        // viewport 폭이 0일 경우 → 다음 프레임도 기다림
        while (viewport && viewport.rect.width <= 0f)
            yield return null;

        LayoutSpawnedIntoViewport(viewport);
    }


    private void OnChipSelected(ChipData chip, ChipItemView sender)
    {
        Debug.Log($"[ChipScrollPopulator] OnChipSelected id={chip.id}, label={chip.label}");
        SetCurrent(sender);
        if (reportList != null) reportList.ShowForChip(chip.id.ToString());
    }

    private void SetCurrent(ChipItemView next)
    {
        if (current != null)
            current.SetSelected(false);
        current = next;
        if (current != null)
            current.SetSelected(true);
    }

   private void LayoutSpawnedIntoViewport(RectTransform viewport)
{
    if (content == null || spawned.Count == 0) return;

    float padX = 8f, padY = 8f, gapX = 8f, gapY = 8f;
    float vw = (viewport ? viewport.rect.width : content.rect.width);
    float xMax = Mathf.Max(0f, vw - padX);

    // 1) viewport의 y를 탐색
    float forcedY = viewport ? viewport.anchoredPosition.y : 0f;

    // (content pivot은 고려하지 않고, 요청대로 viewport의 y를 그대로 사용)
    float cursorX = padX;         // 가로로만 전진
    float cursorY = padY;         // 높이 계산을 위한 기본값(증가시키지 않음)
    float rowMaxH = 0f;           // 필요 시 사용

    for (int i = 0; i < spawned.Count; i++)
    {
        var rt = spawned[i] ? spawned[i].GetComponent<RectTransform>() : null;
        if (!rt) continue;

        var w = rt.rect.width;
        var h = rt.rect.height;

        // 3) chip들 사이의 gap은 지금처럼 처리 (가로로 gap 적용)
        if (cursorX + w > xMax)
        {
            cursorX = padX; // 줄바꿈 필요 시 x를 리셋 (y는 고정)
        }

        // 2) viewport의 y를 모든 chip들에 강제 할당
        rt.anchoredPosition = new Vector2(cursorX, forcedY);

        cursorX += (w + gapX);
        if (h > rowMaxH) rowMaxH = h;
    }

    // 높이는 최소한 viewport 높이를 유지
    var size = content.sizeDelta;
    float minH = viewport ? viewport.rect.height : size.y;
    float totalH = cursorY + rowMaxH + padY; // cursorY는 고정이므로 minH가 적용될 것
    content.sizeDelta = new Vector2(size.x, Mathf.Max(minH, totalH));

    Debug.Log($"[ChipScrollPopulator] Manual layout done (force Y={forcedY}). viewportW={vw:0.##}, contentH={content.sizeDelta.y:0.##}");
}

}
