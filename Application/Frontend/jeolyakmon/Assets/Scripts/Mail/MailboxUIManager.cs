using System;
using UnityEngine;
using TMPro;
using System.Collections;
using UnityEngine.UI;

public class MailboxUIManager : MonoBehaviour
{
    
    [Serializable]
    public class MailItem
    {
        public int id;
        public string date;
        public int amount;
        public bool received;
    }

    [Serializable]
    public class MailboxResponse
    {
        public MailItem[] items;
        public int totalUnclaimed;
    }

    [Serializable]
    public class ClaimRequest
    {
        public int[] ids;
    }

    [Serializable]
    public class ClaimResponse
    {
        public int claimed;
        public int newWallet;
        public int[] claimedIds;
    }

    public Transform contentParent;           // ScrollView Content
    public GameObject mailItemPrefab;         // 메일 아이템 prefab

    public TextMeshProUGUI detailText;
    public GameObject claimButton;
    public GameObject claimAllButton;

    private MailItem selectedMailItem;
    private MailItem[] mailboxItems;
    
    public WalletViewer walletViewer;

    public GameObject noticeObj;
    void Start()
    {
        StartCoroutine(LoadMailbox());
    }

    public IEnumerator LoadMailbox()
    {
        string endpoint = $"wallets/{GameManager.instance.userPublicId}/pending";
        yield return ApiHelper.GetRequest(endpoint, (json, success) =>
        {
            if (!success)
            {
                Debug.LogError("우편함 조회 실패: " + json);
                return;
            }

            MailboxResponse mailboxData = JsonUtility.FromJson<MailboxResponse>(json);
            PopulateMailbox(mailboxData);
        });
    }

    public void PopulateMailbox(MailboxResponse mailbox)
    {
        mailboxItems = mailbox.items;
        bool hasUnclaimed = false;
        foreach (Transform child in contentParent)
        {
            Destroy(child.gameObject);
        }

        foreach (var item in mailboxItems)
        {
            GameObject go = Instantiate(mailItemPrefab, contentParent);
            TextMeshProUGUI dateText = go.transform.Find("DateText").GetComponent<TextMeshProUGUI>();
            TextMeshProUGUI amountText = go.transform.Find("AmountText").GetComponent<TextMeshProUGUI>();
            TextMeshProUGUI receivedText = go.transform.Find("ReceivedText").GetComponent<TextMeshProUGUI>();
            Button btn = go.GetComponent<Button>();
    
            dateText.text = item.date;
            amountText.text = item.amount.ToString();
            receivedText.text = item.received ? "수령 완료" : "미수령";
            if (!item.received) hasUnclaimed = true;
            btn.onClick.RemoveAllListeners();
            btn.onClick.AddListener(() => OnMailItemSelected(item));
            if (noticeObj != null) noticeObj.SetActive(hasUnclaimed);
        }
    }
    
    void OnMailItemSelected(MailItem item)
    {
        selectedMailItem = item;
        detailText.text = $"{item.date}\n금액: {item.amount}\n상태: {(item.received ? "수령 완료" : "미수령")}";

        bool canClaim = !item.received;
        claimButton.SetActive(canClaim);
        claimAllButton.SetActive(canClaim);
    }
    
    public void OnClaimButtonClicked()
    {
        if (selectedMailItem == null) return;

        var request = new ClaimRequest { ids = new int[] { selectedMailItem.id } };
        string json = JsonUtility.ToJson(request);

        string endpoint = $"wallets/{GameManager.instance.userPublicId}/claim";
        StartCoroutine(ApiHelper.PostRequest(endpoint, json, OnClaimResponse));
    }

    public void OnClaimAllButtonClicked()
    {
        var unclaimedIds = Array.FindAll(mailboxItems, item => !item.received);
        var idArray = System.Array.ConvertAll(unclaimedIds, item => item.id);

        var request = new ClaimRequest { ids = idArray };
        string json = JsonUtility.ToJson(request);

        string endpoint = $"wallets/{GameManager.instance.userPublicId}/claim";
        StartCoroutine(ApiHelper.PostRequest(endpoint, json, OnClaimResponse));
    }

    private void OnClaimResponse(string response, bool success)
    {
        if (success)
        {
            Debug.Log("수령 성공: " + response);
            StartCoroutine(LoadMailbox());  // 우편함 다시 갱신
            // Wallet UI 갱신
           
            
        }
        else
        {
            Debug.LogError("수령 실패: " + response);
        }
        walletViewer.RefreshWallet();
    }


}