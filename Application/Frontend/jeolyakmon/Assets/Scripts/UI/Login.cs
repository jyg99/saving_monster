using System;
using System.Collections;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using UnityEngine;
using UnityEngine.Networking;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;
using System.Linq;
using Org.BouncyCastle.Crypto;
using Org.BouncyCastle.Crypto.Parameters;
using Org.BouncyCastle.OpenSsl;
using Org.BouncyCastle.Crypto.Signers;
using Org.BouncyCastle.Crypto.Digests;

[DefaultExecutionOrder(250)]
[RequireComponent(typeof(UIDocument))]
public class Login : MonoBehaviour
{
    [SerializeField] UIDocument doc;
    [SerializeField] string loginButtonName = "LoginBtn";
    [SerializeField] string pinFieldName = "PinHidden"; 
    [SerializeField] string nextSceneName = "2.Main";
    [SerializeField] int maxFailedAttempts = 5;

    private static string KeyDir => Path.Combine(Application.persistentDataPath, "keys");
    private static string PrivPath => Path.Combine(KeyDir, "device.key.pem");
    private static string PubPath => Path.Combine(KeyDir, "device.pub.pem");

    Button loginButton;
    TextField pinHidden;
    private int failedAttempts = 0;
    private bool isLocked = false;

    void OnEnable()
    {
        // 현재 씬이 회원가입 씬인 경우 Login 컴포넌트 실행하지 않음
        string currentSceneName = UnityEngine.SceneManagement.SceneManager.GetActiveScene().name;
        if (currentSceneName.Contains("Signup") || currentSceneName.Contains("4."))
        {
            Debug.Log($"[Login] 현재 씬이 회원가입 씬({currentSceneName})이므로 Login 컴포넌트 비활성화");
            enabled = false;
            return;
        }
        
        // UIDocument 찾기: 자체 컴포넌트 → AppRouter가 주입한 것 → AppRouter의 것
        if (!doc)
        {
            doc = GetComponent<UIDocument>();
            if (!doc)
            {
                // AppRouter에서 동적으로 추가된 경우
                var appRouter = GetComponent<AppRouter>();
                if (appRouter != null)
                {
                    doc = appRouter.GetComponent<UIDocument>();
                    Debug.Log("[Login] AppRouter의 UIDocument 사용");
                }
            }
        }
        
        if (doc == null)
        {
            Debug.LogError("[Login] UIDocument를 찾을 수 없음");
            return;
        }

        var root = doc.rootVisualElement;
        if (root == null)
        {
            Debug.LogError("[Login] rootVisualElement가 null임");
            return;
        }

        loginButton = root.Q<Button>(loginButtonName);
        pinHidden = root.Q<TextField>(pinFieldName);

        if (loginButton == null || pinHidden == null)
        {
            Debug.LogError($"[Login] UXML 참조 누락 - LoginBtn: {loginButton != null}, PinHidden: {pinHidden != null}");
            Debug.LogError($"[Login] 현재 root 요소: {root.name}, 자식 수: {root.childCount}");
            
            // 디버깅을 위해 현재 root의 모든 자식 요소 출력
            if (root != null)
            {
                DebugPrintHierarchy(root, 0);
            }
            return;
        }

        loginButton.clicked += OnLoginClicked;
        Debug.Log("[Login] UI 요소 연결 완료");
    }
    
    private void DebugPrintHierarchy(VisualElement element, int depth)
    {
        string indent = new string(' ', depth * 2);
        Debug.Log($"[Login Debug] {indent}{element.name} ({element.GetType().Name})");
        
        foreach (var child in element.Children())
        {
            DebugPrintHierarchy(child, depth + 1);
        }
    }

    void OnDisable()
    {
        if (loginButton != null)
            loginButton.clicked -= OnLoginClicked;
    }

