using UnityEngine;
using UnityEngine.UI;

public class BGMManager : MonoBehaviour
{
    public AudioSource bgmAudio;

    // UI 토글의 동그라미
    public RectTransform toggleCircle;

    // ON / OFF일 때 동그라미 색
    public Color onColor = Color.white;
    public Color offColor = Color.gray;

    // ON / OFF일 때 동그라미 X 위치
    public float onX = 15f;
    public float offX = -15f;

    private bool isBGMOn = true;
    private Image circleImage;

    void Start()
    {
        circleImage = toggleCircle.GetComponent<Image>();
        UpdateToggle();
    }

    public void ToggleBGM()
    {
        // ON ↔ OFF
        isBGMOn = !isBGMOn;

        // 실제 배경음 켜기 / 끄기
        bgmAudio.mute = !isBGMOn;

        // 토글 UI 변경
        UpdateToggle();
    }

    private void UpdateToggle()
    {
        // 동그라미 좌우 이동
        Vector2 pos = toggleCircle.anchoredPosition;
        pos.x = isBGMOn ? onX : offX;
        toggleCircle.anchoredPosition = pos;

        // 동그라미 색 변경
        circleImage.color = isBGMOn ? onColor : offColor;
    }
}