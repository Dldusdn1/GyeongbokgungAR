using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class ChatBubbleSize : MonoBehaviour
{
    public TMP_Text messageText;

    [Header("Bubble Size")]
    public float maxWidth = 150f;

    public float paddingLeftRight = 24f;
    public float paddingTopBottom = 16f;

    private LayoutElement layoutElement;

    void Awake()
    {
        layoutElement = GetComponent<LayoutElement>();
    }

    public void UpdateSize()
    {
        if (messageText == null || layoutElement == null)
            return;

        // 텍스트가 한 줄일 때 필요한 폭
        float textWidth = messageText.GetPreferredValues().x;

        // 말풍선 전체 폭
        float bubbleWidth = Mathf.Min(
            textWidth + paddingLeftRight,
            maxWidth
        );

        // 실제 텍스트가 들어갈 수 있는 폭
        float availableTextWidth =
            bubbleWidth - paddingLeftRight;

        // 제한된 폭에서 필요한 텍스트 높이 계산
        Vector2 preferred =
            messageText.GetPreferredValues(
                messageText.text,
                availableTextWidth,
                Mathf.Infinity
            );

        layoutElement.preferredWidth = bubbleWidth;
        layoutElement.preferredHeight =
            preferred.y + paddingTopBottom;
    }
}