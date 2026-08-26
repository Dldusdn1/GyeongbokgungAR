using System.Collections;
using Google.XR.ARCoreExtensions;
using UnityEngine;
using UnityEngine.XR.ARSubsystems;

public sealed class ArCoreVpsLocalizer : VpsLocalizationProvider
{
    [Header("ARCore")]
    [SerializeField] private AREarthManager earthManager;

    [Header("Localization")]
    [SerializeField] private float localizationTimeoutSeconds = 30f;

    [Header("Accuracy")]
    [SerializeField] private float maxHorizontalAccuracyMeters = 5f;
    [SerializeField] private float maxYawAccuracyDegrees = 10f;

    [Header("VPS")]
    [Tooltip(
        "If enabled, localization fails when VPS coverage " +
        "is unavailable at the current location."
    )]
    [SerializeField] private bool requireVpsCoverage = true;

    [Header("Development Testing")]
    [Tooltip(
        "Forces Localized after Scan in Editor or Development Builds only. " +
        "Release builds always use the real ARCore localization flow."
    )]
    [SerializeField] private bool forceDebugLocalization;

    private Coroutine localizationCoroutine;
    private VpsAvailabilityPromise vpsPromise;
    private float lastAccuracyLogTime = float.NegativeInfinity;
    private double lastLoggedHorizontalAccuracy;
    private double lastLoggedYawAccuracy;
    private bool hasLoggedAccuracy;

    public override void StartLocalization()
    {
        ResetAccuracyLogThrottle();
#if UNITY_EDITOR
        if (!forceDebugLocalization)
        {
            ChangeState(VpsLocalizationState.Scanning);
            ChangeState(VpsLocalizationState.Failed);
            return;
        }
#endif

#if UNITY_EDITOR || DEVELOPMENT_BUILD
        if (forceDebugLocalization)
        {
            if (localizationCoroutine != null)
            {
                StopCoroutine(localizationCoroutine);
            }

            localizationCoroutine =
                StartCoroutine(ForceDebugLocalizationRoutine());
            return;
        }
#endif

        if (earthManager == null)
        {
            Debug.LogError(
                "[ARCore VPS] AREarthManager is missing.",
                this
            );

            ChangeState(VpsLocalizationState.Failed);
            return;
        }

        if (localizationCoroutine != null)
        {
            StopCoroutine(localizationCoroutine);
        }

        localizationCoroutine =
            StartCoroutine(LocalizeRoutine());
    }

#if UNITY_EDITOR || DEVELOPMENT_BUILD
    private IEnumerator ForceDebugLocalizationRoutine()
    {
        ChangeState(VpsLocalizationState.Scanning);

        yield return null;

        Debug.Log(
            "[ARCore VPS] DEBUG localization forced.",
            this
        );

        ChangeState(VpsLocalizationState.Localized);
        localizationCoroutine = null;
    }
#endif

    private IEnumerator LocalizeRoutine()
    {
        ChangeState(VpsLocalizationState.Scanning);

        Debug.Log(
            "[ARCore VPS] Localization started.",
            this
        );

        // 1. Wait until Geospatial support can be determined.
        FeatureSupported support =
            earthManager.IsGeospatialModeSupported(
                GeospatialMode.Enabled
            );

        float supportWaitTime = 0f;

        while (support == FeatureSupported.Unknown &&
               supportWaitTime < 5f)
        {
            supportWaitTime += Time.deltaTime;

            yield return null;

            support =
                earthManager.IsGeospatialModeSupported(
                    GeospatialMode.Enabled
                );
        }

        if (support != FeatureSupported.Supported)
        {
            Debug.LogError(
                $"[ARCore VPS] Geospatial is not supported. " +
                $"Support = {support}",
                this
            );

            FailLocalization();
            yield break;
        }

        Debug.Log(
            "[ARCore VPS] Geospatial supported.",
            this
        );

        // 2. GPS must already be running.
        if (Input.location.status !=
            LocationServiceStatus.Running)
        {
            Debug.LogError(
                $"[ARCore VPS] Location service is not running. " +
                $"Status = {Input.location.status}",
                this
            );

            FailLocalization();
            yield break;
        }

        LocationInfo currentLocation =
            Input.location.lastData;

        double latitude =
            currentLocation.latitude;

        double longitude =
            currentLocation.longitude;

        Debug.Log(
            $"[VPS] coverageQueryPoint=({latitude:F6}, {longitude:F6}) " +
            "source=Current Device",
            this
        );

        // 3. Check VPS coverage.
        yield return CheckVpsAvailability(
            latitude,
            longitude
        );

        if (State == VpsLocalizationState.Failed)
        {
            yield break;
        }

        // 4. Wait for Earth tracking and sufficient accuracy.
        yield return WaitForLocalization();
    }

