using UnityEngine;

[CreateAssetMenu(fileName = "ApiSettings", menuName = "Config/API Settings")]
public class ApiSettings : ScriptableObject
{
    [Header("API 서버 주소")]
    public string baseUrl;

    [Header("엔드포인트")]
    public string loginEndpoint = "/auth/login";
    public string userDataEndpoint = "/users/me";

    // 전체 URL을 반환하는 프로퍼티
    public string LoginUrl => baseUrl + loginEndpoint;
    public string UserDataUrl => baseUrl + userDataEndpoint;
}