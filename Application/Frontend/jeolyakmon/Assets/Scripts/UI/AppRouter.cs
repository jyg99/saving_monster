using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

[Serializable]
public struct Route
{
    public string key;
    public VisualTreeAsset screen;
    public string nextKey;
}

[RequireComponent(typeof(UIDocument))]
public class AppRouter : MonoBehaviour
{
    public string mainName = "Main";
    public string startKey;
    public List<Route> routes = new List<Route>();

    UIDocument doc;
    VisualElement root;
    VisualElement main;
    TemplateContainer current;

    // PageTitleRouter가 요구하는 멤버
    public string CurrentKey { get; private set; }
    public event Action<string> RouteChanged;

    void OnEnable()
    {
        doc = GetComponent<UIDocument>();
        root = doc.rootVisualElement;
        main = root.Q<VisualElement>(mainName);

        if (main == null)
        {
            Debug.Log("[AppRouter] Main not found");
            return;
        }

        if (!string.IsNullOrEmpty(startKey))
            Navigate(startKey);
    }

    public void Navigate(string key)
    {
        if (main == null) return;

        main.Clear();
        current = null;

        var route = routes.Find(r => r.key == key);
        if (route.screen == null)
        {
            Debug.Log($"[AppRouter] Route not found for key='{key}'");
            return;
        }

        current = route.screen.Instantiate();
        current.name = route.key;
        main.Add(current);
        Debug.Log($"[AppRouter] Loaded '{route.key}'");

        var nextBtn = current.Q<Button>("NextBtn");
        if (nextBtn != null && !string.IsNullOrEmpty(route.nextKey))
        {
            string next = route.nextKey;
            nextBtn.clicked += () =>
            {
                Debug.Log($"[AppRouter] NextBtn clicked on '{route.key}' -> '{next}'");
                Navigate(next);
            };
        }

        // 여기서만 evoke: 모든 UI 반영이 끝난 후, 현재 키를 갱신하고 이벤트를 발행
        CurrentKey = route.key;
        RouteChanged?.Invoke(CurrentKey);

        SendMessage("Apply", SendMessageOptions.DontRequireReceiver);
    }
}
