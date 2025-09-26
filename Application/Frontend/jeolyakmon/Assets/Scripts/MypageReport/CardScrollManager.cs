using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Networking;
using System.Collections;
using TMPro;

public class CardScrollManager : MonoBehaviour
{
    public GameObject cardPrefab; // 카드 프리팹 연결
    public Transform contentParent; // ScrollView의 Content 연결

    void Start() {
        StartCoroutine(LoadCardData());
    }

    IEnumerator LoadCardData() {
        UnityWebRequest www = UnityWebRequest.Get("https://your.api/cards");
        yield return www.SendWebRequest();

        if (www.result == UnityWebRequest.Result.Success) {
            CardData[] cards = JsonUtility.FromJson<CardDataArray>(www.downloadHandler.text).cards;
            foreach (CardData card in cards) {
                GameObject cardObj = Instantiate(cardPrefab, contentParent);
                // 카드 내부 UI업데이트, 예시:
                cardObj.transform.Find("TitleText").GetComponent<TMP_Text>().text = card.title;
                //cardObj.transform.Find("Image").GetComponent<RawImage>().texture = DownloadedImage(card.imageUrl);
            }
        }
    }
}

[System.Serializable]
public class CardData { public string title; public string imageUrl; }
[System.Serializable]
public class CardDataArray { public CardData[] cards; }
