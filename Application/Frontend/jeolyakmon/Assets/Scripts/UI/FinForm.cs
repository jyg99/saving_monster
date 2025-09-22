using System;
using System.IO;
using System.Text;
using System.Threading.Tasks;
using System.Security.Cryptography;
using UnityEngine;
using UnityEngine.Networking;
using UnityEngine.UIElements;
using Org.BouncyCastle.Crypto;
using Org.BouncyCastle.Crypto.Generators;
using Org.BouncyCastle.Crypto.Parameters;
using Org.BouncyCastle.Security;
using Org.BouncyCastle.Pkcs;
using Org.BouncyCastle.X509;
using Org.BouncyCastle.Asn1.X9;
using Org.BouncyCastle.Asn1;
using Org.BouncyCastle.OpenSsl;
using Org.BouncyCastle.Asn1.X509;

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

        // 간단한 검증: 숫자 6자리 고정
        bool isDigits = true;
        for (int i = 0; i < pin.Length; i++) if (!char.IsDigit(pin[i])) { isDigits = false; break; }
        if (string.IsNullOrEmpty(pin) || pin.Length != 6 || !isDigits)
        {
            Debug.LogWarning("[PinForm] PIN 형식이 올바르지 않습니다 (숫자 6자리 필수)");
            return;
        }

        // TODO: 필요 시 PIN을 사용한 추가 검증/암호화 로직 연결
        Enroll();
    }
    
    static string EnsureSpkiBase64(string pem)
    {
        // 이미 헤더 없는 Base64라면 그대로 반환
        if (!pem.TrimStart().StartsWith("-----"))
        {
            // 간단 검증: Base64 디코딩이 되면 SPKI로 가정
            try { Convert.FromBase64String(pem); return pem; } catch { /* fallthrough */ }
        }

        using var sr = new StringReader(pem);
        var pemObj = new PemReader(sr).ReadObject();

        SubjectPublicKeyInfo spki = pemObj switch
        {
            // -----BEGIN PUBLIC KEY----- (이미 SPKI)
            SubjectPublicKeyInfo s => s,

            // -----BEGIN CERTIFICATE-----
            Org.BouncyCastle.X509.X509Certificate cert => cert.SubjectPublicKeyInfo,

            // -----BEGIN EC PUBLIC KEY----- (SEC1) → SPKI로 감싸기
            ECPublicKeyParameters ecPub => SubjectPublicKeyInfoFactory.CreateSubjectPublicKeyInfo(ecPub),

            // 혹시 개인키만 들어온 경우(오류)
            ECPrivateKeyParameters => throw new ArgumentException("EC private key provided; need public key"),
            _ => throw new ArgumentException($"Unsupported PEM type: {pemObj?.GetType().Name}")
        };

        byte[] der = spki.GetDerEncoded();
        return Convert.ToBase64String(der);
    }

    

    public async void Enroll()
    {
        // 서버에서 받은 publicId 사용, 없으면 폴백
        string publicId = SignupService.Instance?.userPublicId ?? GameManager.instance?.uuid ?? "dev-fallback-id";
        string deviceId = SystemInfo.deviceUniqueIdentifier ?? "dev-001";

        Debug.Log($"[PinForm] 사용할 publicId(raw): '{publicId}' (len={(publicId ?? "").Length})");

        var (privPem, pubPem) = LoadOrCreateKeys();     // ← persistentDataPath에 저장/로드

        Debug.Log("POST /api/auth/enroll  (공개키 등록)");
        Debug.Log($"[PinForm] 전송할 공개키 PEM:\n{pubPem}");

        bool isPem = pubPem.TrimStart().StartsWith("-----BEGIN PUBLIC KEY-----");
        Debug.Log($"[PinForm] 공개키 형식: {(isPem ? "PEM(SPKI)" : "UNKNOWN")} | PEM length={pubPem.Length}");

        Debug.Log($"[PinForm] 공개키 {pubPem}");




        // 서버 스펙: PEM 문자열(SPKI) 권장 → PEM 그대로 전송
        // 참고: 검증용 프리뷰(필요 시 주석 해제)
        string derB64 = PemToBase64(pubPem);
        Debug.Log($"[PinForm] SPKI base64 preview: {derB64.Substring(0, Math.Min(16, derB64.Length))}... | len={derB64.Length}");
        Debug.Log($"[PinForm] 변환됐니?: {derB64}");
        // 요구사항: compact SPKI DER(Base64) 전송 (~88자, MFkw... 접두)
        var body = new EnrollRequest { publicId = publicId, deviceId = deviceId, publicKeyPem = derB64 };
        string jsonBody = JsonUtility.ToJson(body);
        Debug.Log($"[PinForm] Enroll body(publicId field 확인): {jsonBody}");

        string baseUrl = GameManager.instance?.baseUrl ?? "http://J13C106.p.ssafy.io:8080/api/";
        string url = baseUrl + "auth/enroll";

        Debug.Log($"[PinForm] POST URL: {url}");

        using (var req = new UnityWebRequest(url, "POST"))
        {
            req.uploadHandler = new UploadHandlerRaw(Encoding.UTF8.GetBytes(jsonBody));
            req.downloadHandler = new DownloadHandlerBuffer();
            req.SetRequestHeader("Content-Type", "application/json");

            var op = req.SendWebRequest();
            while (!op.isDone) await Task.Yield();

            if (req.result == UnityWebRequest.Result.Success)
            {
                Debug.Log($"▶ status {req.responseCode}");
                Debug.Log($"▶ response {req.downloadHandler.text}");

                // 성공 시 다음 단계로 이동: PIN → AccountForm (안전 가드)
                if (this == null || gameObject == null)
                {
                    Debug.Log("[PinForm] 완료 콜백 시점에 PinForm이 파괴됨. 네비게이션 스킵");
                    return;
                }
                var router = UnityEngine.Object.FindFirstObjectByType<AppRouter>();
                if (router != null)
                {
                    router.Navigate("AccountForm");
                }
            }
            else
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

            var (privPem, pubPem) = CreateP256KeyPair();

            File.WriteAllText(PrivPath, privPem);
            File.WriteAllText(PubPath, pubPem);

            Debug.Log($"✅ Generated P-256 keys with BouncyCastle at: {KeyDir}");
            return (privPem, pubPem);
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

    // P-256 키 생성: .NET 우선 → 실패 시 BouncyCastle 폴백
    static (string privPem, string pubPem) CreateP256KeyPair()
    {
        // 1) .NET 경로 시도 (named curve OID가 포함된 SPKI 생성)
        try
        {
            using var ecdsa = ECDsa.Create(ECCurve.NamedCurves.nistP256);

            byte[] pkcs8 = ecdsa.ExportPkcs8PrivateKey();
            byte[] spki  = ecdsa.ExportSubjectPublicKeyInfo();

            string privPemDotNet = PemEncode("PRIVATE KEY", pkcs8);
            string pubPemDotNet  = PemEncode("PUBLIC KEY",  spki);

            string preview = Convert.ToBase64String(spki);
            Debug.Log($"[PinForm] .NET SPKI preview: {preview.Substring(0, Math.Min(16, preview.Length))}...");
            return (privPemDotNet, pubPemDotNet);
        }
        catch (Exception ex)
        {
            Debug.LogWarning($"[PinForm] .NET ECDSA 경로 실패 → BC 폴백 사용: {ex.Message}");
        }

        // 2) BouncyCastle 폴백 (secp256r1)
        var gen = new ECKeyPairGenerator();
        var rnd = new SecureRandom();
        var oid = ECNamedCurveTable.GetOid("secp256r1");
        gen.Init(new ECKeyGenerationParameters(oid, rnd));
        AsymmetricCipherKeyPair kp = gen.GenerateKeyPair();

        var privInfo = PrivateKeyInfoFactory.CreatePrivateKeyInfo(kp.Private);
        var pubInfo  = SubjectPublicKeyInfoFactory.CreateSubjectPublicKeyInfo(kp.Public);

        byte[] pkcs8Der = privInfo.GetEncoded();
        byte[] spkiDer  = pubInfo.GetEncoded();

        string privPem = ToPem("PRIVATE KEY", pkcs8Der);
        string pubPem  = ToPem("PUBLIC KEY",  spkiDer);

        // 진단 로그: 개인키/공개키 요약
        var ecPriv = (ECPrivateKeyParameters)kp.Private;
        var ecPub  = (ECPublicKeyParameters)kp.Public;
        string dHex = ecPriv.D.ToString(16);
        string xHex = ecPub.Q.AffineXCoord.ToBigInteger().ToString(16);
        string yHex = ecPub.Q.AffineYCoord.ToBigInteger().ToString(16);
        Debug.Log($"[PinForm] BC priv(D) hex preview: {SubstringSafe(dHex, 0, 16)}... len={dHex.Length}");
        Debug.Log($"[PinForm] BC pub(X)  hex preview: {SubstringSafe(xHex, 0, 16)}... len={xHex.Length}");
        Debug.Log($"[PinForm] BC pub(Y)  hex preview: {SubstringSafe(yHex, 0, 16)}... len={yHex.Length}");

        string previewBc = Convert.ToBase64String(spkiDer);
        Debug.Log($"[PinForm] BC SPKI preview: {previewBc.Substring(0, Math.Min(16, previewBc.Length))}... len={previewBc.Length}");
        return (privPem, pubPem);

        static string PemEncode(string type, byte[] der)
        {
            var b64 = Convert.ToBase64String(der);
            var sb = new StringBuilder();
            sb.AppendLine($"-----BEGIN {type}-----");
            for (int i = 0; i < b64.Length; i += 64)
                sb.AppendLine(b64.Substring(i, Math.Min(64, b64.Length - i)));
            sb.AppendLine($"-----END {type}-----");
            return sb.ToString();
        }
    }

    static string SubstringSafe(string s, int start, int len)
    {
        if (string.IsNullOrEmpty(s)) return "";
        int l = Math.Min(len, Math.Max(0, s.Length - start));
        return s.Substring(start, l);
    }

}