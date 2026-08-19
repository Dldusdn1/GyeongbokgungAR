using UnityEngine;

public sealed class DeviceHeadingProvider : MonoBehaviour
{
#if UNITY_EDITOR
    [Header("TEST Only - Editor Heading")]
    [SerializeField, Range(0f, 360f)] private float testTrueHeadingDegrees;
    [SerializeField] private float testHeadingAccuracyDegrees = 5f;
#endif

    public HeadingReadiness Readiness { get; private set; } =
        HeadingReadiness.NotStarted;

    public HeadingSample CurrentHeading { get; private set; }

    public bool HasHeading => CurrentHeading.IsValid;

    private void OnEnable()
    {
#if UNITY_EDITOR
        SetReadiness(HeadingReadiness.EditorUnavailable);
#else
        Input.compass.enabled = true;
        SetReadiness(HeadingReadiness.WaitingForData);
#endif
    }

    private void Update()
    {
#if !UNITY_EDITOR
        float accuracy = Input.compass.headingAccuracy;
        float trueHeading = Input.compass.trueHeading;

        if (accuracy < 0f || float.IsNaN(trueHeading) || float.IsInfinity(trueHeading))
        {
            CurrentHeading = default;
            SetReadiness(HeadingReadiness.Unreliable);
            return;
        }

        CurrentHeading = new HeadingSample(
            NavigationAngleMath.NormalizeDegrees(trueHeading),
            accuracy,
            Time.realtimeSinceStartupAsDouble);
        SetReadiness(HeadingReadiness.Running);
#endif
    }

    private void OnDisable()
    {
#if !UNITY_EDITOR
        Input.compass.enabled = false;
        CurrentHeading = default;
        SetReadiness(HeadingReadiness.Stopped);
#endif
    }

#if UNITY_EDITOR
    [ContextMenu("Inject TEST Editor Heading")]
    private void InjectEditorTestHeading()
    {
        if (testHeadingAccuracyDegrees < 0f)
        {
            CurrentHeading = default;
            SetReadiness(HeadingReadiness.Unreliable);
            return;
        }

        CurrentHeading = new HeadingSample(
            NavigationAngleMath.NormalizeDegrees(testTrueHeadingDegrees),
            testHeadingAccuracyDegrees,
            Time.realtimeSinceStartupAsDouble);
        SetReadiness(HeadingReadiness.Running);
        Debug.Log("[Navigation] TEST Editor heading injected.", this);
    }

    [ContextMenu("Clear TEST Editor Heading")]
    private void ClearEditorTestHeading()
    {
        CurrentHeading = default;
        SetReadiness(HeadingReadiness.EditorUnavailable);
    }
#endif

    private void SetReadiness(HeadingReadiness readiness)
    {
        if (Readiness == readiness)
        {
            return;
        }

        Readiness = readiness;
        Debug.Log($"[Navigation] Heading state -> {Readiness}", this);
    }
}
