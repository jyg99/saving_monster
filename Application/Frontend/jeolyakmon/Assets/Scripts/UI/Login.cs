using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;
using System.Linq;

[DefaultExecutionOrder(250)]
[RequireComponent(typeof(UIDocument))]
public class Login : MonoBehaviour
{
    [SerializeField] UIDocument doc;
    [SerializeField] string loginButtonName = "LoginBtn";
    [SerializeField] string pinFieldName = "PinHidden"; 
    [SerializeField] string nextSceneName = "HomeScene";

    Button loginButton;
    TextField pinHidden;

    void OnEnable()
    {
        if (!doc) doc = GetComponent<UIDocument>();
        var root = doc.rootVisualElement;

        loginButton = root.Q<Button>(loginButtonName);
        pinHidden   = root.Q<TextField>(pinFieldName);

        if (loginButton == null || pinHidden == null)
        {
            Debug.LogError("[Login] UXML 참조 누락");
            return;
        }

        loginButton.clicked += OnLoginClicked;
    }

    void OnDisable()
    {
        if (loginButton != null)
            loginButton.clicked -= OnLoginClicked;
    }

    void OnLoginClicked()
    {
        string pin = pinHidden.value?.Trim() ?? "";

        if (pin.Length == 6 && pin.All(char.IsDigit))
        {
            Debug.Log($"[Login] PIN OK -> loading scene '{nextSceneName}'");
            SceneManager.LoadScene(nextSceneName);
        }
        else
        {
            Debug.Log("[Login] PIN incomplete -> scene not loaded");
        }
    }

}
