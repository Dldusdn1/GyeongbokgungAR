using System;
using System.Collections;
using UnityEngine;
using UnityEngine.XR.ARFoundation;

public sealed class EncounterController : MonoBehaviour
{
    [Header("현재 전각 Encounter")]
    [SerializeField] private EncounterDefinition encounter;

    [Header("콘텐츠가 생성될 부모")]
    [SerializeField] private Transform contentParent;

    [Header("Device Test Placement")]
    [SerializeField] private bool useCameraRelativeTestPlacement = true;
    [SerializeField] private Camera arCamera;
    [SerializeField] private float testPlacementDistance = 2f;
    [SerializeField] private float testPlacementVerticalOffset = -0.25f;

    [Header("Tracking Diagnostics")]
    [SerializeField] private Transform xrOrigin;
    [SerializeField] private Transform cameraOffset;

    private GameObject spawnedContent;
    private EncounterLifecycle currentLifecycle;
    private Coroutine encounterDebugCoroutine;
    private ARSession arSession;
    private ARCameraManager arCameraManager;
    private Behaviour cameraPoseDriver;
    private Vector3 debugSpawnCameraPosition;
    private Quaternion debugSpawnCameraRotation;
    private Vector3 debugPreviousCameraPosition;
    private Quaternion debugPreviousCameraRotation;
    private bool hasDebugCameraPose;

    public event Action<EncounterDefinition> EncounterCompleted;
    public event Action<EncounterDefinition> EncounterFailed;
    public event Action<EncounterDefinition> EncounterWrongAnswer;

    public EncounterDefinition CurrentEncounter => encounter;

    public void SetEncounter(EncounterDefinition definition)
    {
        encounter = definition;
    }

    public void StartEncounter()
    {
        if (encounter == null)
        {
            Debug.LogError(
                "[Encounter] EncounterDefinition이 연결되지 않았습니다.",
                this
            );
            return;
        }

        if (encounter.ContentPrefab == null)
        {
            Debug.LogError(
                "[Encounter] Content Prefab이 연결되지 않았습니다.",
                this
            );
            return;
        }

        if (contentParent == null)
        {
            Debug.LogError(
                "[Encounter] Content Parent가 연결되지 않았습니다.",
                this
            );
            return;
        }

        contentParent.gameObject.SetActive(true);

        ClearEncounter();

        spawnedContent = Instantiate(
            encounter.ContentPrefab,
            contentParent
        );

        spawnedContent.transform.localPosition = encounter.PositionOffset;
        spawnedContent.transform.localRotation = Quaternion.Euler(encounter.RotationOffset);

        if (useCameraRelativeTestPlacement)
        {
            PlaceContentInFrontOfCamera();
        }

        LogSpawnedContentState();
        StartEncounterDebugLogging();
        
        currentLifecycle =
            spawnedContent.GetComponentInChildren<EncounterLifecycle>(true);

        if (currentLifecycle == null)
        {
            Debug.LogError(
                $"[Encounter] {encounter.DisplayName} Prefab에 " +
                "EncounterLifecycle이 없습니다.",
                spawnedContent
            );

            return;
        }

        SubscribeLifecycle();

        Debug.Log(
            $"[Encounter] {encounter.DisplayName} 시작 / " +
            $"Type: {encounter.Type}"
        );

        currentLifecycle.Begin();
    }

    private void PlaceContentInFrontOfCamera()
    {
        if (arCamera == null)
        {
            arCamera = Camera.main;
        }

        if (arCamera == null)
        {
            Debug.LogError(
                "[Encounter] AR Camera is missing for device test placement.",
                this
            );
            return;
        }

        Transform cameraTransform = arCamera.transform;
        Vector3 horizontalForward =
            Vector3.ProjectOnPlane(cameraTransform.forward, Vector3.up);

        if (horizontalForward.sqrMagnitude < 0.0001f)
        {
            horizontalForward = Vector3.forward;
        }
        else
        {
            horizontalForward.Normalize();
        }

        Vector3 contentPosition =
            cameraTransform.position +
            horizontalForward * testPlacementDistance +
            Vector3.up * testPlacementVerticalOffset;

        Vector3 directionToCamera =
            Vector3.ProjectOnPlane(
                cameraTransform.position - contentPosition,
                Vector3.up
            );

        if (directionToCamera.sqrMagnitude > 0.0001f)
        {
            spawnedContent.transform.rotation =
                Quaternion.LookRotation(directionToCamera.normalized, Vector3.up) *
                Quaternion.Euler(encounter.RotationOffset);
        }

        spawnedContent.transform.position = contentPosition;
    }

