using UnityEngine;
using UnityEngine.UI;

public class SFXManager : MonoBehaviour
{
    public static SFXManager Instance;

    [Header("SFX")]
    [SerializeField] private AudioSource sfxAudio;
    [SerializeField] private AudioClip buttonClickSound;

    [Header("Toggle Circles")]
    [SerializeField] private RectTransform[] toggleCircles;

    [Header("Toggle Settings")]
    [SerializeField] private Color onColor = Color.white;
    [SerializeField] private Color offColor = Color.gray;

    [SerializeField] private float onX = 10.3f;
    [SerializeField] private float offX = -9.3f;

    private bool sfxOn = true;

    private const string SFX_KEY = "SFX_ON";

    private void Awake()
    {
        Instance = this;

        // 저장된 설정 불러오기
        sfxOn = PlayerPrefs.GetInt(SFX_KEY, 1) == 1;
    }

    private void Start()
    {
        UpdateToggleUI();

        // 모든 버튼에 클릭 효과음 자동 등록
        Button[] buttons = FindObjectsByType<Button>(
            FindObjectsInactive.Include,
            FindObjectsSortMode.None
        );

        foreach (Button button in buttons)
        {
            button.onClick.AddListener(PlayButtonClick);
        }
    }

    public void ToggleSFX()
    {
        sfxOn = !sfxOn;

        PlayerPrefs.SetInt(SFX_KEY, sfxOn ? 1 : 0);
        PlayerPrefs.Save();

        UpdateToggleUI();
    }

    public void PlayButtonClick()
    {
        if (!sfxOn)
            return;

        if (sfxAudio != null && buttonClickSound != null)
            sfxAudio.PlayOneShot(buttonClickSound);
    }

    private void UpdateToggleUI()
    {
        foreach (RectTransform circle in toggleCircles)
        {
            if (circle == null)
                continue;

            // 위치 변경
            Vector2 pos = circle.anchoredPosition;
            pos.x = sfxOn ? onX : offX;
            circle.anchoredPosition = pos;

            // 색상 변경
            Image image = circle.GetComponent<Image>();

            if (image != null)
                image.color = sfxOn ? onColor : offColor;
        }
    }
}