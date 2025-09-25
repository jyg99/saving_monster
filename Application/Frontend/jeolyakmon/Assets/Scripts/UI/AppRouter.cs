using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;
using System.Reflection;

[Serializable]
public struct Route
{
    public string key;
    public VisualTreeAsset screen;
    public string nextKey;

    // 여러 개의 전용 스크립트 클래스명 (Inspector에서 배열로 입력)
    public string[] logicClassNames;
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

    // 현재 활성화된 페이지 로직들
    List<MonoBehaviour> _activeLogics = new List<MonoBehaviour>();

    // PageTitleRouter 등 외부에서 구독하는 멤버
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

        // 앱 시작 시 키 파일 존재 여부에 따라 첫 화면 결정
        string initialScreen = DetermineInitialScreen();
        Navigate(initialScreen);
    }
    
    /// <summary>
    /// 앱 시작 시 첫 화면 결정 (키 파일 존재 여부 기반)
    /// </summary>
    private string DetermineInitialScreen()
    {
        try
        {
            // 키 파일 경로들
            string keysDir = System.IO.Path.Combine(Application.persistentDataPath, "keys");
            string privateKeyPath = System.IO.Path.Combine(keysDir, "device.key.pem");
            string publicKeyPath = System.IO.Path.Combine(keysDir, "device.pub.pem");
            
            bool hasPrivateKey = System.IO.File.Exists(privateKeyPath);
            bool hasPublicKey = System.IO.File.Exists(publicKeyPath);
            
            Debug.Log($"[AppRouter] 키 파일 체크:");
            Debug.Log($"[AppRouter] - 개인키: {privateKeyPath} -> {hasPrivateKey}");
            Debug.Log($"[AppRouter] - 공개키: {publicKeyPath} -> {hasPublicKey}");
            
            if (hasPrivateKey && hasPublicKey)
            {
                Debug.Log("[AppRouter] ✅ 키 파일 존재 -> 로그인 화면으로 이동");
                return "PinLoginForm";  // 기존 사용자 -> 로그인
            }
            else
            {
                Debug.Log("[AppRouter] ❌ 키 파일 없음 -> 회원가입 씬으로 이동");
                // 회원가입은 별도 씬으로 이동
                UnityEngine.SceneManagement.SceneManager.LoadScene("4.Signup");
                return "PinLoginForm";  // 씬 전환 중이므로 현재 값 반환
            }
        }
        catch (System.Exception ex)
        {
            Debug.LogError($"[AppRouter] 초기 화면 결정 중 오류: {ex.Message}");
            // 오류 발생 시 안전하게 회원가입 씬으로
            UnityEngine.SceneManagement.SceneManager.LoadScene("4.Signup");
            return "PinLoginForm";
        }
    }

    public void Navigate(string key)
    {
        if (main == null) return;

        // 기존 화면 제거
        main.Clear();
        current = null;

        var route = routes.Find(r => r.key == key);
        if (route.screen == null)
        {
            Debug.Log($"[AppRouter] Route not found for key='{key}'");
            return;
        }

        // 새 화면 인스턴스화
        current = route.screen.Instantiate();
        current.name = route.key;
        main.Add(current);
        Debug.Log($"[AppRouter] Loaded '{route.key}'");

        // NextBtn 처리 복원 - 응답 기반 검증 방식
        SetupNextButton(route);

        // 🔹 기존 로직 제거
        if (_activeLogics.Count > 0)
        {
            foreach (var mb in _activeLogics)
                if (mb != null) Destroy(mb);
            _activeLogics.Clear();
        }

        // 🔹 이번 페이지의 전용 스크립트들 부착
        if (route.logicClassNames != null && route.logicClassNames.Length > 0)
        {
            foreach (var rawName in route.logicClassNames)
            {
                var name = (rawName ?? "").Trim();
                if (string.IsNullOrEmpty(name)) continue;

                // 타입 찾기 (간단 입력 + Assembly-CSharp 보정)
                var type =
                    Type.GetType(name) ??
                    Type.GetType($"{name}, Assembly-CSharp");

                if (type == null)
                {
                    Debug.LogError($"[AppRouter] Cannot find script type '{name}'");
                    continue;
                }
                if (!typeof(MonoBehaviour).IsAssignableFrom(type))
                {
                    Debug.LogError($"[AppRouter] '{name}' is not a MonoBehaviour");
                    continue;
                }

                // AppRouter GO에 부착 → 동일 UIDocument 공유
                var logic = (MonoBehaviour)this.gameObject.AddComponent(type);

                // UIDocument 자동 주입 (필드명이 'doc'일 경우)
                var docField = type.GetField("doc",
                    BindingFlags.Instance |
                    BindingFlags.NonPublic |
                    BindingFlags.Public);
                if (docField != null && docField.FieldType == typeof(UIDocument))
                    docField.SetValue(logic, doc);

                _activeLogics.Add(logic);
                Debug.Log($"[AppRouter] Attached logic {type.Name} for '{route.key}'");
            }
        }

        // 🔹 외부 구독자 알림 및 후처리 (기존 유지)
        CurrentKey = route.key;
        RouteChanged?.Invoke(CurrentKey);

        SendMessage("Apply", SendMessageOptions.DontRequireReceiver);
    }

    void SetupNextButton(Route route)
    {
        var nextBtn = current.Q<Button>("NextBtn");
        if (nextBtn != null && !string.IsNullOrEmpty(route.nextKey))
        {
            string nextKey = route.nextKey;
            nextBtn.clicked += () =>
            {
                Debug.Log($"[AppRouter] NextBtn clicked on '{route.key}' -> 검증 시작");
                StartValidationProcess(route.key, nextKey);
            };
            
            Debug.Log($"[AppRouter] NextBtn setup for '{route.key}' -> '{nextKey}'");
        }
    }

    void StartValidationProcess(string currentKey, string nextKey)
    {
        // 현재 활성화된 검증기 찾기
        IScreenValidator validator = null;
        
        foreach (var logic in _activeLogics)
        {
            if (logic is IScreenValidator screenValidator)
            {
                validator = screenValidator;
                break;
            }
        }

        if (validator != null)
        {
            Debug.Log($"[AppRouter] 검증기 발견: {validator.GetType().Name}");
            validator.StartValidation((success, message) =>
            {
                if (success)
                {
                    Debug.Log($"[AppRouter] 검증 성공: {message} -> {nextKey}로 이동");
                    Navigate(nextKey);
                }
                else
                {
                    Debug.LogWarning($"[AppRouter] 검증 실패: {message} -> 현재 화면 유지");
                }
            });
        }
        else
        {
            // 검증기가 없으면 바로 이동 (기본 동작)
            Debug.Log($"[AppRouter] 검증기 없음 -> {nextKey}로 바로 이동");
            Navigate(nextKey);
        }
    }
}

// 검증 인터페이스
public interface IScreenValidator
{
    void StartValidation(System.Action<bool, string> callback);
}