    private void LogSpawnedContentState()
    {
        if (spawnedContent == null)
        {
            Debug.LogError("[Encounter] Content was not instantiated.", this);
            return;
        }

        Camera debugCamera = arCamera != null ? arCamera : Camera.main;
        Vector3 cameraPosition =
            debugCamera != null ? debugCamera.transform.position : Vector3.zero;
        float cameraDistance =
            debugCamera != null
                ? Vector3.Distance(cameraPosition, spawnedContent.transform.position)
                : -1f;

        Renderer[] renderers =
            spawnedContent.GetComponentsInChildren<Renderer>(true);
        int enabledRendererCount = 0;

        foreach (Renderer renderer in renderers)
        {
            if (renderer.enabled && renderer.gameObject.activeInHierarchy)
            {
                enabledRendererCount++;
            }
        }

        Debug.Log(
            "[Encounter] Start requested.\n" +
            $"PuzzleRoot activeSelf={contentParent.gameObject.activeSelf}, " +
            $"activeInHierarchy={contentParent.gameObject.activeInHierarchy}\n" +
            $"Content activeSelf={spawnedContent.activeSelf}, " +
            $"activeInHierarchy={spawnedContent.activeInHierarchy}\n" +
            $"Content worldPosition={spawnedContent.transform.position}\n" +
            $"AR Camera worldPosition={cameraPosition}\n" +
            $"Camera distance={cameraDistance:F2}m\n" +
            $"Content scale={spawnedContent.transform.lossyScale}\n" +
            $"Enabled renderers={enabledRendererCount}/{renderers.Length}",
            spawnedContent
        );
    }

    private void StartEncounterDebugLogging()
    {
        if (encounterDebugCoroutine != null)
        {
            StopCoroutine(encounterDebugCoroutine);
        }

        ResolveTrackingDiagnostics();
        hasDebugCameraPose = false;
        LogEncounterTrackingState("spawn");
        encounterDebugCoroutine =
            StartCoroutine(LogEncounterTrackingForFiveSeconds());
    }

    private void ResolveTrackingDiagnostics()
    {
        if (arCamera == null)
        {
            arCamera = Camera.main;
        }

        if (arSession == null)
        {
            arSession = FindFirstObjectByType<ARSession>();
        }

        if (arCamera != null)
        {
            arCameraManager = arCamera.GetComponent<ARCameraManager>();

            // AR Foundation 6 uses the Input System TrackedPoseDriver by
            // default. Keep this lookup type-agnostic so the diagnostic also
            // works in scenes that still use the deprecated ARPoseDriver.
            cameraPoseDriver =
                arCamera.GetComponent("TrackedPoseDriver") as Behaviour;

            if (cameraPoseDriver == null)
            {
                cameraPoseDriver =
                    arCamera.GetComponent("ARPoseDriver") as Behaviour;
            }
        }
    }

    private IEnumerator LogEncounterTrackingForFiveSeconds()
    {
        for (int second = 1; second <= 5; second++)
        {
            yield return new WaitForSecondsRealtime(1f);

            if (spawnedContent == null)
            {
                break;
            }

            LogEncounterTrackingState($"{second}s");
        }

        encounterDebugCoroutine = null;
    }

