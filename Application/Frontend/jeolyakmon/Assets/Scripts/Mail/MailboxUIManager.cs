using System;
using UnityEngine;
using TMPro;
using System.Collections;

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

    
    public Transform contentParent;           // ScrollView Content
    public GameObject mailItemPrefab;         // 메일 아이템 prefab

    void Start()
    {
        StartCoroutine(LoadMailbox());
    }

    IEnumerator LoadMailbox()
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

    void PopulateMailbox(MailboxResponse mailbox)
    {
        foreach (Transform child in contentParent)
        {
            Destroy(child.gameObject);
        }

        foreach (var item in mailbox.items)
        {
            GameObject go = Instantiate(mailItemPrefab, contentParent);
            // prefab 내 텍스트 요소 참조
            TextMeshProUGUI dateText = go.transform.Find("DateText").GetComponent<TextMeshProUGUI>();
            TextMeshProUGUI amountText = go.transform.Find("AmountText").GetComponent<TextMeshProUGUI>();
            TextMeshProUGUI receivedText = go.transform.Find("ReceivedText").GetComponent<TextMeshProUGUI>();

            dateText.text = item.date;
            amountText.text = item.amount.ToString();
            receivedText.text = item.received ? "수령 완료" : "미수령";

            // 필요하면 버튼에 클릭 이벤트 추가 등 처리
        }
    }
}