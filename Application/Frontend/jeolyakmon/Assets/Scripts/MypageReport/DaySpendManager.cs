using System;
using System.Collections;
using UnityEngine;
using TMPro;

[Serializable]
public class DaySpendDto {
    public string spendTime;
    public string merchantName;
    public int amount;
    public string catType;
}

public static class JsonHelper
{
    public static T[] FromJson<T>(string json)
    {
        Wrapper<T> wrapper = JsonUtility.FromJson<Wrapper<T>>(WrapArray(json));
        return wrapper.Items;
    }

    private static string WrapArray(string json)
    {
        return "{\"Items\":" + json + "}";
    }

    [Serializable]
    private class Wrapper<T>
    {
        public T[] Items;
    }
}


public class DaySpendManager : MonoBehaviour
{
    public TMP_Text totalAmountText;

    public GameObject spendEntryPrefab; // 소비내역 표시 프리팹 (Text, Layout 포함)
    public Transform contentParent;     // ScrollView Content Transform

    private void Start() {
        string publicId = GameManager.instance.userPublicId;
        string jsonData = $"{{\"public_id\":\"{publicId}\"}}";

        StartCoroutine(ApiHelper.PostRequest("card/dayspend", jsonData, HandleResponse));
    }

    private void HandleResponse(string json, bool success) {
        if (!success || string.IsNullOrEmpty(json)) {
            totalAmountText.text = "데이터 로드 실패";
            return;
        }

        DaySpendDto[] spends = JsonHelper.FromJson<DaySpendDto>(json);
        int total = 0;

        foreach (Transform child in contentParent) {
            Destroy(child.gameObject); // 기존 항목 초기화
        }

        foreach (var spend in spends) {
            total += spend.amount;

            // 프리팹 인스턴스화
            GameObject entry = Instantiate(spendEntryPrefab, contentParent);
            // 데이터 할당 - 소비시간, 상호명, 금액, 카테고리 등 텍스트로 표시
            entry.transform.Find("SpendTimeText").GetComponent<TMP_Text>().text = spend.spendTime;
            entry.transform.Find("MerchantNameText").GetComponent<TMP_Text>().text = spend.merchantName;
            entry.transform.Find("AmountText").GetComponent<TMP_Text>().text = $"{spend.amount:N0}원";
            entry.transform.Find("CategoryText").GetComponent<TMP_Text>().text = spend.catType;
        }

        //totalAmountText.text = $"{total:N0}원";
    }
}