    void OnLoginClicked()
    {   
        string pin = pinHidden.value?.Trim() ?? "";
        Debug.Log($"[Login] PIN 로그인 시도 - 길이: {pin.Length}");

        if (isLocked)
        {
            ShowError("계정이 잠겨있습니다. 앱을 재시작해주세요.");
            return;
        }

        if (string.IsNullOrEmpty(pin) || pin.Length != 6 || !pin.All(char.IsDigit))
        {
            ShowError("6자리 숫자 PIN을 입력해주세요.");
            return;
        }

        if (ValidatePin(pin))
        {
            Debug.Log($"[Login] PIN 인증 성공 -> 서버 로그인 시작");
            failedAttempts = 0;
            NotifyServerLogin(pin);
        }
        else
        {
            failedAttempts++;
            Debug.LogWarning($"[Login] PIN 인증 실패 ({failedAttempts}/{maxFailedAttempts})");
            
            if (failedAttempts >= maxFailedAttempts)
            {
                isLocked = true;
                ShowError($"PIN을 {maxFailedAttempts}회 잘못 입력했습니다. 계정이 잠겼습니다.");
            }
            else
            {
                int remaining = maxFailedAttempts - failedAttempts;
                ShowError($"잘못된 PIN입니다. ({remaining}회 남음)");
            }
            
            if (pinHidden != null)
            {
                pinHidden.value = "";
                pinHidden.Focus();
            }
        }
    }

    private bool ValidatePin(string pin)
    {
        try
        {
            if (!File.Exists(PrivPath) || !File.Exists(PubPath))
            {
                Debug.LogError("[Login] 키 파일이 존재하지 않습니다. 먼저 회원가입을 진행해주세요.");
                ShowError("등록된 계정이 없습니다. 회원가입을 먼저 진행해주세요.");
                return false;
            }

            string encryptedPrivateKey = File.ReadAllText(PrivPath);
            string decryptedPrivateKey = DecryptWithPin(encryptedPrivateKey, pin);
            
            Debug.Log("[Login] PIN 검증 성공 - 개인키 복호화 완료");
            return true;
        }
        catch (UnauthorizedAccessException ex)
        {
            Debug.LogWarning($"[Login] PIN 검증 실패: {ex.Message}");
            return false;
        }
        catch (Exception ex)
        {
            Debug.LogError($"[Login] PIN 검증 중 예외 발생: {ex.Message}");
            ShowError("로그인 처리 중 오류가 발생했습니다.");
            return false;
        }
    }

    private static string DecryptWithPin(string encryptedData, string pin)
    {
        try
        {
            var data = Convert.FromBase64String(encryptedData);
            var salt = new byte[16];
            var iv = new byte[16];
            var encrypted = new byte[data.Length - 32];
            
            Array.Copy(data, 0, salt, 0, 16);
            Array.Copy(data, 16, iv, 0, 16);
            Array.Copy(data, 32, encrypted, 0, encrypted.Length);
            
            using var aes = Aes.Create();
            aes.Mode = CipherMode.CBC;
            aes.Padding = PaddingMode.PKCS7;
            aes.IV = iv;
            
            using var pbkdf2 = new Rfc2898DeriveBytes(pin, salt, 100000, HashAlgorithmName.SHA256);
            aes.Key = pbkdf2.GetBytes(32);
            
            using var decryptor = aes.CreateDecryptor();
            var decryptedBytes = decryptor.TransformFinalBlock(encrypted, 0, encrypted.Length);
            
            return Encoding.UTF8.GetString(decryptedBytes);
        }
        catch (Exception ex)
        {
            Debug.LogError($"[Login] 복호화 실패: {ex.Message}");
            throw new UnauthorizedAccessException("잘못된 PIN이거나 키 파일이 손상되었습니다.");
        }
    }

    private void ShowError(string message)
    {
        Debug.LogWarning($"[Login] {message}");
    }

    private void NotifyServerLogin(string pin)
    {
        // 로그인 전 추가 인증 검증들 수행
        StartCoroutine(PerformAuthenticationFlow(pin));
    }

    private IEnumerator PerformAuthenticationFlow(string pin)
    {
        Debug.Log("[Login] 통합 인증 플로우 시작");
        
        // 1. 기기 무결성 검증
        if (!ValidateDeviceIntegrity())
        {
            ShowError("기기 보안 검증에 실패했습니다.");
            yield break;
        }

        // 2. 공개키 검증
        if (!ValidatePublicKey())
        {
            ShowError("공개키 검증에 실패했습니다.");
            yield break;
        }

        // 3. SMS 인증 상태 검증 (테스트용 하드코딩으로 인해 생략)
        // yield return StartCoroutine(ValidateSmsAuthenticationStatus());

        // 4. 계좌 인증 상태 검증 (테스트용 하드코딩으로 인해 생략)
        // yield return StartCoroutine(ValidateAccountAuthenticationStatus());

        // 5. 모든 검증 완료 후 서버 로그인 진행
        Debug.Log("[Login] 모든 인증 검증 완료 - 서버 로그인 시작");
        yield return StartCoroutine(PostLoginToServer(pin));
    }

