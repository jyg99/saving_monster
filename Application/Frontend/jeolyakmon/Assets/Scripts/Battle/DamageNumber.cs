using TMPro;
using UnityEngine;

public class DamageNumber : MonoBehaviour
{
    public TextMeshProUGUI damageText;
    public float floatUpSpeed = 20f;
    public float disappearTime = 1f;
    private float timer;

    public void Setup(int damageAmount)
    {
        damageText.text = damageAmount.ToString();
        timer = disappearTime;
    }

    private void Update()
    {
        // 화면 위로 천천히 이동
        transform.Translate(Vector3.up * floatUpSpeed * Time.deltaTime);

        timer -= Time.deltaTime;
        if (timer <= 0)
        {
            Destroy(gameObject);
        }
    }
}