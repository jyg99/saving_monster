using UnityEngine;
using UnityEngine.UIElements;

[RequireComponent(typeof(UIDocument))]
public class Signup : MonoBehaviour
{
    UIDocument doc;
    VisualElement root;
    VisualElement header;
    float lastW = -1f, lastH = -1f;

    void Awake()
    {
        doc = GetComponent<UIDocument>();
    }

    void OnEnable()
    {
        root = doc.rootVisualElement;
        header = root.Q<VisualElement>("Header");
        if (header == null) return;

        root.RegisterCallback<GeometryChangedEvent>(_ => Rebuild());
    }

    void Rebuild()
    {
        if (header == null) return;

        float screenW = root.worldBound.width;
        float screenH = root.worldBound.height;
        if (screenW <= 0 || screenH <= 0) return;

        float headerH = screenH * 0.2f;
        float headerW = screenW * 0.8f;

        header.style.width  = new Length(headerW, LengthUnit.Pixel);
        header.style.height = new Length(headerH, LengthUnit.Pixel);
        header.style.left   = 0;
        header.style.top    = 0;

        float h = headerH;
        float w = headerW;
        if (Mathf.Approximately(h, lastH) && Mathf.Approximately(w, lastW)) return;

        header.Clear();

        int size = Mathf.RoundToInt(h);
        int usable = Mathf.Max(0, Mathf.RoundToInt(w) - size);
        int count = Mathf.Max(1, Mathf.CeilToInt(usable / (float)size));

        for (int i = 0; i < count; i++)
        {
            var body = new VisualElement();
            body.AddToClassList("header-body");
            body.style.width = size;
            body.style.height = size;
            header.Add(body);
        }

        var decor = new VisualElement();
        decor.AddToClassList("header-decor");
        decor.style.width = size;
        decor.style.height = size;
        header.Add(decor);

        var title = new Label("페이지 제목");
        title.AddToClassList("page-title");
        float fontSize = screenH * 0.05f;  
        title.style.fontSize = fontSize;
        title.BringToFront();
        header.Add(title);

        lastH = h;
        lastW = w;
    }
}