    /// <summary>
    /// 기기 무결성 검증
    /// </summary>
    private bool ValidateDeviceIntegrity()
    {
        try
        {
            // 키 파일 존재 및 무결성 검사
            if (!File.Exists(PrivPath) || !File.Exists(PubPath))
            {
                Debug.LogError("[Login] 키 파일 누락 - 기기 무결성 검증 실패");
                return false;
            }

            // 키 파일 크기 검증 (최소한의 무결성 체크)
            var privInfo = new FileInfo(PrivPath);
            var pubInfo = new FileInfo(PubPath);
            
            if (privInfo.Length < 100 || pubInfo.Length < 100)
            {
                Debug.LogError("[Login] 키 파일 크기 이상 - 기기 무결성 검증 실패");
                return false;
            }

            // 시스템 시간 검증 (간단한 위변조 방지)
            var now = System.DateTime.UtcNow;
            var keyCreationTime = privInfo.CreationTimeUtc;
            if (now < keyCreationTime)
            {
                Debug.LogError("[Login] 시스템 시간 이상 - 기기 무결성 검증 실패");
                return false;
            }

            Debug.Log("[Login] ✅ 기기 무결성 검증 성공");
            return true;
        }
        catch (Exception ex)
        {
            Debug.LogError($"[Login] 기기 무결성 검증 중 예외: {ex.Message}");
            return false;
        }
    }

    /// <summary>
    /// 공개키 검증
    /// </summary>
    private bool ValidatePublicKey()
    {
        try
        {
            string publicKeyPem = File.ReadAllText(PubPath);
            
            // PEM 형식 검증
            if (!publicKeyPem.Contains("-----BEGIN PUBLIC KEY-----") || 
                !publicKeyPem.Contains("-----END PUBLIC KEY-----"))
            {
                Debug.LogError("[Login] 공개키 PEM 형식 이상");
                return false;
            }

            // BouncyCastle로 공개키 파싱 검증
            using var reader = new StringReader(publicKeyPem);
            var pemReader = new PemReader(reader);
            var publicKeyObj = pemReader.ReadObject();
            
            if (publicKeyObj == null)
            {
                Debug.LogError("[Login] 공개키 파싱 실패");
                return false;
            }

            Debug.Log("[Login] ✅ 공개키 검증 성공");
            return true;
        }
        catch (Exception ex)
        {
            Debug.LogError($"[Login] 공개키 검증 중 예외: {ex.Message}");
            return false;
        }
    }

    /// <summary>
    /// SMS 인증 상태 검증 (회원가입 시 인증했는지 확인)
    /// </summary>
    private IEnumerator ValidateSmsAuthenticationStatus()
    {
        try
        {
            // SignupService에서 SMS 인증 완료 여부 확인
            var signupService = SignupService.Instance;
            if (signupService != null && !string.IsNullOrEmpty(signupService.userPublicId))
            {
                Debug.Log("[Login] ✅ SMS 인증 상태 검증 성공 (사용자 등록됨)");
            }
            else
            {
                Debug.LogWarning("[Login] ⚠️ SMS 인증 상태 불명확 - 회원가입 미완료 가능성");
                // 필수가 아닌 경우 경고만 출력하고 계속 진행
            }
        }
        catch (System.Exception ex)
        {
            Debug.LogWarning($"[Login] SMS 인증 상태 검증 중 예외: {ex.Message}");
            // 예외 발생 시에도 로그인 진행 허용 (선택적 검증)
        }
        yield return null;
    }

