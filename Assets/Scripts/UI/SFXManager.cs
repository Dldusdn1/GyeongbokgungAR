using UnityEngine;
using UnityEngine.UI;

public class SFXManager : MonoBehaviour
{
    public AudioSource[] sfxSources;

    public RectTransform toggleCircle;

    public Color onColor = Color.white;
    public Color offColor = Color.gray;

    public float onX = 10.3f;
    public float offX = -9.3f;

    private bool isSFXOn = true;
    private Image circleImage;

    void Start()
    {
        circleImage = toggleCircle.GetComponent<Image>();
        UpdateToggle();
    }

    public void ToggleSFX()
    {
        isSFXOn = !isSFXOn;

        foreach (AudioSource source in sfxSources)
        {
            source.mute = !isSFXOn;
        }

        UpdateToggle();
    }

    private void UpdateToggle()
    {
        Vector2 pos = toggleCircle.anchoredPosition;
        pos.x = isSFXOn ? onX : offX;
        toggleCircle.anchoredPosition = pos;

        circleImage.color = isSFXOn ? onColor : offColor;
    }
}