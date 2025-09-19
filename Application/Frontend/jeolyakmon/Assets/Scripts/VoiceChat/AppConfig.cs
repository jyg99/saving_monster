using UnityEngine;

[CreateAssetMenu(fileName = "AppConfig", menuName = "Config/AppConfig")]
public class AppConfig : ScriptableObject
{
    [Header("FastAPI ���� �ּ� (��: https://j13c106.p.ssafy.io)")]
    public string baseUrl = "https://j13c106.p.ssafy.io";
}