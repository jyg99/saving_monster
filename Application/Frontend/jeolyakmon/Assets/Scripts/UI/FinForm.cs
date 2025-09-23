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

public class PinForm : MonoBehaviour, IScreenValidator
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
        // NextBtn은 AppRouter에서 처리됨
        Debug.Log("[PinForm] NextBtn은 AppRouter에서 처리됨");
        }
    }

    // IScreenValidator 구현
    public void StartValidation(System.Action<bool, string> callback)
    {
        var pin = pinHidden != null ? (pinHidden.value ?? "").Trim() : "";
        Debug.Log($"[PinForm] PIN 검증 시작, pin='{pin}' (len={pin.Length})");

        // ✅ 조건 1: PIN 입력 필수
        if (string.IsNullOrEmpty(pin))
        {
            Debug.LogWarning("[PinForm] PIN을 입력해주세요.");
            callback(false, "PIN을 입력해주세요.");
            return;
        }

        // ✅ 조건 2: 6자리 숫자 형식
        bool isDigits = true;
        for (int i = 0; i < pin.Length; i++) if (!char.IsDigit(pin[i])) { isDigits = false; break; }
        if (pin.Length != 6 || !isDigits)
        {
            Debug.LogWarning("[PinForm] PIN 형식이 올바르지 않습니다 (숫자 6자리 필수)");
            callback(false, "PIN은 숫자 6자리로 입력해주세요.");
            return;
        }

        // ✅ 조건 3: 서버 키 등록 성공
        Debug.Log("[PinForm] PIN 형식 검증 통과 - 서버 등록 시작");
        Enroll(pin, callback);
    }

    void OnNextClicked()
    {
        Debug.Log("[PinForm] NextBtn 클릭 -> AppRouter에서 처리됨");
        // AppRouter가 StartValidation을 호출할 예정
    }
    

    public async void Enroll(string userPin, System.Action<bool, string> callback = null)
    {
        // 회원가입 시에는 SignupService에서 서버로부터 받은 실제 publicId 사용
        string publicId = null;
        
        // 1순위: SignupService에서 서버로부터 받은 실제 publicId
        if (SignupService.Instance != null && !string.IsNullOrEmpty(SignupService.Instance.userPublicId))
        {
            publicId = SignupService.Instance.userPublicId;
            Debug.Log($"[PinForm] SignupService에서 publicId 사용: {publicId}");
        }
        else
        {
            // 폴백: 하드코딩된 값 (개발/테스트용)
            publicId = "01K5RAMQMC51KTG4BACNRXVCDR";
            Debug.LogWarning($"[PinForm] SignupService publicId가 없어 폴백값 사용: {publicId}");
        }
        
        string deviceId = SystemInfo.deviceUniqueIdentifier ?? "dev-001";

        Debug.Log($"[PinForm] 사용할 publicId: '{publicId}' (len={(publicId ?? "").Length})");

        var (privPem, pubPem) = LoadOrCreateKeys(userPin);     // ← PIN 기반 암호화 저장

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

        string baseUrl = GameManager.instance?.baseUrl ?? "https://j13c106.p.ssafy.io/api/";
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
                
                try
                {
                    // 서버 응답에서 토큰 파싱
                    string responseText = req.downloadHandler.text;
                    Debug.Log($"[PinForm] 📥 서버 응답 원본: {responseText}");
                    
                    EnrollResponse enrollResponse = JsonUtility.FromJson<EnrollResponse>(responseText);
                    
                    if (enrollResponse != null)
                    {
                        Debug.Log($"[PinForm] 📋 파싱된 응답 - statusCode: {enrollResponse.statusCode}, message: {enrollResponse.message}");
                        
                        // 서버 응답에서 토큰 찾기 (data 안에 있거나 root 레벨에 있을 수 있음)
                        string accessToken = null;
                        string refreshToken = null;
                        string token = null;
                        string jwt = null;
                        
                        // 1순위: data 객체 안에서 찾기
                        if (enrollResponse.data != null)
                        {
                            accessToken = enrollResponse.data.accessToken;
                            refreshToken = enrollResponse.data.refreshToken;
                            token = enrollResponse.data.token;
                            jwt = enrollResponse.data.jwt;
                            Debug.Log("[PinForm] 🔍 data 객체에서 토큰 검색");
                        }
                        
                        // 2순위: root 레벨에서 찾기 (실제 서버 응답 구조)
                        if (string.IsNullOrEmpty(accessToken)) accessToken = enrollResponse.accessToken;
                        if (string.IsNullOrEmpty(refreshToken)) refreshToken = enrollResponse.refreshToken;
                        if (string.IsNullOrEmpty(token)) token = enrollResponse.token;
                        if (string.IsNullOrEmpty(jwt)) jwt = enrollResponse.jwt;
                        
                        Debug.Log($"[PinForm] 🔑 토큰 데이터 확인:");
                        Debug.Log($"  - token: {(!string.IsNullOrEmpty(token) ? "✅ 존재" : "❌ 없음")} (길이: {token?.Length ?? 0})");
                        Debug.Log($"  - accessToken: {(!string.IsNullOrEmpty(accessToken) ? "✅ 존재" : "❌ 없음")} (길이: {accessToken?.Length ?? 0})");
                        Debug.Log($"  - refreshToken: {(!string.IsNullOrEmpty(refreshToken) ? "✅ 존재" : "❌ 없음")} (길이: {refreshToken?.Length ?? 0})");
                        Debug.Log($"  - jwt: {(!string.IsNullOrEmpty(jwt) ? "✅ 존재" : "❌ 없음")} (길이: {jwt?.Length ?? 0})");
                        
                        // 기존 토큰 정리 후 새 토큰 저장
                        Debug.Log("[PinForm] 🔄 핀 등록 토큰 수신 - 기존 토큰 정리 후 새 토큰 저장");
                        GameManager.ClearAllTokens();
                        
                        // 받아온 토큰들을 GameManager에 저장
                        bool tokenSaved = false;
                        
                        if (!string.IsNullOrEmpty(token))
                        {
                            GameManager.SaveTokenToFile("auth_token", token);
                            Debug.Log($"[PinForm] 💾 메인 토큰 저장 완료: {token.Substring(0, Math.Min(20, token.Length))}...");
                            tokenSaved = true;
                        }
                        
                        if (!string.IsNullOrEmpty(accessToken))
                        {
                            // accessToken을 영구 저장
                            GameManager.SaveTokenToFile("access_token", accessToken);
                            Debug.Log($"[PinForm] 💾 액세스 토큰 저장 완료: {accessToken.Substring(0, Math.Min(20, accessToken.Length))}...");
                            
                            // accessToken이 JWT 형식이므로 메모리에도 저장 (앱 종료시 자동 삭제)
                            GameManager.SaveTokenToFile("jwt", accessToken);
                            Debug.Log($"[PinForm] 💾 JWT 토큰 (메모리 저장) 완료: {accessToken.Substring(0, Math.Min(20, accessToken.Length))}...");
                            tokenSaved = true;
                        }
                        
                        if (!string.IsNullOrEmpty(refreshToken))
                        {
                            GameManager.SaveTokenToFile("refresh_token", refreshToken);
                            Debug.Log($"[PinForm] 💾 리프레시 토큰 저장 완료: {refreshToken.Substring(0, Math.Min(20, refreshToken.Length))}...");
                            tokenSaved = true;
                        }
                        
                        if (!string.IsNullOrEmpty(jwt))
                        {
                            GameManager.SaveTokenToFile("jwt_token", jwt);
                            Debug.Log($"[PinForm] 💾 JWT 토큰 저장 완료: {jwt.Substring(0, Math.Min(20, jwt.Length))}...");
                            tokenSaved = true;
                        }
                        
                        if (tokenSaved)
                        {
                            Debug.Log("[PinForm] ✅ 토큰 저장 완료! PIN 등록 성공!");
                            
                            // 회원가입 완료 후 토큰 상태 최종 확인
                            Debug.Log("🎉 [PinForm] 회원가입 완료 - 최종 토큰 상태 확인:");
                            GameManager.LogAllTokens();
                        }
                        else
                        {
                            Debug.LogWarning("[PinForm] ⚠️ 응답에 토큰이 없습니다. 서버 응답을 확인해주세요.");
                            Debug.LogWarning($"[PinForm] 원본 응답: {responseText}");
                        }
                    }
                    else
                    {
                        Debug.LogWarning("[PinForm] ⚠️ 응답 파싱에 실패했습니다.");
                    }
                }
                catch (System.Exception e)
                {
                    Debug.LogError($"[PinForm] ❌ 토큰 파싱 중 오류 발생: {e.Message}");
                    Debug.LogError($"[PinForm] 응답 데이터: {req.downloadHandler.text}");
                }
                
                Debug.Log("[PinForm] ✅ PIN 등록 성공! AppRouter로 성공 콜백 전달");
                // AppRouter로 성공 결과 전달
                callback?.Invoke(true, "PIN 등록 완료");
            }
            else
            {
                Debug.LogError($"Request failed: {req.error}");
                Debug.LogError($"Body: {req.downloadHandler?.text}");
                Debug.LogError("[PinForm] ❌ PIN 등록 실패");

                // AppRouter로 실패 결과 전달
                callback?.Invoke(false, $"PIN 등록 실패: {req.error}");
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

    [Serializable]
    private class EnrollResponse
    {
        public int statusCode;
        public string message;
        public EnrollData data;
        
        // 서버가 직접 토큰을 root 레벨에서 반환하는 경우
        public string accessToken;
        public string refreshToken;
        public string token;
        public string jwt;
    }

    [Serializable]
    private class EnrollData
    {
        public string token;
        public string accessToken;
        public string refreshToken;
        public string jwt;
    }

    private (string privPem, string pubPem) LoadOrCreateKeys(string userPin)
    {
        try
        {
            Directory.CreateDirectory(KeyDir); // 없으면 생성

            if (File.Exists(PrivPath) && File.Exists(PubPath))
            {
                // 암호화된 개인키 복호화 시도
                try
                {
                    var encryptedPriv = File.ReadAllText(PrivPath);
                    var decryptedPriv = DecryptWithPin(encryptedPriv, userPin);
                    var existingPubPem = File.ReadAllText(PubPath); // 공개키는 평문 저장 가능
                    
                    Debug.Log("✅ Successfully decrypted existing private key");
                    return (decryptedPriv, existingPubPem);
                }
                catch (Exception ex)
                {
                    Debug.LogError($"Failed to decrypt private key with provided PIN: {ex.Message}");
                    throw new UnauthorizedAccessException("잘못된 PIN이거나 키 파일이 손상되었습니다.");
                }
            }

            var (privPem, pubPem) = CreateP256KeyPair();

            // 개인키는 PIN으로 암호화하여 저장
            var encryptedPrivPem = EncryptWithPin(privPem, userPin);
            File.WriteAllText(PrivPath, encryptedPrivPem);
            
            // 공개키는 평문으로 저장 (보안상 문제없음)
            File.WriteAllText(PubPath, pubPem);

            Debug.Log($"✅ Generated and encrypted P-256 keys at: {KeyDir}");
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

    /// <summary>
    /// PIN을 이용한 PBKDF2 기반 AES-256 암호화
    /// </summary>
    private static string EncryptWithPin(string plaintext, string pin)
    {
        try
        {
            using var aes = Aes.Create();
            aes.Mode = CipherMode.CBC;
            aes.Padding = PaddingMode.PKCS7;
            
            // PBKDF2로 PIN에서 키 유도 (보안 강화)
            var salt = new byte[16];
            using (var rng = RandomNumberGenerator.Create())
                rng.GetBytes(salt);
            
            using var pbkdf2 = new Rfc2898DeriveBytes(pin, salt, 100000, HashAlgorithmName.SHA256);
            aes.Key = pbkdf2.GetBytes(32); // 256-bit key
            aes.GenerateIV();
            
            using var encryptor = aes.CreateEncryptor();
            var plaintextBytes = Encoding.UTF8.GetBytes(plaintext);
            var encryptedBytes = encryptor.TransformFinalBlock(plaintextBytes, 0, plaintextBytes.Length);
            
            // Salt + IV + 암호화된 데이터를 결합하여 Base64로 인코딩
            var result = new byte[salt.Length + aes.IV.Length + encryptedBytes.Length];
            Array.Copy(salt, 0, result, 0, salt.Length);
            Array.Copy(aes.IV, 0, result, salt.Length, aes.IV.Length);
            Array.Copy(encryptedBytes, 0, result, salt.Length + aes.IV.Length, encryptedBytes.Length);
            
            return Convert.ToBase64String(result);
        }
        catch (Exception ex)
        {
            Debug.LogError($"Encryption failed: {ex}");
            throw;
        }
    }

    /// <summary>
    /// PIN을 이용한 복호화
    /// </summary>
    private static string DecryptWithPin(string encryptedData, string pin)
    {
        try
        {
            var data = Convert.FromBase64String(encryptedData);
            
            // Salt, IV, 암호화된 데이터 분리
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
            
            // 동일한 PBKDF2 설정으로 키 유도
            using var pbkdf2 = new Rfc2898DeriveBytes(pin, salt, 100000, HashAlgorithmName.SHA256);
            aes.Key = pbkdf2.GetBytes(32);
            
            using var decryptor = aes.CreateDecryptor();
            var decryptedBytes = decryptor.TransformFinalBlock(encrypted, 0, encrypted.Length);
            
            return Encoding.UTF8.GetString(decryptedBytes);
        }
        catch (Exception ex)
        {
            Debug.LogError($"Decryption failed: {ex}");
            throw;
        }
    }

}