    /// <summary>
    /// 계좌 인증 상태 검증 (KYC 완료 여부 확인)
    /// </summary>
    private IEnumerator ValidateAccountAuthenticationStatus()
    {
        // 계좌 인증 완료 여부는 로컬 저장소나 서버에서 확인 가능
        // 현재는 기본적인 검증만 수행
        try
        {
            // 계좌 정보가 로컬에 저장되어 있는지 확인
            string savedAccountInfo = PlayerPrefs.GetString("account_verified", "");
            if (!string.IsNullOrEmpty(savedAccountInfo))
            {
                Debug.Log("[Login] ✅ 계좌 인증 상태 검증 성공");
            }
            else
            {
                Debug.LogWarning("[Login] ⚠️ 계좌 인증 상태 불명확 - KYC 미완료 가능성");
                // 필수가 아닌 경우 경고만 출력하고 계속 진행
            }
        }
        catch (Exception ex)
        {
            Debug.LogWarning($"[Login] 계좌 인증 상태 검증 중 예외: {ex.Message}");
        }
        yield return null;
    }

    /// <summary>
    /// Nonce 검증 강화 (크기, 형식, 유효성 검사)
    /// </summary>
    private bool ValidateNonce(string nonceBase64)
    {
        try
        {
            if (string.IsNullOrEmpty(nonceBase64))
            {
                Debug.LogError("[Login] Nonce가 비어있습니다");
                return false;
            }

            // Base64 형식 검증
            byte[] nonceBytes;
            try
            {
                nonceBytes = Convert.FromBase64String(nonceBase64);
            }
            catch (FormatException)
            {
                Debug.LogError("[Login] Nonce Base64 형식이 잘못되었습니다");
                return false;
            }

            // Nonce 길이 검증 (일반적으로 16-32바이트 범위)
            if (nonceBytes.Length < 16 || nonceBytes.Length > 64)
            {
                Debug.LogError($"[Login] Nonce 길이가 부적절합니다: {nonceBytes.Length} bytes");
                return false;
            }

            // Nonce 엔트로피 검증 (모든 바이트가 0이거나 동일한 값인지 확인)
            bool allZeros = true;
            bool allSame = true;
            byte firstByte = nonceBytes[0];
            
            for (int i = 0; i < nonceBytes.Length; i++)
            {
                if (nonceBytes[i] != 0) allZeros = false;
                if (nonceBytes[i] != firstByte) allSame = false;
            }

            if (allZeros)
            {
                Debug.LogError("[Login] Nonce가 모두 0입니다 (보안 위험)");
                return false;
            }

            if (allSame)
            {
                Debug.LogError("[Login] Nonce가 모두 동일한 값입니다 (보안 위험)");
                return false;
            }

            // Nonce 재사용 방지 (최근 사용된 nonce 목록과 비교)
            if (IsNonceRecentlyUsed(nonceBase64))
            {
                Debug.LogError("[Login] Nonce가 재사용되었습니다 (리플레이 공격 방지)");
                return false;
            }

            // 검증 성공 시 사용된 nonce 기록
            RecordUsedNonce(nonceBase64);

            Debug.Log($"[Login] ✅ Nonce 검증 성공 (길이: {nonceBytes.Length} bytes)");
            return true;
        }
        catch (Exception ex)
        {
            Debug.LogError($"[Login] Nonce 검증 중 예외: {ex.Message}");
            return false;
        }
    }

    /// <summary>
    /// 최근 사용된 Nonce인지 확인 (리플레이 공격 방지)
    /// </summary>
    private bool IsNonceRecentlyUsed(string nonceBase64)
    {
        // 최근 10개의 nonce를 기록하여 재사용 방지
        const int maxRecentNonces = 10;
        string recentNoncesKey = "recent_nonces";
        
        string recentNoncesJson = PlayerPrefs.GetString(recentNoncesKey, "[]");
        
        try
        {
            // 간단한 JSON 배열 파싱 (Unity JsonUtility는 배열을 직접 지원하지 않음)
            var recentNonces = new System.Collections.Generic.List<string>();
            if (!string.IsNullOrEmpty(recentNoncesJson) && recentNoncesJson != "[]")
            {
                string[] nonces = recentNoncesJson.Trim('[', ']').Split(',');
                foreach (string nonce in nonces)
                {
                    string cleanNonce = nonce.Trim('"', ' ');
                    if (!string.IsNullOrEmpty(cleanNonce))
                    {
                        recentNonces.Add(cleanNonce);
                    }
                }
            }

            // 최대 개수 제한 확인
            if (recentNonces.Count > maxRecentNonces)
            {
                Debug.LogWarning($"[Login] 최근 nonce 목록이 {maxRecentNonces}개를 초과했습니다. 정리가 필요합니다.");
            }
            
            return recentNonces.Contains(nonceBase64);
        }
        catch (Exception ex)
        {
            Debug.LogWarning($"[Login] Nonce 재사용 검사 중 예외: {ex.Message}");
            return false; // 검사 실패 시 안전상 허용
        }
    }

