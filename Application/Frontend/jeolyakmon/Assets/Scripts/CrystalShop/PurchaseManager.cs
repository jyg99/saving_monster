using System;
using System.Collections;
using System.Collections.Generic;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.Networking;
using UnityEngine.UI;
using ZXing;
using ZXing.Common;
public class PurchaseManager : MonoBehaviour
{
    [Header("UI References")]
    public GameObject purchasePopup;
    public GameObject purchasePopupCrystal;
    public TextMeshProUGUI shapeNameText;
    public Button okButton;
    public Button cancelButton;
    
    public Button okButtonCrystal;
    public Button cancelButtonCrystal;
    
    [Header("Gifticon Purchase UI")]
    public GameObject barcodePanel;      // 바코드 표시용 패널
    public RawImage barcodeImage;        // 바코드 이미지 띄울 UI
    
    public TextMeshProUGUI productNameText;
    
    public StatViewer statViewer;
    public WalletViewer walletViewer;
    public WalletViewer walletViewer_shop;
    private int currentStatId;
    public TextMeshProUGUI barcodeText;
    public GameObject savePanel;
    void Start()
    {
        purchasePopup.SetActive(false);
        purchasePopupCrystal.SetActive(false);
        okButton.onClick.AddListener(OnPurchaseConfirm);
        cancelButton.onClick.AddListener(OnPurchaseCancel);
        okButtonCrystal.onClick.AddListener(OnGifticonPurchaseConfirm);
        cancelButtonCrystal.onClick.AddListener(OnPurchaseCancelCrystal);
        savePanel.GetComponent<Button>().onClick.AddListener(OnConfirmBtnClicked);
    }

    public void OnConfirmBtnClicked()
    {
        savePanel.SetActive(false);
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
    public void OnGiftIconClicked(int giftId)
    {
        currentStatId = giftId;
        ShowPurchasePopupCrystal(giftId);
    }

    private void ShowPurchasePopup(int statId)
    {
        string statName = GetStatNameById(statId);
        shapeNameText.text = $"구매: {statName}";
        purchasePopup.SetActive(true);
    }
    private void ShowPurchasePopupCrystal(int giftId)
    {
        string giftName = GetGiftNameById(giftId);
        shapeNameText.text = $"구매: {giftName}";
        purchasePopup.SetActive(true);
    }
    private string GetGiftNameById(int giftId)
    {
        switch (giftId)
        {
            case 1: return "치킨";
            case 2: return "피자";
            case 3: return "커피";
            default: return "UNKNOWN";
        }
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
            petId = GameManager.instance.selectedPetId,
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
                walletViewer_shop.RefreshWallet();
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
    private void OnPurchaseCancelCrystal()
    {
        purchasePopupCrystal.SetActive(false);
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
        purchasePopupCrystal.SetActive(true);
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
                
                walletViewer.RefreshWallet();
                walletViewer_shop.RefreshWallet();
               
            }
            else
            {
                Debug.LogError("기프티콘 구매 실패: " + response);
            }
        }));
        purchasePopupCrystal.SetActive(false);
    }
    private void ShowBarcodePanel(string purchaseResponse)
    {
        // 바코드 이미지 URL 추출 및 RawImage에 세팅, 패널 활성화 코드 작성
        // ZXing을 이용해 serialNumber 바코드 텍스처 생성
        Texture2D barcodeTexture = GenerateBarcodeTexture(ExtractSerialNumber(purchaseResponse));

        if(barcodeTexture != null)
        {
            barcodeImage.texture = barcodeTexture;
            barcodePanel.SetActive(true);
        }
        else
        {
            Debug.LogError("바코드 생성 실패");
        }
    }
    
    // ZXing 라이브러리 이용해서 바코드 생성 함수
    private Texture2D GenerateBarcodeTexture(string code)
    {
        var writer = new BarcodeWriter
        {
            Format = BarcodeFormat.CODE_128, // 원하는 바코드 타입 설정 가능
            Options = new EncodingOptions
            {
                Height = 128,
                Width = 512,
                Margin = 5
            }
        };

        var color32 = writer.Write(code);
        var texture = new Texture2D(writer.Options.Width, writer.Options.Height);
        texture.SetPixels32(color32);
        texture.Apply();

        return texture;
    }
    [Serializable]
    public class GifticonPurchaseRequest
    {
        public string publicId;
        public int productId;
        public int quantity;
    }
    
    [Serializable]
    public class GifticonInventory
    {
        public int inventoryId;
        public GifticonProduct product;
        public string serialNumber;
    }

    [Serializable]
    public class GifticonProduct
    {
        public int id;
        public string name;
        public long priceCrystal;
        public string imageUrl;
        public int stock;
        public GifticonProvider provider;
    }

    [Serializable]
    public class GifticonProvider
    {
        public int id;
        public string name;
    }

    [Serializable]
    public class GifticonInventoryListWrapper
    {
        public List<GifticonInventory> array;
    }

    public List<GifticonInventory> ParseGifticonInventoryList(string json)
    {
        string wrappedJson = "{\"array\":" + json + "}";
        GifticonInventoryListWrapper wrapper = JsonUtility.FromJson<GifticonInventoryListWrapper>(wrappedJson);
        return wrapper.array;
    }

// 사용 예시
    string ExtractSerialNumber(string response)
    {
        List<GifticonInventory> inventories = ParseGifticonInventoryList(response);

        if (inventories != null && inventories.Count > 0)
        {
            string serialNumber = inventories[0].serialNumber;
            Debug.Log($"SerialNumber: {serialNumber}");
            barcodeText.text = serialNumber;
            return serialNumber;
        }
        else
        {
            Debug.LogWarning("No inventories found.");
            return "";
        }
    }
    
}


