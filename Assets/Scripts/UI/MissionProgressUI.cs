using UnityEngine;
using UnityEngine.UI;
using TMPro;
using UnityEngine.Localization;
using UnityEngine.Localization.Settings;

public class MissionProgressUI : MonoBehaviour
{
    [Header("Progress")]
    public TMP_Text progressText;
    public Image progressBar;

    [Header("Fragment Texts")]
    public TMP_Text geunjeongjeonText;
    public TMP_Text sajeongjeonText;
    public TMP_Text gyeonghoeruText;

    [Header("Next Panel")]
    public GameObject nextPanel;

    private bool geunjeongjeonComplete = false;
    private bool sajeongjeonComplete = false;
    private bool gyeonghoeruComplete = false;

    private const int totalMissions = 3;

    private void Start()
    {
        LocalizationSettings.SelectedLocaleChanged += OnLocaleChanged;
        UpdateUI();
    }

    private void OnDestroy()
    {
        LocalizationSettings.SelectedLocaleChanged -= OnLocaleChanged;
    }

    private void OnLocaleChanged(Locale locale)
    {
        UpdateUI();
    }

    // 근정전 완료
    public void CompleteGeunjeongjeon()
    {
        geunjeongjeonComplete = true;
        UpdateUI();
    }

    // 사정전 완료
    public void CompleteSajeongjeon()
    {
        sajeongjeonComplete = true;
        UpdateUI();
    }

    // 경회루 완료
    public void CompleteGyeonghoeru()
    {
        gyeonghoeruComplete = true;
        UpdateUI();
    }

    private void UpdateUI()
    {
        int completed = 0;

        if (geunjeongjeonComplete) completed++;
        if (sajeongjeonComplete) completed++;
        if (gyeonghoeruComplete) completed++;

        // 진행도 숫자
        progressText.text = completed + " / " + totalMissions;

        // 진행도 바
        progressBar.fillAmount = (float)completed / totalMissions;

        // 현재 언어 확인
        bool isKorean =
            LocalizationSettings.SelectedLocale != null &&
            LocalizationSettings.SelectedLocale.Identifier.Code.StartsWith("ko");

        if (isKorean)
        {
            geunjeongjeonText.text =
                geunjeongjeonComplete
                ? "왕권의 조각\n근정전"
                : "미발견";

            sajeongjeonText.text =
                sajeongjeonComplete
                ? "진실의 조각\n사정전"
                : "미발견";

            gyeonghoeruText.text =
                gyeonghoeruComplete
                ? "수호의 조각\n경회루"
                : "미발견";
        }
        else
        {
            geunjeongjeonText.text =
                geunjeongjeonComplete
                ? "Fragment of Royal Authority\nGeunjeongjeon Hall"
                : "Not Found";

            sajeongjeonText.text =
                sajeongjeonComplete
                ? "Fragment of Truth\nSajeongjeon Hall"
                : "Not Found";

            gyeonghoeruText.text =
                gyeonghoeruComplete
                ? "Fragment of Protection\nGyeonghoeru Pavilion"
                : "Not Found";
        }

        // 모든 미션 완료 시 다음 패널 열기
        if (geunjeongjeonComplete &&
            sajeongjeonComplete &&
            gyeonghoeruComplete)
        {
            nextPanel.SetActive(true);
        }
    }
}