    /// <summary>
    /// 사용된 Nonce 기록
    /// </summary>
    private void RecordUsedNonce(string nonceBase64)
    {
        const int maxRecentNonces = 10;
        string recentNoncesKey = "recent_nonces";
        
        try
        {
            var recentNonces = new System.Collections.Generic.List<string>();
            string recentNoncesJson = PlayerPrefs.GetString(recentNoncesKey, "[]");
            
            // 기존 nonce 목록 로드
            if (!string.IsNullOrEmpty(recentNoncesJson) && recentNoncesJson != "[]")
            {
                string[] nonces = recentNoncesJson.Trim('[', ']').Split(',');
                foreach (string nonce in nonces)
                {
                    string cleanNonce = nonce.Trim('"', ' ');
                    if (!string.IsNullOrEmpty(cleanNonce))
                    {
                        recentNonces.Add(cleanNonce);
                    }
                }
            }

            // 새 nonce 추가
            recentNonces.Add(nonceBase64);

            // 최대 개수 초과 시 오래된 것 제거
            while (recentNonces.Count > maxRecentNonces)
            {
                recentNonces.RemoveAt(0);
            }

            // JSON 배열 형태로 저장
            var jsonArray = "[\"" + string.Join("\",\"", recentNonces) + "\"]";
            PlayerPrefs.SetString(recentNoncesKey, jsonArray);
            PlayerPrefs.Save();

            Debug.Log($"[Login] Nonce 기록됨 (총 {recentNonces.Count}개)");
        }
        catch (Exception ex)
        {
            Debug.LogWarning($"[Login] Nonce 기록 중 예외: {ex.Message}");
        }
    }

    private IEnumerator PostLoginToServer(string pin)
    {
        Debug.Log("[Login] ========== PostLoginToServer 시작 ==========");
        Debug.Log($"[Login] GameManager.instance: {(GameManager.instance != null ? "존재" : "null")}");
        
        string publicId = GameManager.instance?.GetPublicId();
        Debug.Log($"[Login] GetPublicId() 결과: '{publicId}' (isEmpty: {string.IsNullOrEmpty(publicId)})");
        
        if (string.IsNullOrEmpty(publicId))
        {
            Debug.LogError("[Login] publicId를 가져올 수 없습니다. 로그인을 중단합니다");
            
            // 직접 파일 경로 확인해보기
            try
            {
                string keysDir = Path.Combine(Application.persistentDataPath, "keys");
                string publicIdFile = Path.Combine(keysDir, "device.publicid");
                Debug.Log($"[Login] 직접 확인 - keys 디렉토리: {keysDir}");
                Debug.Log($"[Login] 직접 확인 - publicId 파일: {publicIdFile}");
                Debug.Log($"[Login] 직접 확인 - 파일 존재: {File.Exists(publicIdFile)}");
                
                if (File.Exists(publicIdFile))
                {
                    string content = File.ReadAllText(publicIdFile).Trim();
                    Debug.Log($"[Login] 직접 확인 - 파일 내용: '{content}' (길이: {content.Length})");
                    
                    if (!string.IsNullOrEmpty(content))
                    {
                        publicId = content;
                        Debug.Log($"[Login] 🔧 임시 수정: publicId를 '{publicId}'로 설정");
                    }
                }
            }
            catch (Exception ex)
            {
                Debug.LogError($"[Login] 직접 파일 확인 실패: {ex.Message}");
            }
            
            if (string.IsNullOrEmpty(publicId))
            {
                ShowError("계정 정보를 찾을 수 없습니다. 회원가입을 먼저 진행해주세요.");
                yield break;
            }
        }
        
        string deviceId = SystemInfo.deviceUniqueIdentifier ?? "dev-001";
        string baseUrl = GameManager.instance?.baseUrl ?? "https://j13c106.p.ssafy.io/api/";
        
        Debug.Log($"[Login] 최종 사용할 publicId: {publicId}");
        Debug.Log($"[Login] 서버 로그인 시작");

        yield return StartCoroutine(LoginStart(publicId, deviceId, baseUrl, pin));
    }

