using UnityEngine;
using UnityEngine.UIElements;

[RequireComponent(typeof(UIDocument))]
public class Signup : MonoBehaviour
{
    public VisualTreeAsset headerTemplate;

    UIDocument doc;
    VisualElement root;
    VisualElement app;
    VisualElement main;
    VisualElement header;

    VisualElement bodiesContainer;
    VisualElement decorEl;

    float lastScreenW = -1f, lastScreenH = -1f;

    void Awake()
    {
        doc = GetComponent<UIDocument>();
    }

    void OnEnable()
    {
        root = doc.rootVisualElement;
        app  = root.Q<VisualElement>("App");
        main = root.Q<VisualElement>("Main");

        header = root.Q<VisualElement>("Header");
        if (header == null && headerTemplate != null && app != null)
        {
            var inst = headerTemplate.Instantiate();
            inst.name = "Header";
            int insertIndex = main != null ? app.IndexOf(main) : app.childCount;
            app.Insert(insertIndex, inst);
            header = inst.Q<VisualElement>("Header") ?? inst;
        }

        if (header == null || root == null) return;

        bodiesContainer = header.Q<VisualElement>("HeaderBodies");
        if (bodiesContainer == null)
        {
            bodiesContainer = new VisualElement { name = "HeaderBodies" };
            bodiesContainer.style.flexDirection = FlexDirection.Row;
            bodiesContainer.style.flexWrap = Wrap.NoWrap;
            header.Add(bodiesContainer);
        }

        decorEl = header.Q<VisualElement>("HeaderDecor");
        if (decorEl == null)
        {
            decorEl = new VisualElement { name = "HeaderDecor" };
            decorEl.AddToClassList("header-decor");
            header.Add(decorEl);
        }

        Rebuild(true);
        root.RegisterCallback<GeometryChangedEvent>(OnGeometryChanged);
    }

    void OnDisable()
    {
        if (root != null)
            root.UnregisterCallback<GeometryChangedEvent>(OnGeometryChanged);
    }

    void OnGeometryChanged(GeometryChangedEvent _)
    {
        float w = root.worldBound.width;
        float h = root.worldBound.height;
        if (!Mathf.Approximately(w, lastScreenW) || !Mathf.Approximately(h, lastScreenH))
            Rebuild(false);
    }

    void Rebuild(bool force)
    {
        if (header == null || bodiesContainer == null || decorEl == null || root == null) return;

        float screenW = root.worldBound.width;
        float screenH = root.worldBound.height;
        if (screenW <= 0f || screenH <= 0f) return;

        float headerH = screenH * 0.2f;
        float headerW = screenW * 0.8f;

        header.style.width  = headerW;
        header.style.height = headerH;

        int size = Mathf.RoundToInt(headerH);
        int usable = Mathf.Max(0, Mathf.RoundToInt(headerW) - size);
        int wantCount = Mathf.Max(1, Mathf.CeilToInt(usable / (float)size));

        int curCount = 0;
        foreach (var child in bodiesContainer.Children())
            if (child.ClassListContains("header-body")) curCount++;

        for (int i = curCount; i < wantCount; i++)
        {
            var body = new VisualElement();
            body.AddToClassList("header-body");
            bodiesContainer.Add(body);
        }
        for (int i = curCount - 1; i >= wantCount; i--)
        {
            var last = GetHeaderBodyAt(i);
            if (last != null) last.RemoveFromHierarchy();
        }

        foreach (var child in bodiesContainer.Children())
        {
            if (child.ClassListContains("header-body"))
            {
                child.style.width  = size;
                child.style.height = size;
            }
        }

        decorEl.style.width  = size;
        decorEl.style.height = size;

        if (decorEl.parent != header) decorEl.RemoveFromHierarchy();
        if (decorEl.parent == null || header.IndexOf(decorEl) != header.childCount - 1)
        {
            decorEl.RemoveFromHierarchy();
            header.Add(decorEl);
        }

        lastScreenW = screenW;
        lastScreenH = screenH;
    }

    VisualElement GetHeaderBodyAt(int indexFromZero)
    {
        int idx = 0;
        foreach (var child in bodiesContainer.Children())
        {
            if (child.ClassListContains("header-body"))
            {
                if (idx == indexFromZero) return child;
                idx++;
            }
        }
        return null;
    }
}
