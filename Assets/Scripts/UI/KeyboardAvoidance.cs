using UnityEngine;

public class KeyboardAvoidance : MonoBehaviour
{
    [SerializeField] private RectTransform chatArea;

    private Vector2 originalPosition;

    void Start()
    {
        originalPosition = chatArea.anchoredPosition;
    }

    void Update()
    {
#if UNITY_ANDROID || UNITY_IOS

        float keyboardHeight = TouchScreenKeyboard.area.height;

        if (keyboardHeight > 0)
        {
            // 실제 화면 픽셀 기준 키보드 높이를
            // Canvas 좌표 기준으로 변환
            Canvas canvas = chatArea.GetComponentInParent<Canvas>();

            float adjustedHeight = keyboardHeight / canvas.scaleFactor;

            chatArea.anchoredPosition =
                originalPosition + new Vector2(0, adjustedHeight);
        }
        else
        {
            // 키보드가 닫히면 원래 위치
            chatArea.anchoredPosition = originalPosition;
        }

#endif
    }
}