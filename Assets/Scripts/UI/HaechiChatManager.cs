using TMPro;
using UnityEngine;
using UnityEngine.UI;
using System.Collections;

public class HaechiChatManager : MonoBehaviour
{
    [Header("Input")]
    public TMP_InputField inputField;
    public Button sendButton;

    [Header("Chat UI")]
    public Transform content;
    public GameObject userMessagePrefab;
    public GameObject haechiMessagePrefab;
    public ScrollRect scrollRect;

    [Header("Server")]
    public SpatialRAGClient spatialRAGClient;

    private void Start()
    {
        sendButton.onClick.AddListener(SendMessage);

        spatialRAGClient.onAnswerReceived += ShowHaechiMessage;
    }

    private void OnDestroy()
    {
        if (spatialRAGClient != null)
        {
            spatialRAGClient.onAnswerReceived -= ShowHaechiMessage;
        }
    }

    public void SendMessage()
    {
        string message = inputField.text.Trim();

        if (string.IsNullOrEmpty(message))
            return;

        // 사용자 메시지 출력
        CreateMessageBubble(userMessagePrefab, message);

        // 입력창 비우기
        inputField.text = "";
        inputField.ActivateInputField();

        // 서버에 질문 보내기
        spatialRAGClient.SendQuery(message);
    }

    private void ShowHaechiMessage(string answer)
    {
        CreateMessageBubble(haechiMessagePrefab, answer);
    }

    private void CreateMessageBubble(GameObject prefab, string message)
    {
        if (prefab == null)
            return;

        GameObject bubble = Instantiate(prefab, content);

        TMP_Text messageText = bubble.GetComponentInChildren<TMP_Text>();

        if (messageText != null)
        {
            messageText.text = message;
        }

        StartCoroutine(ScrollToBottom());
    }

    private IEnumerator ScrollToBottom()
    {
        yield return null;

        Canvas.ForceUpdateCanvases();

        scrollRect.verticalNormalizedPosition = 0f;
    }
}