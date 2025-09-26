using Firebase.Auth;

public static class PhoneAuthSession
{
    public static string VerificationId;
    public static Credential AutoCredential;
    public static string PhoneE164;

    // ⬇️ 추가
    public static ForceResendingToken ResendToken;

    public static void Clear()
    {
        VerificationId = null;
        AutoCredential = null;
        PhoneE164 = null;
        ResendToken = null;   // ⬅️ 같이 초기화
    }
}
