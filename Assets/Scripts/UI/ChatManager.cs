using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class ChatManager : MonoBehaviour
{
    public TMP_InputField inputField;
    public Button sendButton;

    public Transform content;
    public GameObject userMessagePrefab;

    public ScrollRect scrollRect;

    private void Start()
    {
        sendButton.onClick.AddListener(SendMessage);
    }

    public void SendMessage()
    {
        string message = inputField.text.Trim();

        if (string.IsNullOrEmpty(message))
            return;

        // 말풍선 생성
        GameObject bubble = Instantiate(userMessagePrefab, content);

        // 말풍선 안 MessageText 찾기
        TMP_Text messageText = bubble.GetComponentInChildren<TMP_Text>();
        messageText.text = message;

        // 입력창 비우기
        inputField.text = "";
        inputField.ActivateInputField();

        // 레이아웃 강제 갱신
        Canvas.ForceUpdateCanvases();

        // 맨 아래로 스크롤
        scrollRect.verticalNormalizedPosition = 0f;
    }
}