using UnityEngine;
using UnityEngine.UI;

public class BGMManager : MonoBehaviour
{
    public AudioSource bgmAudio;

    // 여러 세팅창에 있는 토글 원들
    public RectTransform[] toggleCircles;

    public Color onColor = Color.white;
    public Color offColor = Color.gray;

    public float onX = 10.3f;
    public float offX = -9.3f;

    private bool isBGMOn = true;

    void Start()
    {
        UpdateToggles();
    }

    public void ToggleBGM()
    {
        // 하나를 누르면 전체 상태 변경
        isBGMOn = !isBGMOn;

        // 실제 BGM ON / OFF
        bgmAudio.mute = !isBGMOn;

        // 모든 토글 UI 똑같이 변경
        UpdateToggles();
    }

    private void UpdateToggles()
    {
        foreach (RectTransform toggleCircle in toggleCircles)
        {
            if (toggleCircle == null)
                continue;

            // 원 좌우 이동
            Vector2 pos = toggleCircle.anchoredPosition;
            pos.x = isBGMOn ? onX : offX;
            toggleCircle.anchoredPosition = pos;

            // 원 색상 변경
            Image circleImage = toggleCircle.GetComponent<Image>();

            if (circleImage != null)
            {
                circleImage.color = isBGMOn ? onColor : offColor;
            }
        }
    }
}