using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

[Serializable]
public struct RouteTitle { public string key; public string title; }

[RequireComponent(typeof(UIDocument))]
public class PageTitleRouter : MonoBehaviour
{
    public AppRouter router;
    public RouteTitle[] mappings;

    UIDocument doc;
    VisualElement root;
    VisualElement header;
    Label pageTitle;

    readonly Dictionary<string,string> map = new();
    string defaultTitle = "페이지 제목";

    void Awake()
    {
        map.Clear();
        if (mappings != null)
        {
            for (int i = 0; i < mappings.Length; i++)
            {
                if (!string.IsNullOrEmpty(mappings[i].key))
                {
                    var k = (mappings[i].key ?? "").Replace("\"", "").Trim();
                    map[k] = mappings[i].title ?? "";
                }
            }
        }

        if (router != null && !string.IsNullOrEmpty(router.startKey))
        {
            var start = (router.startKey ?? "").Replace("\"", "").Trim();
            if (map.TryGetValue(start, out var t) && !string.IsNullOrEmpty(t)) defaultTitle = t;
            else defaultTitle = start;
        }

        Debug.Log($"[PageTitleRouter] BuildMap count={map.Count}, defaultTitle='{defaultTitle}'");
    }

    void OnEnable()
    {
        doc = GetComponent<UIDocument>();
        root = doc.rootVisualElement;
        header = root.Q<VisualElement>("Header");
        EnsurePageTitle();
        UpdatePageTitle();
        root.RegisterCallback<GeometryChangedEvent>(_ => ResizeTitle());

        if (router != null)
            router.RouteChanged += OnRouteChanged;
    }

    void OnDisable()
    {
        if (root != null)
            root.UnregisterCallback<GeometryChangedEvent>(_ => ResizeTitle());

        if (router != null)
            router.RouteChanged -= OnRouteChanged;
    }

    void OnRouteChanged(string key)
    {
        UpdatePageTitle();
    }

    void EnsurePageTitle()
    {
        if (header == null) return;
        pageTitle = header.Q<Label>(className: "page-title");
        if (pageTitle == null)
        {
            pageTitle = new Label(defaultTitle);
            pageTitle.AddToClassList("page-title");
            header.Add(pageTitle);
        }
        ResizeTitle();
        pageTitle.BringToFront();
    }

    void ResizeTitle()
    {
        if (root == null || pageTitle == null) return;
        float screenH = root.worldBound.height;
        if (screenH > 0f) pageTitle.style.fontSize = screenH * 0.05f;
    }

    static string Normalize(string s) => string.IsNullOrEmpty(s) ? s : s.Replace("\"", "").Trim();

    string GetCurrentKey()
    {
        if (router == null) return null;
        return router.CurrentKey ?? router.startKey;
    }

    public string GetMappedTitle()
    {
        var key = GetCurrentKey();
        if (string.IsNullOrEmpty(key)) return defaultTitle;
        var norm = Normalize(key);
        if (map.TryGetValue(norm, out var t) && !string.IsNullOrEmpty(t)) return t;
        return norm;
    }

    public void UpdatePageTitle()
    {
        EnsurePageTitle();
        if (pageTitle == null) return;
        pageTitle.text = GetMappedTitle();
        pageTitle.BringToFront();
        Debug.Log($"[PageTitleRouter] Updated PageTitle -> '{pageTitle.text}'");
    }
}
