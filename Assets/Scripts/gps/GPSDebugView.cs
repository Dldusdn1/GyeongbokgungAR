using System.Collections;
using TMPro;
using UnityEngine;

#if UNITY_ANDROID
using UnityEngine.Android;
#endif

public class GpsDebugView : MonoBehaviour
{
    [Header("UI")]
    [SerializeField] private TMP_Text outputText;

    [Header("GPS Settings")]
    [SerializeField] private float desiredAccuracyInMeters = 10f;
    [SerializeField] private float updateDistanceInMeters = 1f;
    [SerializeField] private float initializationTimeout = 20f;

    private Coroutine locationCoroutine;

    private void Start()
    {
        locationCoroutine = StartCoroutine(StartLocationService());
    }

    private IEnumerator StartLocationService()
    {
#if UNITY_EDITOR
        SetText(
            "Real GPS data is not available in the Unity Editor.\n" +
            "Build and run this app on an Android device."
        );

        yield break;
#endif

#if UNITY_ANDROID
        if (!Permission.HasUserAuthorizedPermission(Permission.FineLocation))
        {
            SetText("Requesting location permission...");

            Permission.RequestUserPermission(Permission.FineLocation);

            float permissionWaitTime = 0f;

            while (!Permission.HasUserAuthorizedPermission(Permission.FineLocation)
                   && permissionWaitTime < 15f)
            {
                permissionWaitTime += Time.unscaledDeltaTime;
                yield return null;
            }

            if (!Permission.HasUserAuthorizedPermission(Permission.FineLocation))
            {
                SetText(
                    "Location permission denied.\n" +
                    "Please enable precise location in App Settings."
                );

                yield break;
            }
        }
#endif

        if (!Input.location.isEnabledByUser)
        {
            SetText(
                "Location service is disabled.\n" +
                "Please enable GPS."
            );

            yield break;
        }

        SetText("Initializing GPS...");

        Input.location.Start(
            desiredAccuracyInMeters,
            updateDistanceInMeters
        );

        float elapsedTime = 0f;

        while (Input.location.status == LocationServiceStatus.Initializing
               && elapsedTime < initializationTimeout)
        {
            elapsedTime += Time.unscaledDeltaTime;

            SetText(
                $"Initializing GPS...\n" +
                $"{elapsedTime:F1}s"
            );

            yield return null;
        }

        if (Input.location.status == LocationServiceStatus.Initializing)
        {
            SetText("GPS initialization timed out.");

            Input.location.Stop();

            yield break;
        }

        if (Input.location.status == LocationServiceStatus.Failed)
        {
            SetText("Failed to acquire GPS location.");

            yield break;
        }

        while (Input.location.status == LocationServiceStatus.Running)
        {
            LocationInfo location = Input.location.lastData;

            SetText(
                $"GPS Running\n\n" +
                $"Latitude : {location.latitude:F6}\n" +
                $"Longitude: {location.longitude:F6}\n" +
                $"Altitude : {location.altitude:F1} m\n" +
                $"Accuracy : {location.horizontalAccuracy:F1} m\n" +
                $"Timestamp: {location.timestamp:F0}"
            );

            yield return new WaitForSecondsRealtime(1f);
        }

        SetText(
            $"GPS Stopped\n" +
            $"Status: {Input.location.status}"
        );
    }

    private void SetText(string message)
    {
        Debug.Log(message);

        if (outputText != null)
        {
            outputText.text = message;
        }
    }

    private void OnDisable()
    {
        if (locationCoroutine != null)
        {
            StopCoroutine(locationCoroutine);
            locationCoroutine = null;
        }

        if (Input.location.status == LocationServiceStatus.Running)
        {
            Input.location.Stop();
        }
    }
}