using System;
using System.Collections;
using System.Linq;
using System.Text;
using UnityEngine;
using UnityEngine.Networking;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;

[RequireComponent(typeof(UIDocument))]
public class FinishedSignup : MonoBehaviour
{
    [Header("API")]
    [SerializeField] private string apiUrl = "http://localhost:8080/api/card/init/budgets";
    [SerializeField] private string publicId = "10";
    [SerializeField] private int requestTimeoutSec = 10;

    [Header("Navigation")]
    [SerializeField] private string targetSceneName = "2.Main"; // 메인 화면으로 바로 이동 (로그인 화면 건너뛰기)

    UIDocument _doc;
    Button _loginBtn;

    void OnEnable()
    {
        _doc = GetComponent<UIDocument>();
        var root = _doc != null ? _doc.rootVisualElement : null;

        // LoginBtn 바인딩
        if (root != null)
        {
            _loginBtn = root.Q<Button>("LoginBtn");
            if (_loginBtn != null)
            {
                _loginBtn.clicked -= OnLoginClicked; // 중복 방지
                _loginBtn.clicked += OnLoginClicked;
            }
            else
            {
                Debug.LogWarning("[FinishedSignup] LoginBtn not found in UXML.");
            }
        }

        long money = SumIncomeFromRouteData();
        StartCoroutine(PostBudget(publicId, money));
    }

    void OnDisable()
    {
        if (_loginBtn != null) _loginBtn.clicked -= OnLoginClicked;
    }

    void OnLoginClicked()
    {
        if (string.IsNullOrEmpty(targetSceneName))
        {
            Debug.LogError("[FinishedSignup] targetSceneName is empty. Scene not loaded.");
            return;
        }

        // 중복 클릭 방지(선택): 버튼 잠시 비활성화
        if (_loginBtn != null) _loginBtn.SetEnabled(false);

        Debug.Log($"[FinishedSignup] 🎯 회원가입 완료! 메인 화면으로 이동: {targetSceneName}");
        Debug.Log("[FinishedSignup] ✅ 토큰은 이미 PIN 등록 시 받아왔으므로 별도 로그인 불필요");
        
        // Scene 전환 전 GameManager UUID를 회원가입한 사용자 publicId로 업데이트
        if (GameManager.instance != null && SignupService.Instance != null)
        {
            string publicId = SignupService.Instance.userPublicId;
            if (!string.IsNullOrEmpty(publicId))
            {
                GameManager.instance.SetCurrentUserPublicId(publicId);
            }
            else
            {
                Debug.LogWarning("[FinishedSignup] SignupService.userPublicId가 비어있습니다.");
            }
        }
        
        // 메인 화면으로 바로 이동 (로그인 화면 건너뛰기)
        SceneManager.LoadScene(targetSceneName, LoadSceneMode.Single);
    }

    long SumIncomeFromRouteData()
    {
        if (RouteData.SelectedIncomes != null && RouteData.SelectedIncomes.Count > 0)
            return RouteData.SelectedIncomes.Aggregate(0L, (acc, v) => acc + v);

        Debug.LogWarning("[FinishedSignup] RouteData에 합산할 income 데이터가 없습니다. money=0으로 전송합니다.");
        return 0;
    }

    IEnumerator PostBudget(string publicId, long money)
    {
        if (string.IsNullOrWhiteSpace(apiUrl))
        {
            Debug.LogError("[FinishedSignup] apiUrl is empty");
            yield break;
        }

        string body = "{\"public_id\":\"" + Escape(publicId) + "\",\"money\":" + money + "}";

        using (var req = new UnityWebRequest(apiUrl, "POST"))
        {
            var bodyRaw = Encoding.UTF8.GetBytes(body);
            req.uploadHandler   = new UploadHandlerRaw(bodyRaw);
            req.downloadHandler = new DownloadHandlerBuffer();
            req.SetRequestHeader("Content-Type", "application/json");
            req.SetRequestHeader("Accept", "application/json");
            req.timeout = Mathf.Max(1, requestTimeoutSec);

            Debug.Log($"[FinishedSignup] POST {apiUrl}\nREQ body: {body}");

            yield return req.SendWebRequest();

#if UNITY_2020_2_OR_NEWER
            bool hasError = req.result != UnityWebRequest.Result.Success;
#else
            bool hasError = req.isNetworkError || req.isHttpError;
#endif
            if (hasError)
            {
                string resp = req.downloadHandler != null ? req.downloadHandler.text : null;
                Debug.LogError($"[FinishedSignup] API 실패: {(int)req.responseCode} {req.error}\n{resp}");
                yield break;
            }

            var text = req.downloadHandler.text;
            var preview = text != null && text.Length > 200 ? text.Substring(0, 200) + "..." : text;
            Debug.Log($"[FinishedSignup] RESP preview: {preview}");
        }
    }

    static string Escape(string s)
    {
        if (string.IsNullOrEmpty(s)) return "";
        return s.Replace("\\", "\\\\").Replace("\"", "\\\"");
    }
}
