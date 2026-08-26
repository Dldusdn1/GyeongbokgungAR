using System.Collections;
using UnityEngine;

#if UNITY_ANDROID
using UnityEngine.Android;
#endif

public sealed class LocationServiceInitializer : MonoBehaviour
{
    [SerializeField] private float desiredAccuracyInMeters = 10f;
    [SerializeField] private float updateDistanceInMeters = 1f;
    [SerializeField] private float initializationTimeoutSeconds = 20f;
    [SerializeField] private float logIntervalSeconds = 5f;

    private Coroutine initializationCoroutine;

    public GpsLocationReadiness Readiness { get; private set; } =
        GpsLocationReadiness.NotStarted;

    public GpsLocationSample CurrentLocation { get; private set; }

    public bool HasLocation => CurrentLocation.IsValid;

    private void Start()
    {
        initializationCoroutine = StartCoroutine(InitializeLocationService());
    }

    private IEnumerator InitializeLocationService()
    {
#if UNITY_EDITOR
        Readiness = GpsLocationReadiness.EditorUnavailable;
        Debug.Log(
            "[GPS] Real location service is only initialized on a device.",
            this
        );
        yield break;
#endif

#if UNITY_ANDROID
        if (!Permission.HasUserAuthorizedPermission(Permission.FineLocation))
        {
            Readiness = GpsLocationReadiness.RequestingPermission;
            Debug.Log("[GPS] Requesting precise location permission.", this);
            Permission.RequestUserPermission(Permission.FineLocation);

            float permissionWaitTime = 0f;
            while (!Permission.HasUserAuthorizedPermission(Permission.FineLocation) &&
                   permissionWaitTime < 15f)
            {
                permissionWaitTime += Time.unscaledDeltaTime;
                yield return null;
            }

            if (!Permission.HasUserAuthorizedPermission(Permission.FineLocation))
            {
                Readiness = GpsLocationReadiness.PermissionDenied;
                Debug.LogError(
                    "[GPS] Precise location permission was denied.",
                    this
                );
                yield break;
            }
        }
#endif

        if (!Input.location.isEnabledByUser)
        {
            Readiness = GpsLocationReadiness.DisabledByUser;
            Debug.LogError("[GPS] Location services are disabled on the device.", this);
            yield break;
        }

        if (Input.location.status != LocationServiceStatus.Running)
        {
            Readiness = GpsLocationReadiness.Initializing;
            Debug.Log("[GPS] Starting location service.", this);
            Input.location.Start(desiredAccuracyInMeters, updateDistanceInMeters);
        }

        float elapsed = 0f;
        while (Input.location.status == LocationServiceStatus.Initializing &&
               elapsed < initializationTimeoutSeconds)
        {
            elapsed += Time.unscaledDeltaTime;
            yield return null;
        }

        if (Input.location.status != LocationServiceStatus.Running)
        {
            Readiness = GpsLocationReadiness.Failed;
            Debug.LogError(
                $"[GPS] Location service failed to start. Status = {Input.location.status}",
                this
            );
            yield break;
        }

        Debug.Log("[GPS] Location service is running.", this);
        Readiness = GpsLocationReadiness.Running;

        float nextLogTime = 0f;
        while (Input.location.status == LocationServiceStatus.Running)
        {
            LocationInfo location = Input.location.lastData;
            CurrentLocation = GpsLocationSample.FromLocationInfo(location);

            if (Time.unscaledTime >= nextLogTime)
            {
                nextLogTime = Time.unscaledTime + logIntervalSeconds;
                Debug.Log(
                    "[GPS] Position update. " +
                    $"Latitude={location.latitude:F6}, " +
                    $"Longitude={location.longitude:F6}, " +
                    $"Altitude={location.altitude:F1}m, " +
                    $"HorizontalAccuracy={location.horizontalAccuracy:F1}m, " +
                    $"Timestamp={location.timestamp:F0}",
                    this
                );
            }

            yield return null;
        }

        Readiness = GpsLocationReadiness.Stopped;
        Debug.LogWarning(
            $"[GPS] Location service stopped. Status = {Input.location.status}",
            this
        );

        initializationCoroutine = null;
    }

    private void OnDisable()
    {
        if (initializationCoroutine != null)
        {
            StopCoroutine(initializationCoroutine);
            initializationCoroutine = null;
        }
    }
}