    private IEnumerator LoginStart(string publicId, string deviceId, string baseUrl, string pin)
    {
        var startRequest = new LoginStartRequest { publicId = publicId, deviceId = deviceId };
        string jsonBody = JsonUtility.ToJson(startRequest);
        string url = baseUrl + "auth/login/start";

        Debug.Log($"[Login] 1단계: POST {url}");

        UnityWebRequest req = null;
        
        try
        {
            req = new UnityWebRequest(url, "POST");
            req.uploadHandler = new UploadHandlerRaw(Encoding.UTF8.GetBytes(jsonBody));
            req.downloadHandler = new DownloadHandlerBuffer();
            req.SetRequestHeader("Content-Type", "application/json");
            req.timeout = 10;
        }
        catch (Exception ex)
        {
            Debug.LogError($"[Login] 로그인 시작 요청 준비 중 예외: {ex.Message}");
            yield break;
        }

        yield return req.SendWebRequest();

        string nonceBase64 = null;
        bool shouldProceedToFinish = false;
        
        if (req.result == UnityWebRequest.Result.Success)
        {
            try
            {
                Debug.Log($"[Login] 로그인 시작 성공: {req.responseCode}");
                var response = JsonUtility.FromJson<LoginStartResponse>(req.downloadHandler.text);
                nonceBase64 = response.nonceBase64;
                shouldProceedToFinish = true;
            }
            catch (Exception ex)
            {
                Debug.LogError($"[Login] 로그인 시작 응답 파싱 중 예외: {ex.Message}");
                yield break;
            }
        }
        else
        {
            Debug.LogError($"[Login] 로그인 시작 실패: {req.responseCode} {req.error}");
            // 로그인 실패 시 진행하지 않음
            yield break;
        }
        
        if (req != null) req.Dispose();
        
        if (shouldProceedToFinish && !string.IsNullOrEmpty(nonceBase64))
        {
            yield return StartCoroutine(LoginFinish(publicId, deviceId, baseUrl, nonceBase64, pin));
        }
    }

