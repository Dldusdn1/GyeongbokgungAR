using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.Localization.Settings;

#if UNITY_ANDROID
using UnityEngine.Android;
#endif

public class GPSUIManager : MonoBehaviour
{
    public TMP_Text gpsStatusText;

    private string currentStatus = "connecting";

    private IEnumerator Start()
    {
        yield return LocalizationSettings.InitializationOperation;

        LocalizationSettings.SelectedLocaleChanged += OnLocaleChanged;

#if UNITY_ANDROID
        if (!Permission.HasUserAuthorizedPermission(Permission.FineLocation))
        {
            Permission.RequestUserPermission(Permission.FineLocation);
            yield return new WaitForSeconds(1f);
        }
#endif

        SetStatus("connecting");

        if (!Input.location.isEnabledByUser)
        {
            SetStatus("off");
            yield break;
        }

        Input.location.Start();

        int waitTime = 20;

        while (Input.location.status == LocationServiceStatus.Initializing
               && waitTime > 0)
        {
            SetStatus("locating");

            yield return new WaitForSeconds(1f);
            waitTime--;
        }

        if (waitTime <= 0)
        {
            SetStatus("failed");
            yield break;
        }

        if (Input.location.status == LocationServiceStatus.Failed)
        {
            SetStatus("failed");
            yield break;
        }

        SetStatus("connected");

        Debug.Log("Latitude: " + Input.location.lastData.latitude);
        Debug.Log("Longitude: " + Input.location.lastData.longitude);
        Debug.Log("Accuracy: " + Input.location.lastData.horizontalAccuracy);
    }

    private void SetStatus(string status)
    {
        currentStatus = status;
        UpdateStatusText();
    }

    private void UpdateStatusText()
    {
        string languageCode =
            LocalizationSettings.SelectedLocale.Identifier.Code;

        bool isKorean = languageCode.StartsWith("ko");

        switch (currentStatus)
        {
            case "connecting":
                gpsStatusText.text =
                    isKorean ? "연결중..." : "Connecting...";
                break;

            case "locating":
                gpsStatusText.text =
                    isKorean ? "위치확인중..." : "Locating...";
                break;

            case "connected":
                gpsStatusText.text =
                    isKorean ? "연결됨" : "Connected";
                break;

            case "off":
                gpsStatusText.text =
                    isKorean ? "꺼짐" : "Off";
                break;

            case "failed":
                gpsStatusText.text =
                    isKorean ? "연결실패" : "Connection Failed";
                break;
        }
    }

    private void OnLocaleChanged(UnityEngine.Localization.Locale locale)
    {
        UpdateStatusText();
    }

    private void OnDestroy()
    {
        LocalizationSettings.SelectedLocaleChanged -= OnLocaleChanged;
    }
}