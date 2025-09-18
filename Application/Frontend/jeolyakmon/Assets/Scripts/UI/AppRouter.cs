using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UIElements;

[Serializable]
public struct Route { public string key; public VisualTreeAsset screen; }

[RequireComponent(typeof(UIDocument))]
public class AppRouter : MonoBehaviour
{
    public string mainName = "Main";
    public List<Route> routes = new();
    public string startKey;

    UIDocument doc;
    VisualElement root, main;
    readonly Dictionary<string, TemplateContainer> cache = new();

    void OnEnable()
    {
        doc = GetComponent<UIDocument>();
        root = doc.rootVisualElement;
        main = root.Q<VisualElement>(mainName);
        if (!string.IsNullOrEmpty(startKey)) Navigate(startKey);
    }

    public void Navigate(string key)
    {
        if (main == null) return;
        if (!TryGetView(key, out var view)) return;

        main.Clear();
        main.Add(view);

        BindNavButtons(view);
    }

    bool TryGetView(string key, out TemplateContainer view)
    {
        if (cache.TryGetValue(key, out view)) return true;
        var r = routes.Find(x => x.key == key);
        if (r.screen == null) return false;

        var tc = r.screen.Instantiate();
        var inner = tc.contentContainer.Children().FirstOrDefault();
        if (inner != null && string.IsNullOrEmpty(inner.name))
            inner.name = r.key;
        cache[key] = tc;
        view = tc;
        return true;
    }

    void BindNavButtons(VisualElement ve)
    {
        var buttons = ve.Query<Button>().ToList();
        foreach (var b in buttons)
        {
            if (b.name.StartsWith("nav-"))
            {
                string target = b.name.Substring(4);
                b.clicked -= () => Navigate(target);
                b.clicked += () => Navigate(target);
            }
        }
    }
}