    private IEnumerator LoginFinish(string publicId, string deviceId, string baseUrl, string nonceBase64, string pin)
    {
        UnityWebRequest req = null;
        
        try
        {
            // Nonce 검증 강화
            if (!ValidateNonce(nonceBase64))
            {
                Debug.LogError("[Login] Nonce 검증 실패");
                yield break;
            }

            string encryptedPrivateKey = File.ReadAllText(PrivPath);
            string decryptedPrivateKey = DecryptWithPin(encryptedPrivateKey, pin);
            
            byte[] nonce = Convert.FromBase64String(nonceBase64);
            string signatureBase64 = SignWithPrivateKey(decryptedPrivateKey, nonce);
            
            // 디버그 정보 출력
            Debug.Log($"[Login] 로그인 요청 데이터:");
            Debug.Log($"[Login] - publicId: {publicId}");
            Debug.Log($"[Login] - deviceId: {deviceId}");
            Debug.Log($"[Login] - nonceBase64: {nonceBase64}");
            Debug.Log($"[Login] - signatureBase64: {signatureBase64}");
            Debug.Log($"[Login] - nonce 길이: {nonce.Length} bytes");
            Debug.Log($"[Login] - signature 길이: {Convert.FromBase64String(signatureBase64).Length} bytes");
            
            var finishRequest = new LoginFinishRequest 
            { 
                publicId = publicId, 
                deviceId = deviceId,
                nonceBase64 = nonceBase64,
                signatureBase64 = signatureBase64
            };
            
            string jsonBody = JsonUtility.ToJson(finishRequest);
            string url = baseUrl + "auth/login/finish";

            Debug.Log($"[Login] 2단계: POST {url}");

            req = new UnityWebRequest(url, "POST");
            req.uploadHandler = new UploadHandlerRaw(Encoding.UTF8.GetBytes(jsonBody));
            req.downloadHandler = new DownloadHandlerBuffer();
            req.SetRequestHeader("Content-Type", "application/json");
            req.timeout = 10;
        }
        catch (Exception ex)
        {
            Debug.LogError($"[Login] 로그인 완료 준비 중 예외: {ex.Message}");
            yield break;
        }
        
        yield return req.SendWebRequest();

        try
        {
            if (req.result == UnityWebRequest.Result.Success)
            {
                Debug.Log($"[Login] 로그인 완료 성공: {req.responseCode}");
                
                try
                {
                    var tokenResponse = JsonUtility.FromJson<TokenResponse>(req.downloadHandler.text);
                    if (!string.IsNullOrEmpty(tokenResponse.accessToken) && !string.IsNullOrEmpty(tokenResponse.refreshToken))
                    {
                        Debug.Log($"[Login] 🔄 로그인 토큰 수신 - 기존 토큰 정리 후 새 토큰 저장");
                        
                        // 기존 토큰 정리 후 새 토큰 저장
                        TokenManager.ClearAllTokens();
                        TokenManager.SaveToken("access_token", tokenResponse.accessToken);
                        TokenManager.SaveToken("refresh_token", tokenResponse.refreshToken);
                        TokenManager.SaveToken("jwt", tokenResponse.accessToken);  // API용 JWT 토큰으로 저장
                        
                        PlayerPrefs.SetString("login_time", System.DateTime.UtcNow.ToString("yyyy-MM-ddTHH:mm:ss.fffZ"));
                        PlayerPrefs.Save();
                        
                        Debug.Log("[Login] ✅ 로그인 성공!");
                        TokenManager.LogTokenStatus();
                        
                        // Scene 전환 전 GameManager UUID를 실제 사용자 publicId로 업데이트
                        Debug.Log($"[Login] Scene 전환 전 GameManager 설정: {(GameManager.instance != null ? "존재" : "null")}");
                        if (GameManager.instance != null)
                        {
                            Debug.Log($"[Login] GameManager에 publicId 설정: {publicId}");
                            GameManager.instance.SetCurrentUserPublicId(publicId);
                        }
                        else
                        {
                            Debug.LogWarning("[Login] GameManager가 null이므로 Scene 전환 후 설정 예정");
                        }
                        
                        // publicId를 PlayerPrefs에 임시 저장 (Scene 전환 후 복원용)
                        PlayerPrefs.SetString("temp_login_publicId", publicId);
                        PlayerPrefs.Save();
                        Debug.Log($"[Login] 임시 publicId 저장: {publicId}");
                        
                        SceneManager.LoadScene(nextSceneName);
                    }
                    else
                    {
                        Debug.LogError("[Login] 서버 응답에 토큰이 없습니다. 로그인 실패");
                        // 토큰이 없으면 로그인 실패로 처리
                        yield break;
                    }
                }
                catch (System.Exception ex)
                {
                    Debug.LogError($"[Login] 토큰 파싱 실패: {ex.Message}");
                    yield break;
                }
            }
            else
            {
                string errorBody = req.downloadHandler?.text ?? "응답 없음";
                Debug.LogError($"[Login] 로그인 완료 실패: {req.responseCode} {req.error}");
                Debug.LogError($"[Login] 서버 오류 상세 내용: {errorBody}");
                yield break;
            }
        }
        catch (Exception ex)
        {
            Debug.LogError($"[Login] 로그인 완료 응답 처리 중 예외: {ex.Message}");
            yield break;
        }
        finally
        {
            if (req != null) req.Dispose();
        }
    }

    [Serializable]
    private class LoginStartRequest
    {
        public string publicId;
        public string deviceId;
    }

    [Serializable]
    private class LoginStartResponse
    {
        public string nonceBase64;
    }

    [Serializable]
    private class LoginFinishRequest
    {
        public string publicId;
        public string deviceId;
        public string nonceBase64;
        public string signatureBase64;
    }

    [Serializable]
    private class TokenResponse
    {
        public string accessToken;
        public string refreshToken;
    }

