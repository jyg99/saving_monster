using System;
using System.IO;
using System.Text;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.Networking;
using UnityEngine.UIElements;
using System.Security.Cryptography;

public class PinForm : MonoBehaviour
{
    // 영구 저장 폴더 경로 (플랫폼별 안전한 앱 전용 경로)
    private static string KeyDir     => Path.Combine(Application.persistentDataPath, "keys");
    private static string PrivPath   => Path.Combine(KeyDir, "device.key.pem");
    private static string PubPath    => Path.Combine(KeyDir, "device.pub.pem");

    // UI wiring
    private UIDocument doc;
    private Button nextBtn;
    private TextField pinHidden;

    void OnEnable()
    {
        doc = GetComponent<UIDocument>();
        if (doc != null)
        {
            var root = doc.rootVisualElement;
            nextBtn = root?.Q<Button>("NextBtn");
            pinHidden = root?.Q<TextField>("PinHidden");
            if (nextBtn != null)
            {
                nextBtn.clicked -= OnNextClicked;
                nextBtn.clicked += OnNextClicked;
            }
        }
    }

    void OnNextClicked()
    {
        var pin = pinHidden != null ? (pinHidden.value ?? "").Trim() : "";
        Debug.Log($"[PinForm] Next clicked, pin='{pin}' (len={pin.Length})");

        // 간단한 검증: 숫자 4~6자리
        bool isDigits = true;
        for (int i = 0; i < pin.Length; i++) if (!char.IsDigit(pin[i])) { isDigits = false; break; }
        if (string.IsNullOrEmpty(pin) || pin.Length < 4 || pin.Length > 6 || !isDigits)
        {
            Debug.LogWarning("[PinForm] PIN 형식이 올바르지 않습니다 (숫자 4~6자리)");
            return;
        }

        // TODO: 필요 시 PIN을 사용한 추가 검증/암호화 로직 연결
        Enroll();
    }

    public async void Enroll()
    {
        string publicId = "01K5EH84AHVD08NADY6F5DP11T"; // TODO: GameManager.uuid 등으로 교체 가능
        string deviceId = SystemInfo.deviceUniqueIdentifier ?? "dev-001";

        var (privPem, pubPem) = LoadOrCreateKeys();     // ← persistentDataPath에 저장/로드
        string pubDerB64 = PemToBase64(pubPem);

        Debug.Log("POST /api/auth/enroll  (공개키 등록)");

        var body = new EnrollRequest { publicId = publicId, deviceId = deviceId, publicKeyPem = pubDerB64 };
        string jsonBody = JsonUtility.ToJson(body);
        Debug.Log($"[PinForm] Enroll body: {jsonBody}");

        string baseUrl = GameManager.instance?.baseUrl ?? "http://J13C106.p.ssafy.io:8080/api/";
        string url = baseUrl + "auth/enroll";

        using (var req = new UnityWebRequest(url, "POST"))
        {
            req.uploadHandler   = new UploadHandlerRaw(Encoding.UTF8.GetBytes(jsonBody));
            req.downloadHandler = new DownloadHandlerBuffer();
            req.SetRequestHeader("Content-Type", "application/json");

            var op = req.SendWebRequest();
            while (!op.isDone) await Task.Yield();

            if (req.result == UnityWebRequest.Result.Success)
            {
                Debug.Log($"▶ status {req.responseCode}");
                Debug.Log($"▶ response {req.downloadHandler.text}");

                // 성공 시 다음 단계로 이동
                var router = GetComponent<AppRouter>();
                if (router != null)
                {
                    router.Navigate("CardSelect");
                }
            }
            elsex
            {
                Debug.LogError($"Request failed: {req.error}");
                Debug.LogError($"Body: {req.downloadHandler?.text}");
            }
        }
    }

    [Serializable]
    private class EnrollRequest
    {
        public string publicId;
        public string deviceId;
        public string publicKeyPem;
    }

    private (string privPem, string pubPem) LoadOrCreateKeys()
    {
        try
        {
            Directory.CreateDirectory(KeyDir); // 없으면 생성

            if (File.Exists(PrivPath) && File.Exists(PubPath))
            {
                // 앱 재시작 후에도 여기서 다시 읽혀서 계속 재사용됩니다.
                return (File.ReadAllText(PrivPath), File.ReadAllText(PubPath));
            }

            using (var ecdsa = CreateP256())
            {
                byte[] privDer = ecdsa.ExportPkcs8PrivateKey();
                byte[] pubDer  = ecdsa.ExportSubjectPublicKeyInfo();

                string privPem = ToPem("PRIVATE KEY", privDer);
                string pubPem  = ToPem("PUBLIC KEY",  pubDer);

                File.WriteAllText(PrivPath, privPem);
                File.WriteAllText(PubPath,  pubPem);

                Debug.Log($"✅ Generated keys at: {KeyDir}");
                return (privPem, pubPem);
            }
        }
        catch (Exception ex)
        {
            Debug.LogError($"Key load/create failed: {ex}");
            throw;
        }
    }

    private static string PemToBase64(string pem)
    {
        return pem.Replace("-----BEGIN PUBLIC KEY-----", "")
                  .Replace("-----END PUBLIC KEY-----", "")
                  .Replace("\n", "")
                  .Replace("\r", "")
                  .Trim();
    }

    private static string ToPem(string type, byte[] der)
    {
        string base64 = Convert.ToBase64String(der, Base64FormattingOptions.InsertLineBreaks);
        return $"-----BEGIN {type}-----\n{base64}\n-----END {type}-----";
    }

    // P-256 키 생성 호환 경로(여러 시도 순차 적용)
    private static ECDsa CreateP256()
    {
        // 1) 기본 팩토리 후 GenerateKey 시도 (Unity 일부 런타임에서 이 경로만 구현됨)
        try
        {
            var e = ECDsa.Create();
            e.GenerateKey(ECCurve.NamedCurves.nistP256);
            return e;
        }
        catch (Exception ex)
        {
            Debug.LogWarning($"[PinForm] ECDsa.Create()+GenerateKey 실패: {ex.Message}");
        }

        // 2) 곡선 지정 팩토리 시도
        try
        {
            return ECDsa.Create(ECCurve.NamedCurves.nistP256);
        }
        catch (Exception ex)
        {
            Debug.LogError($"[PinForm] ECDsa.Create(curve) 실패: {ex.Message}");
        }

        throw new NotImplementedException("P-256 ECDSA 생성이 현재 런타임에서 지원되지 않습니다. (BouncyCastle 연동 필요)");
    }
}