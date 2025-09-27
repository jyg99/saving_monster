using System.Collections;
using System.IO;
using UnityEngine;

public class ImageSaver : MonoBehaviour
{
    public Canvas targetCanvas;        // 저장할 UI가 포함된 Canvas (Screen Space - Camera 또는 World Space)
    public Camera uiCamera;            // UI용 카메라 (Canvas Render Camera)
    public RectTransform targetPanel;    // 캡처할 패널(예: barcodePanel)
    public GameObject purchasePopup;
    public void SavePanelAsImage(string filename)
    {
        StartCoroutine(CapturePanelScreenshot(targetPanel,filename));
        purchasePopup.SetActive(true);
        targetPanel.gameObject.SetActive(false);
    }

    private IEnumerator CaptureAndSave(string filename)
    {
        yield return new WaitForEndOfFrame();

        // 패널 크기 및 위치에 맞게 RenderTexture 생성
        RectTransform rectTransform = targetPanel.GetComponent<RectTransform>();
        Vector2 size = rectTransform.rect.size;

        RenderTexture rt = new RenderTexture((int)size.x, (int)size.y, 24);
        uiCamera.targetTexture = rt;
        uiCamera.Render();

        RenderTexture.active = rt;
        Texture2D texture = new Texture2D(rt.width, rt.height, TextureFormat.RGB24, false);
        texture.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0);
        texture.Apply();

        uiCamera.targetTexture = null;
        RenderTexture.active = null;
        Destroy(rt);

        byte[] bytes = texture.EncodeToPNG();

        // 플랫폼별 파일 경로 지정
        string path;
#if UNITY_EDITOR || UNITY_STANDALONE_WIN
        path = Path.Combine(Application.dataPath, filename);
#elif UNITY_ANDROID
        path = Path.Combine(Application.persistentDataPath, filename);
#else
        path = Path.Combine(Application.dataPath, filename);
#endif

        File.WriteAllBytes(path, bytes);
        Debug.Log($"이미지 저장 완료: {path}");
    }
    
    IEnumerator CapturePanelArea(RectTransform panel, string filename)
    {
        yield return new WaitForEndOfFrame();

        Vector2 panelSize = panel.rect.size;
        Vector2 panelPos = panel.position;

        Texture2D tex = new Texture2D((int)panelSize.x, (int)panelSize.y, TextureFormat.RGB24, false);
        tex.ReadPixels(new Rect(panelPos.x, panelPos.y, panelSize.x, panelSize.y), 0, 0); // 화면 좌표로 캡처
        tex.Apply();

        byte[] png = tex.EncodeToPNG();
        string path = Application.persistentDataPath + "/" + filename;
        System.IO.File.WriteAllBytes(path, png);
        Debug.Log("패널 이미지 저장: " + path);
    }
    IEnumerator CapturePanelScreenshot(RectTransform panel, string fileName)
    {
        yield return new WaitForEndOfFrame();

        // 1. 패널의 월드 좌표 4개 가져오기
        Vector3[] corners = new Vector3[4];
        panel.GetWorldCorners(corners);

        // 2. 월드 좌표를 스크린 포인트로 변환 (좌측 하단 기준)
        Vector2 screenBL = RectTransformUtility.WorldToScreenPoint(null, corners[0]);
        Vector2 screenTR = RectTransformUtility.WorldToScreenPoint(null, corners[2]);

        // 3. 크기 계산 (y 좌표는 반전 주의)
        float width = screenTR.x - screenBL.x;
        float height = screenTR.y - screenBL.y;

        // 4. ReadPixels는 좌측 하단 기준이므로 Y 좌표 변환 필요
        float y = screenBL.y;

        Texture2D screenTex = new Texture2D(Screen.width, Screen.height, TextureFormat.RGB24, false);
        screenTex.ReadPixels(new Rect(0, 0, Screen.width, Screen.height), 0, 0);
        screenTex.Apply();

        Texture2D croppedTex = new Texture2D((int)width, (int)height);
        croppedTex.SetPixels(screenTex.GetPixels((int)screenBL.x, (int)y, (int)width, (int)height));
        croppedTex.Apply();

        // 5. 저장
        byte[] png = croppedTex.EncodeToPNG();
        string path = System.IO.Path.Combine(Application.persistentDataPath, fileName);
        System.IO.File.WriteAllBytes(path, png);
        Debug.Log($"패널 이미지 저장: {path}");
    }



}