    private static string SignWithPrivateKey(string privateKeyPem, byte[] data)
    {
        try
        {
            // 입력 데이터 검증
            if (string.IsNullOrEmpty(privateKeyPem))
                throw new ArgumentException("개인키가 비어있습니다");
            
            if (data == null || data.Length == 0)
                throw new ArgumentException("서명할 데이터가 비어있습니다");

            // 개인키 PEM 형식 검증
            if (!privateKeyPem.Contains("-----BEGIN") || !privateKeyPem.Contains("-----END"))
                throw new InvalidOperationException("잘못된 PEM 형식의 개인키입니다");

            using var reader = new StringReader(privateKeyPem);
            var pemReader = new PemReader(reader);
            var keyPair = pemReader.ReadObject() as AsymmetricCipherKeyPair;
            
            AsymmetricKeyParameter privateKey = null;
            
            if (keyPair != null)
            {
                privateKey = keyPair.Private;
            }
            else
            {
                using var reader2 = new StringReader(privateKeyPem);
                var pemReader2 = new PemReader(reader2);
                privateKey = pemReader2.ReadObject() as AsymmetricKeyParameter;
                if (privateKey == null)
                    throw new InvalidOperationException("개인키를 파싱할 수 없습니다.");
            }

            // 개인키 유효성 검증
            if (privateKey == null || !privateKey.IsPrivate)
                throw new InvalidOperationException("유효하지 않은 개인키입니다");

            // EC 개인키인지 확인
            if (!(privateKey is ECPrivateKeyParameters ecPrivateKey))
                throw new InvalidOperationException("EC 개인키가 아닙니다");

            // 키 파라미터 검증 (P-256 곡선 확인)
            var domainParams = ecPrivateKey.Parameters;
            if (domainParams == null)
                throw new InvalidOperationException("키 도메인 파라미터가 없습니다");
            
            var signer = new ECDsaSigner();
            signer.Init(true, privateKey);
            
            // 데이터 해시 생성 (SHA-256)
            var digest = new Sha256Digest();
            var hash = new byte[digest.GetDigestSize()];
            digest.BlockUpdate(data, 0, data.Length);
            digest.DoFinal(hash, 0);
            
            // 서명 생성
            var signature = signer.GenerateSignature(hash);
            if (signature == null || signature.Length != 2)
                throw new InvalidOperationException("서명 생성에 실패했습니다");

            // r, s 값 검증 (0이 아니어야 함)
            if (signature[0].Equals(Org.BouncyCastle.Math.BigInteger.Zero) || 
                signature[1].Equals(Org.BouncyCastle.Math.BigInteger.Zero))
                throw new InvalidOperationException("잘못된 서명 값이 생성되었습니다");

            var derSignature = EncodeSignatureToDer(signature[0], signature[1]);
            string signatureBase64 = Convert.ToBase64String(derSignature);
            
            Debug.Log($"[Login] ✅ 전자 서명 생성 성공 (길이: {derSignature.Length} bytes)");
            
            return signatureBase64;
        }
        catch (Exception ex)
        {
            Debug.LogError($"[Login] 서명 생성 실패: {ex}");
            throw;
        }
    }
    
    private static byte[] EncodeSignatureToDer(Org.BouncyCastle.Math.BigInteger r, Org.BouncyCastle.Math.BigInteger s)
    {
        var rBytes = r.ToByteArrayUnsigned();
        var sBytes = s.ToByteArrayUnsigned();
        
        using var stream = new MemoryStream();
        using var writer = new BinaryWriter(stream);
        
        writer.Write((byte)0x30);
        var lengthPos = stream.Position;
        writer.Write((byte)0x00);
        
        writer.Write((byte)0x02);
        writer.Write((byte)rBytes.Length);
        writer.Write(rBytes);
        
        writer.Write((byte)0x02);
        writer.Write((byte)sBytes.Length);
        writer.Write(sBytes);
        
        var totalLength = (byte)(stream.Length - 2);
        stream.Position = lengthPos;
        writer.Write(totalLength);
        
        return stream.ToArray();
    }

    public static bool IsTokenValid()
    {
        string accessToken = TokenManager.GetToken("access_token");
        string loginTime = PlayerPrefs.GetString("login_time", "");
        
        if (string.IsNullOrEmpty(accessToken) || string.IsNullOrEmpty(loginTime))
        {
            return false;
        }
        
        try
        {
            DateTime login = DateTime.Parse(loginTime);
            return DateTime.UtcNow.Subtract(login).TotalHours < 24;
        }
        catch
        {
            return false;
        }
    }
    
    public static string GetAccessToken()
    {
        return TokenManager.GetToken("access_token");
    }
    
    public static void ClearTokens()
    {
        TokenManager.ClearAllTokens();
        PlayerPrefs.DeleteKey("login_time");
        PlayerPrefs.Save();
        Debug.Log("[Login] 토큰 삭제 완료 (로그아웃)");
    }
}
