using System.Collections;
using System.Text;
using TMPro;
using System;
using System.Collections;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.Networking;
using UnityEngine.UI;

public class PurchaseManager : MonoBehaviour
{
    [Header("UI References")]
    public GameObject purchasePopup;
    public TextMeshProUGUI shapeNameText;
    public Button okButton;
    public Button cancelButton;
    
    [Header("Gifticon Purchase UI")]
    public GameObject barcodePanel;      // 바코드 표시용 패널
    public RawImage barcodeImage;        // 바코드 이미지 띄울 UI
    
    public TextMeshProUGUI productNameText;
    
    public StatViewer statViewer;
    public WalletViewer walletViewer;
    
    private int currentStatId;

    void Start()
    {
        purchasePopup.SetActive(false);

        okButton.onClick.AddListener(OnPurchaseConfirm);
        cancelButton.onClick.AddListener(OnPurchaseCancel);
    }

    // 버튼에서 호출할 인자 없는 래퍼 메소드 예시: HP stat (0)
    public void OnShapeIconClickedWrapperHP()
    {
        OnShapeIconClicked(0);
    }
    public void OnShapeIconClickedWrapperATK()
    {
        OnShapeIconClicked(1);
    }
    public void OnShapeIconClickedWrapperDEF()
    {
        OnShapeIconClicked(2);
    }
    public void OnShapeIconClickedWrapperSPD()
    {
        OnShapeIconClicked(3);
    }
    public void OnShapeIconClickedWrapperCRIT()
    {
        OnShapeIconClicked(4);
    }

    // statId만 받아서 팝업 띄우기
    public void OnShapeIconClicked(int statId)
    {
        currentStatId = statId;
        ShowPurchasePopup(statId);
    }

    private void ShowPurchasePopup(int statId)
    {
        string statName = GetStatNameById(statId);
        shapeNameText.text = $"구매: {statName}";
        purchasePopup.SetActive(true);
    }

    private string GetStatNameById(int statId)
    {
        switch (statId)
        {
            case 0: return "HP";
            case 1: return "ATK";
            case 2: return "DEF";
            case 3: return "SPD";
            case 4: return "CRIT";
            default: return "UNKNOWN";
        }
    }

    private void OnPurchaseConfirm()
    {
        var requestData = new PurchaseRequest
        {
            publicId = GameManager.instance.userPublicId,
            petId = 1,
            statItemId = currentStatId,
            qty = 1
        };
        
        string json = JsonUtility.ToJson(requestData);

        StartCoroutine(ApiHelper.PostRequest("shop/stat-purchases", json, (response, success) =>
        {
            if (success)
            {
                Debug.Log("구매 성공: " + response);
                // 구매 성공시 UI 또는 로컬 데이터 갱신 가능
                walletViewer.RefreshWallet();
                statViewer.RefreshStat();
            }
            else
            {
                Debug.LogError("구매 실패: " + response);
                // 실패 처리
            }
        }));

        purchasePopup.SetActive(false);
    }

    private void OnPurchaseCancel()
    {
        purchasePopup.SetActive(false);
    }

    [System.Serializable]
    public class PurchaseRequest
    {
        public string publicId;
        public int petId;
        public int statItemId;
        public int qty;
    }
    
    
    
    // 새로 추가: 치킨, 피자, 커피 구매 버튼용 메서드
    public void OnChickenButtonClicked()
    {
        ShowPurchasePopupWithProduct(1); // productId 1 = 치킨
    }

    public void OnPizzaButtonClicked()
    {
        ShowPurchasePopupWithProduct(2);
    }

    public void OnCoffeeButtonClicked()
    {
        ShowPurchasePopupWithProduct(3);
    }

    private int currentProductIdForGifticon;

    // 기존 ShowPurchasePopup와 별개로 기프티콘 구매용 팝업 표시 메서드 
    private void ShowPurchasePopupWithProduct(int productId)
    {
        currentProductIdForGifticon = productId;
        string productName = GetGifticonProductName(productId);
        productNameText.text = $"구매: {productName}";
        purchasePopup.SetActive(true);
    }

    private string GetGifticonProductName(int productId)
    {
        switch(productId)
        {
            case 1: return "치킨";
            case 2: return "피자";
            case 3: return "커피";
            default: return "알 수 없는 상품";
        }
    }

    // ok 버튼 클릭 시 호출 (기존 구매 기능과 분리)
    private void OnGifticonPurchaseConfirm()
    {
        var requestData = new GifticonPurchaseRequest()
        {
            publicId = GameManager.instance.userPublicId,
            productId = currentProductIdForGifticon,
            quantity = 1
        };
        string json = JsonUtility.ToJson(requestData);
        StartCoroutine(ApiHelper.PostRequest("gifticons/purchase", json, (response, success) =>
        {
            if (success)
            {
                Debug.Log("기프티콘 구매 성공: " + response);
                purchasePopup.SetActive(false);
                ShowBarcodePanel(response);
            }
            else
            {
                Debug.LogError("기프티콘 구매 실패: " + response);
            }
        }));
    }
    private void ShowBarcodePanel(string purchaseResponse)
    {
        // 바코드 이미지 URL 추출 및 RawImage에 세팅, 패널 활성화 코드 작성
    }
    
    [Serializable]
    public class GifticonPurchaseRequest
    {
        public string publicId;
        public int productId;
        public int quantity;
    }
    
}