    private IEnumerator CheckVpsAvailability(
        double latitude,
        double longitude)
    {
        Debug.Log(
            "[ARCore VPS] Checking VPS availability at the Current Device point...",
            this
        );

        vpsPromise =
            AREarthManager.CheckVpsAvailabilityAsync(
                latitude,
                longitude
            );

        while (vpsPromise.State ==
               PromiseState.Pending)
        {
            yield return null;
        }

        if (vpsPromise.State ==
            PromiseState.Cancelled)
        {
            Debug.LogWarning(
                "[ARCore VPS] VPS availability check cancelled.",
                this
            );

            FailLocalization();
            yield break;
        }

        VpsAvailability availability =
            vpsPromise.Result;

        Debug.Log(
            $"[ARCore VPS] VPS availability = " +
            $"{availability}",
            this
        );

        switch (availability)
        {
            case VpsAvailability.Available:
                Debug.Log(
                    "[ARCore VPS] VPS coverage available.",
                    this
                );
                break;

            case VpsAvailability.Unavailable:
                Debug.LogWarning(
                    "[ARCore VPS] VPS coverage unavailable.",
                    this
                );

                if (requireVpsCoverage)
                {
                    FailLocalization();
                }

                break;

            case VpsAvailability.ErrorNotAuthorized:
                Debug.LogError(
                    "[ARCore VPS] ARCore API authorization failed. " +
                    "Check API key and Google Cloud settings.",
                    this
                );

                FailLocalization();
                break;

            case VpsAvailability.ErrorNetworkConnection:
                Debug.LogError(
                    "[ARCore VPS] Network error while checking VPS.",
                    this
                );

                FailLocalization();
                break;

            case VpsAvailability.ErrorResourceExhausted:
                Debug.LogError(
                    "[ARCore VPS] ARCore API quota exhausted.",
                    this
                );

                FailLocalization();
                break;

            default:
                Debug.LogError(
                    $"[ARCore VPS] VPS check failed: " +
                    $"{availability}",
                    this
                );

                FailLocalization();
                break;
        }
    }

    private IEnumerator WaitForLocalization()
    {
        float elapsed = 0f;

        while (elapsed <
               localizationTimeoutSeconds)
        {
            EarthState earthState =
                earthManager.EarthState;

            if (earthState != EarthState.Enabled)
            {
                Debug.LogWarning(
                    $"[ARCore VPS] Earth state = " +
                    $"{earthState}",
                    this
                );

                // Authorization/configuration failures
                // should not wait for the full timeout.
                if (earthState ==
                        EarthState.ErrorNotAuthorized ||
                    earthState ==
                        EarthState.ErrorGeospatialModeDisabled ||
                    earthState ==
                        EarthState.ErrorInternal)
                {
                    FailLocalization();
                    yield break;
                }
            }

            if (earthManager.EarthTrackingState ==
                TrackingState.Tracking)
            {
                GeospatialPose pose =
                    earthManager.CameraGeospatialPose;

                bool horizontalAccurate =
                    pose.HorizontalAccuracy <=
                    maxHorizontalAccuracyMeters;

                bool yawAccurate =
                    pose.OrientationYawAccuracy <=
                    maxYawAccuracyDegrees;

                if (horizontalAccurate &&
                    yawAccurate)
                {
                    HandleLocalizationSuccess(
                        pose
                    );

                    yield break;
                }

                if (ShouldLogAccuracy(pose.HorizontalAccuracy, pose.OrientationYawAccuracy))
                {
                    Debug.Log(
                        "[ARCore VPS] Tracking, but accuracy " +
                        "is not sufficient yet. " +
                        $"Horizontal={pose.HorizontalAccuracy:F2}m, " +
                        $"Yaw={pose.OrientationYawAccuracy:F2}deg",
                        this
                    );
                }
            }

            elapsed += Time.deltaTime;

            yield return null;
        }

        Debug.LogWarning(
            "[ARCore VPS] Localization timed out.",
            this
        );

        FailLocalization();
    }

    private void HandleLocalizationSuccess(
        GeospatialPose pose)
    {
        Debug.Log(
            "[ARCore VPS] Localization succeeded.\n" +
            $"Latitude: {pose.Latitude}\n" +
            $"Longitude: {pose.Longitude}\n" +
            $"Altitude: {pose.Altitude}\n" +
            $"Horizontal Accuracy: " +
            $"{pose.HorizontalAccuracy:F2} m\n" +
            $"Yaw Accuracy: " +
            $"{pose.OrientationYawAccuracy:F2} deg",
            this
        );

        ChangeState(
            VpsLocalizationState.Localized
        );

        localizationCoroutine = null;
    }

    private void FailLocalization()
    {
        ChangeState(
            VpsLocalizationState.Failed
        );

        localizationCoroutine = null;
    }

    private void OnDisable()
    {
        ResetAccuracyLogThrottle();
        if (vpsPromise != null &&
            vpsPromise.State ==
                PromiseState.Pending)
        {
            vpsPromise.Cancel();
        }

        if (localizationCoroutine != null)
        {
            StopCoroutine(
                localizationCoroutine
            );

            localizationCoroutine = null;
        }
    }

    public override void ResetToIdle()
    {
        ResetAccuracyLogThrottle();
        if (vpsPromise != null && vpsPromise.State == PromiseState.Pending)
        {
            vpsPromise.Cancel();
        }

        if (localizationCoroutine != null)
        {
            StopCoroutine(localizationCoroutine);
            localizationCoroutine = null;
        }

        vpsPromise = null;
        base.ResetToIdle();
    }

    private void ResetAccuracyLogThrottle()
    {
        lastAccuracyLogTime = float.NegativeInfinity;
        lastLoggedHorizontalAccuracy = 0f;
        lastLoggedYawAccuracy = 0f;
        hasLoggedAccuracy = false;
    }

    private bool ShouldLogAccuracy(double horizontalAccuracy, double yawAccuracy)
    {
        float now = Time.unscaledTime;
        bool changedEnough = !hasLoggedAccuracy ||
            System.Math.Abs(horizontalAccuracy - lastLoggedHorizontalAccuracy) >= 1d ||
            System.Math.Abs(yawAccuracy - lastLoggedYawAccuracy) >= 1d;
        bool intervalElapsed = now - lastAccuracyLogTime >= 1f;
        if (!changedEnough && !intervalElapsed)
        {
            return false;
        }

        lastAccuracyLogTime = now;
        lastLoggedHorizontalAccuracy = horizontalAccuracy;
        lastLoggedYawAccuracy = yawAccuracy;
        hasLoggedAccuracy = true;
        return true;
    }
}