    private void LogEncounterTrackingState(string sample)
    {
        if (spawnedContent == null)
        {
            return;
        }

        Transform puzzleTransform = spawnedContent.transform;
        Transform cameraTransform =
            arCamera != null ? arCamera.transform : null;

        string puzzleParent =
            puzzleTransform.parent != null
                ? puzzleTransform.parent.name
                : "<none>";
        Vector3 xrOriginPosition =
            xrOrigin != null ? xrOrigin.position : Vector3.zero;
        Quaternion xrOriginRotation =
            xrOrigin != null ? xrOrigin.rotation : Quaternion.identity;
        Vector3 cameraOffsetPosition =
            cameraOffset != null ? cameraOffset.position : Vector3.zero;
        Vector3 cameraWorldPosition =
            cameraTransform != null ? cameraTransform.position : Vector3.zero;
        Vector3 cameraLocalPosition =
            cameraTransform != null ? cameraTransform.localPosition : Vector3.zero;
        Quaternion cameraWorldRotation =
            cameraTransform != null ? cameraTransform.rotation : Quaternion.identity;
        Quaternion cameraLocalRotation =
            cameraTransform != null ? cameraTransform.localRotation : Quaternion.identity;
        float distance =
            cameraTransform != null
                ? Vector3.Distance(cameraWorldPosition, puzzleTransform.position)
                : -1f;

        if (!hasDebugCameraPose && cameraTransform != null)
        {
            debugSpawnCameraPosition = cameraWorldPosition;
            debugSpawnCameraRotation = cameraWorldRotation;
            debugPreviousCameraPosition = cameraWorldPosition;
            debugPreviousCameraRotation = cameraWorldRotation;
            hasDebugCameraPose = true;
        }

        float deltaPosition = hasDebugCameraPose
            ? Vector3.Distance(cameraWorldPosition, debugPreviousCameraPosition)
            : 0f;
        float deltaRotation = hasDebugCameraPose
            ? Quaternion.Angle(cameraWorldRotation, debugPreviousCameraRotation)
            : 0f;
        float deltaPositionFromSpawn = hasDebugCameraPose
            ? Vector3.Distance(cameraWorldPosition, debugSpawnCameraPosition)
            : 0f;
        float deltaRotationFromSpawn = hasDebugCameraPose
            ? Quaternion.Angle(cameraWorldRotation, debugSpawnCameraRotation)
            : 0f;

        string sessionComponentState = arSession != null
            ? $"enabled={arSession.enabled}, active={arSession.gameObject.activeInHierarchy}, " +
              $"subsystemRunning={arSession.subsystem != null && arSession.subsystem.running}, " +
              $"requestedMode={arSession.requestedTrackingMode}, " +
              $"currentMode={arSession.currentTrackingMode}"
            : "<missing>";
        string cameraManagerState = arCameraManager != null
            ? $"enabled={arCameraManager.enabled}, active={arCameraManager.gameObject.activeInHierarchy}, " +
              $"subsystemRunning={arCameraManager.subsystem != null && arCameraManager.subsystem.running}, " +
              $"facing={arCameraManager.currentFacingDirection}, " +
              $"autoFocus={arCameraManager.autoFocusEnabled}"
            : "<missing>";
        string poseDriverState = cameraPoseDriver != null
            ? $"{cameraPoseDriver.GetType().FullName}, enabled={cameraPoseDriver.enabled}, " +
              $"active={cameraPoseDriver.gameObject.activeInHierarchy}"
            : "<missing>";

        Debug.Log(
            $"[EncounterDebug] Sample={sample}\n" +
            $"Puzzle parent={puzzleParent}\n" +
            $"Puzzle worldPosition={puzzleTransform.position}\n" +
            $"Puzzle localPosition={puzzleTransform.localPosition}\n" +
            $"XR Origin worldPosition={xrOriginPosition}\n" +
            $"XR Origin rotation={xrOriginRotation.eulerAngles}\n" +
            $"Camera Offset worldPosition={cameraOffsetPosition}\n" +
            $"ARSession.state={ARSession.state}\n" +
            $"ARSession.notTrackingReason={ARSession.notTrackingReason}\n" +
            $"ARSession component={sessionComponentState}\n" +
            $"ARCameraManager={cameraManagerState}\n" +
            $"Camera pose driver={poseDriverState}\n" +
            $"AR Camera worldPosition={cameraWorldPosition}\n" +
            $"AR Camera localPosition={cameraLocalPosition}\n" +
            $"AR Camera worldRotation={cameraWorldRotation.eulerAngles}\n" +
            $"AR Camera localRotation={cameraLocalRotation.eulerAngles}\n" +
            $"Camera delta(previous): position={deltaPosition:F4}m, " +
            $"rotation={deltaRotation:F3}deg\n" +
            $"Camera delta(spawn): position={deltaPositionFromSpawn:F4}m, " +
            $"rotation={deltaRotationFromSpawn:F3}deg\n" +
            $"Distance(camera,puzzle)={distance:F3}m",
            spawnedContent
        );

        if (cameraTransform != null)
        {
            debugPreviousCameraPosition = cameraWorldPosition;
            debugPreviousCameraRotation = cameraWorldRotation;
        }
    }

    private void SubscribeLifecycle()
    {
        currentLifecycle.Completed += HandleCompleted;
        currentLifecycle.Failed += HandleFailed;
        currentLifecycle.WrongAnswer += HandleWrongAnswer;
    }

    private void UnsubscribeLifecycle()
    {
        if (currentLifecycle == null)
        {
            return;
        }

        currentLifecycle.Completed -= HandleCompleted;
        currentLifecycle.Failed -= HandleFailed;
        currentLifecycle.WrongAnswer -= HandleWrongAnswer;
    }

    private void HandleCompleted()
    {
        Debug.Log(
            $"[Encounter] {encounter.DisplayName} 완료 신호 수신"
        );

        EncounterCompleted?.Invoke(encounter);
    }

    private void HandleFailed()
    {
        Debug.Log(
            $"[Encounter] {encounter.DisplayName} 실패 신호 수신"
        );

        EncounterFailed?.Invoke(encounter);
    }

    private void HandleWrongAnswer()
    {
        Debug.Log(
            $"[Encounter] {encounter.DisplayName} 오답 신호 수신"
        );

        EncounterWrongAnswer?.Invoke(encounter);
    }

    public void ClearEncounter()
    {
        if (encounterDebugCoroutine != null)
        {
            StopCoroutine(encounterDebugCoroutine);
            encounterDebugCoroutine = null;
        }

        UnsubscribeLifecycle();

        currentLifecycle = null;

        if (spawnedContent == null)
        {
            return;
        }

        Destroy(spawnedContent);
        spawnedContent = null;
    }

    // 개발 테스트용
    public void DebugCompleteCurrentEncounter()
    {
        if (currentLifecycle == null)
        {
            Debug.LogWarning(
                "[Encounter] 실행 중인 Encounter가 없습니다.",
                this
            );
            return;
        }

        currentLifecycle.Complete();
    }

    public void DebugWrongAnswer()
    {
        currentLifecycle?.ReportWrongAnswer();
    }

    public void DebugFail()
    {
        currentLifecycle?.Fail();
    }

    private void OnDestroy()
    {
        UnsubscribeLifecycle();
    }
}
