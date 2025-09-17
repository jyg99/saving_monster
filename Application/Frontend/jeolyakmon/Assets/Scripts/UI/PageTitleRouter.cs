using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UIElements;

[Serializable]
public struct PageTitleMap { public string pageName; public string title; }

[RequireComponent(typeof(UIDocument))]
public class PageTitleRouter : MonoBehaviour
{
    public string defaultTitle = "페이지";
    public PageTitleMap[] mappings;
    public string mainName = "Main";
    public string titleClass = "page-title";
    public string titleFallbackName = "PageTitle";

    UIDocument doc;
    VisualElement root, main;
    Label pageTitle;
    Dictionary<string, string> map;
    string lastKey;

    void OnEnable()
    {
        doc  = GetComponent<UIDocument>();
        root = doc.rootVisualElement;
        if (root == null) return;

        map = (mappings != null)
            ? mappings.ToDictionary(m => m.pageName ?? string.Empty, m => m.title ?? string.Empty)
            : new Dictionary<string, string>();

        pageTitle = root.Q<Label>(className: titleClass) ?? root.Q<Label>(titleFallbackName);
        main      = root.Q<VisualElement>(mainName);

        if (main != null)
            root.schedule.Execute(UpdateTitle);
    }

    public void UpdateTitle()
    {
        if (main == null) return;
        if (pageTitle == null)
            pageTitle = root.Q<Label>(className: titleClass) ?? root.Q<Label>(titleFallbackName);
        if (pageTitle == null) return;

        var tc = main.Children().FirstOrDefault() as TemplateContainer;
        if (tc == null) return;

        var child = tc.contentContainer.Children().FirstOrDefault();
        if (child == null || string.IsNullOrEmpty(child.name)) return;

        var key = child.name;
        if (key == lastKey) return;
        lastKey = key;

        if (map.TryGetValue(key, out var t) && !string.IsNullOrEmpty(t))
            pageTitle.text = t;
        else
            pageTitle.text = string.IsNullOrEmpty(key) ? defaultTitle : key;
    }
}
