using System;
using System.Collections;
using Google.XR.ARCoreExtensions;
using UnityEngine;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.ARSubsystems;

public sealed class EncounterController : MonoBehaviour
{
    [Header("현재 전각 Encounter")]
    [SerializeField] private EncounterDefinition encounter;

    [Header("콘텐츠가 생성될 부모")]
    [SerializeField] private Transform contentParent;

    [Header("Camera-Relative Placement")]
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
    private ARAnchorManager anchorManager;
    private Behaviour cameraPoseDriver;
    private ARGeospatialAnchor geospatialAnchor;
    private ResolveAnchorOnTerrainPromise terrainAnchorPromise;
    private ResolveAnchorOnRooftopPromise rooftopAnchorPromise;
    private Coroutine geospatialPlacementCoroutine;
    private int placementGeneration;
    private bool placementInProgress;
    private Vector3 debugSpawnCameraPosition;
    private Quaternion debugSpawnCameraRotation;
    private Vector3 debugPreviousCameraPosition;
    private Quaternion debugPreviousCameraRotation;
    private bool hasDebugCameraPose;
    private ARAnchor localPlacementAnchor;
    private Coroutine localPlacementCoroutine;
    private readonly System.Collections.Generic.List<ARRaycastHit> floorHits = new();

    public event Action<EncounterDefinition> EncounterCompleted;
    public event Action<EncounterDefinition> EncounterFailed;
    public event Action<EncounterDefinition> EncounterWrongAnswer;
    public event Action EncounterStarted;
    public event Action<string> EncounterStartFailed;

    public EncounterDefinition CurrentEncounter => encounter;
    public GameObject SpawnedContent => spawnedContent;

    public void SetEncounter(EncounterDefinition definition)
    {
        encounter = definition;
        if (encounter != null)
        {
            Debug.Log(
                $"[Encounter] anchorSource=EncounterDefinition '{encounter.name}' " +
                $"(siteId={encounter.SiteId})\n" +
                $"[Encounter] anchorCoordinate=({encounter.Latitude:F6}, {encounter.Longitude:F6})",
                this);
        }
    }

    /// <summary>
    /// Reuses the active scene's AR camera for a place encounter. This keeps
    /// the player in Test_AR_UI instead of replacing its camera scene.
    /// </summary>
    public void ConfigureForActiveCamera(
        EncounterDefinition definition,
        Transform parent,
        Camera camera)
    {
        ClearEncounter();
        encounter = definition;
        contentParent = parent;
        arCamera = camera;
    }

    public void StartEncounter()
    {
        if (placementInProgress || spawnedContent != null)
        {
            Debug.LogWarning("[Encounter] A placement request is already active.", this);
            return;
        }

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

        ClearEncounter();
        int generation = ++placementGeneration;
        placementInProgress = true;

        if (!encounter.HasValidScaleMultiplier)
        {
            NotifyEncounterStartFailed("Scale multiplier must be finite and greater than zero.", generation);
            return;
        }

        switch (encounter.PlacementMode)
        {
            case EncounterPlacementMode.CameraRelative:
                if (encounter.HasLocalFallbackPlacement)
                {
                    StartCameraRelativePlacement("Local AR fallback placement was selected.", generation);
                    break;
                }
#if UNITY_EDITOR || DEVELOPMENT_BUILD
                StartCameraRelativePlacement("Camera-relative placement was selected.", generation);
#else
                NotifyEncounterStartFailed(
                    $"Camera-relative placement is unavailable in release build for '{encounter.SiteId}'.",
                    generation);
#endif
                break;

            case EncounterPlacementMode.GeospatialFixed:
                if (!encounter.TryValidateGeospatialPlacement(out string validationError))
                {
                    NotifyEncounterStartFailed(validationError, generation);
                    return;
                }

                StartGeospatialPlacement(generation);
                break;

            default:
                NotifyEncounterStartFailed("Unsupported encounter placement mode.", generation);
                break;
        }
    }

    private void StartGeospatialPlacement(int generation)
    {
        AREarthManager earthManager = FindFirstObjectByType<AREarthManager>();
        if (earthManager == null ||
            earthManager.EarthState != EarthState.Enabled ||
            earthManager.EarthTrackingState != TrackingState.Tracking)
        {
            NotifyEncounterStartFailed(
                "Geospatial Earth tracking is not ready for anchor creation.", generation);
            return;
        }

        if (!TryGetAnchorManager(out ARAnchorManager manager))
        {
            NotifyEncounterStartFailed("ARAnchorManager is unavailable.", generation);
            return;
        }

        switch (encounter.GeospatialAnchorType)
        {
            case GeospatialAnchorType.Terrain:
                terrainAnchorPromise = manager.ResolveAnchorOnTerrainAsync(
                    encounter.Latitude,
                    encounter.Longitude,
                    encounter.AltitudeAboveSurface,
                    encounter.EunRotation);
                geospatialPlacementCoroutine = StartCoroutine(ResolveTerrainAnchor(generation, terrainAnchorPromise));
                break;

            case GeospatialAnchorType.Rooftop:
                rooftopAnchorPromise = manager.ResolveAnchorOnRooftopAsync(
                    encounter.Latitude,
                    encounter.Longitude,
                    encounter.AltitudeAboveSurface,
                    encounter.EunRotation);
                geospatialPlacementCoroutine = StartCoroutine(ResolveRooftopAnchor(generation, rooftopAnchorPromise));
                break;

            case GeospatialAnchorType.Wgs84:
                geospatialAnchor = manager.AddAnchor(
                    encounter.Latitude,
                    encounter.Longitude,
                    encounter.Altitude,
                    encounter.EunRotation);

                if (geospatialAnchor == null)
                {
                    NotifyEncounterStartFailed("WGS84 anchor creation returned null.", generation);
                    return;
                }

                SpawnContent(geospatialAnchor.transform, false, generation);
                break;

            default:
                NotifyEncounterStartFailed("Unsupported geospatial anchor type.", generation);
                break;
        }
    }

    private IEnumerator ResolveTerrainAnchor(int generation, ResolveAnchorOnTerrainPromise promise)
    {
        yield return promise;

        ResolveAnchorOnTerrainResult result = promise.Result;
        if (!IsCurrentPlacement(generation))
        {
            DestroyStaleAnchor(result?.Anchor);
            yield break;
        }

        terrainAnchorPromise = null;
        geospatialPlacementCoroutine = null;

        if (result != null && result.TerrainAnchorState == TerrainAnchorState.Success && result.Anchor != null)
        {
            geospatialAnchor = result.Anchor;
            SpawnContent(geospatialAnchor.transform, false, generation);
            yield break;
        }

        string state = result != null ? result.TerrainAnchorState.ToString() : "No result";
        NotifyEncounterStartFailed(
            $"Terrain anchor resolution failed: {state}.", generation);
    }

    private IEnumerator ResolveRooftopAnchor(int generation, ResolveAnchorOnRooftopPromise promise)
    {
        yield return promise;

        ResolveAnchorOnRooftopResult result = promise.Result;
        if (!IsCurrentPlacement(generation))
        {
            DestroyStaleAnchor(result?.Anchor);
            yield break;
        }

        rooftopAnchorPromise = null;
        geospatialPlacementCoroutine = null;

        if (result != null && result.RooftopAnchorState == RooftopAnchorState.Success && result.Anchor != null)
        {
            geospatialAnchor = result.Anchor;
            SpawnContent(geospatialAnchor.transform, false, generation);
            yield break;
        }

        string state = result != null ? result.RooftopAnchorState.ToString() : "No result";
        NotifyEncounterStartFailed(
            $"Rooftop anchor resolution failed: {state}.", generation);
    }

    private bool TryGetAnchorManager(out ARAnchorManager manager)
    {
        anchorManager ??= FindFirstObjectByType<ARAnchorManager>();

        if (anchorManager == null && xrOrigin != null)
        {
            anchorManager = xrOrigin.GetComponent<ARAnchorManager>();
            if (anchorManager == null)
            {
                anchorManager = xrOrigin.gameObject.AddComponent<ARAnchorManager>();
            }
        }

        manager = anchorManager;
        return manager != null;
    }

    private void StartCameraRelativePlacement(string reason, int generation)
    {
        if (encounter.LocalFloorPlacement || encounter.LocalViewpointPlacement)
        {
            localPlacementCoroutine = StartCoroutine(PrepareLocalPlacement(generation));
            return;
        }
        if (contentParent == null)
        {
            NotifyEncounterStartFailed("Content Parent is missing for camera-relative placement.", generation);
            return;
        }

        Debug.Log($"[Encounter] Camera-relative placement: {reason}", this);
        SpawnContent(contentParent, true, generation);
    }

    private IEnumerator PrepareLocalPlacement(int generation)
    {
        if (arCamera == null) arCamera = Camera.main;
        if (arCamera == null || !TryGetAnchorManager(out ARAnchorManager manager))
        {
            NotifyEncounterStartFailed("Local AR camera/anchor manager missing.", generation);
            yield break;
        }
        manager.enabled = true;
        ARPlaneManager planes = null;
        ARRaycastManager rays = null;
        if (encounter.LocalFloorPlacement)
        {
            planes = manager.GetComponent<ARPlaneManager>();
            if (planes == null) planes = manager.gameObject.AddComponent<ARPlaneManager>();
            planes.enabled = true;
            planes.requestedDetectionMode |= PlaneDetectionMode.Horizontal;
            rays = manager.GetComponent<ARRaycastManager>();
            if (rays == null) rays = manager.gameObject.AddComponent<ARRaycastManager>();
            rays.enabled = true;
        }
        float deadline = Time.realtimeSinceStartup + 30f;
        while (IsCurrentPlacement(generation) && Time.realtimeSinceStartup < deadline)
        {
            if (ARSession.state == ARSessionState.SessionTracking && manager.subsystem != null && manager.subsystem.running)
            {
                if (encounter.LocalViewpointPlacement)
                {
                    Vector3 forward = Vector3.ProjectOnPlane(arCamera.transform.forward, Vector3.up).normalized;
                    if (forward.sqrMagnitude > 0.5f)
                    {
                        Pose pose = new(arCamera.transform.position + forward * encounter.LocalViewpointDistance,
                            Quaternion.LookRotation(forward, Vector3.up));
                        localPlacementCoroutine = null;
                        CreateLocalAnchorAndSpawn(pose, null, generation);
                        yield break;
                    }
                }
                else
                {
                    Vector3 forward = Vector3.ProjectOnPlane(arCamera.transform.forward, Vector3.up).normalized;
                    if (forward.sqrMagnitude < 0.5f) { yield return null; continue; }
                    Vector3 ahead = arCamera.transform.position + forward * Mathf.Max(1f, encounter.LocalViewpointDistance);
                    if (!rays.Raycast(new Ray(ahead, Vector3.down), floorHits, TrackableType.PlaneWithinPolygon))
                    { yield return null; continue; }
                    ARPlane lowestPlane = null;
                    Pose lowestPose = default;
                    foreach (ARRaycastHit hit in floorHits)
                    {
                        ARPlane plane = planes.GetPlane(hit.trackableId);
                        if (plane == null || plane.alignment != PlaneAlignment.HorizontalUp ||
                            plane.trackingState != TrackingState.Tracking ||
                            hit.pose.position.y > arCamera.transform.position.y - 0.5f) continue;

                        if (lowestPlane == null || hit.pose.position.y < lowestPose.position.y)
                        {
                            lowestPlane = plane;
                            lowestPose = new Pose(
                                hit.pose.position,
                                Quaternion.LookRotation(-forward, Vector3.up));
                        }
                    }

                    if (lowestPlane != null)
                    {
                        localPlacementCoroutine = null;
                        CreateLocalAnchorAndSpawn(lowestPose, lowestPlane, generation);
                        yield break;
                    }
                }
            }
            yield return null;
        }
        localPlacementCoroutine = null;
        NotifyEncounterStartFailed("Local AR placement failed.", generation);
    }

    private async void CreateLocalAnchorAndSpawn(Pose pose, ARPlane plane, int generation)
    {
        if (!IsCurrentPlacement(generation)) return;

        if (!TryGetAnchorManager(out ARAnchorManager manager))
        {
            NotifyEncounterStartFailed("Local AR anchor manager missing.", generation);
            return;
        }

        ARAnchor anchor = null;
        string anchorApi = "ARAnchorManager.AttachAnchor";
        try
        {
            if (plane != null && manager.subsystem != null)
            {
                try
                {
                    anchor = manager.AttachAnchor(plane, pose);
                }
                catch (Exception exception)
                {
                    LogDevelopment($"{anchorApi} unavailable: {exception.GetType().Name}: {exception.Message}");
                }
            }

            if (anchor == null)
            {
                anchorApi = "ARAnchorManager.TryAddAnchorAsync";
                Result<ARAnchor> result = await manager.TryAddAnchorAsync(pose);
                if (result.status.IsSuccess())
                {
                    anchor = result.value;
                }
                else
                {
                    LogDevelopment($"{anchorApi} failed: {result.status}");
                }
            }
        }
        catch (Exception exception)
        {
            LogDevelopment($"{anchorApi} threw {exception.GetType().Name}: {exception.Message}");
        }

        if (!IsCurrentPlacement(generation) || !isActiveAndEnabled)
        {
            RemoveLocalAnchor(anchor);
            return;
        }

        if (anchor == null)
        {
            NotifyEncounterStartFailed("Local AR anchor creation failed.", generation);
            return;
        }

        localPlacementAnchor = anchor;
        LogDevelopment(
            $"Local AR anchor created via {anchorApi}. trackableId={anchor.trackableId}, pose={pose.position}");
        SpawnContent(localPlacementAnchor.transform, false, generation);
    }

    private void RemoveLocalAnchor(ARAnchor anchor)
    {
        if (anchor == null) return;

        bool removed = false;
        if (anchorManager != null && anchorManager.enabled)
        {
            try
            {
                removed = anchorManager.TryRemoveAnchor(anchor);
            }
            catch (Exception exception)
            {
                LogDevelopment($"Local AR anchor removal failed: {exception.Message}");
            }
        }

        if (!removed && anchor != null)
        {
            Destroy(anchor.gameObject);
        }
    }

    private void SpawnContent(Transform parent, bool placeInFrontOfCamera, int generation)
    {
        if (!IsCurrentPlacement(generation))
        {
            return;
        }

        if (parent == null)
        {
            NotifyEncounterStartFailed("Encounter content parent is missing.", generation);
            return;
        }

        parent.gameObject.SetActive(true);
        spawnedContent = Instantiate(encounter.ContentPrefab, parent);
        LogDevelopment($"Encounter prefab created: {spawnedContent.name}, encounter={encounter.SiteId}");
        spawnedContent.transform.localPosition = encounter.PositionOffset;
        spawnedContent.transform.localRotation = Quaternion.Euler(encounter.RotationOffset);
        spawnedContent.transform.localScale = Vector3.Scale(
            spawnedContent.transform.localScale,
            encounter.ScaleMultiplier);

        if (placeInFrontOfCamera)
        {
            PlaceContentInFrontOfCamera();
        }

        if (encounter.PlacementMode == EncounterPlacementMode.CameraRelative && encounter.LocalViewpointPlacement)
        {
            var viewpoint = spawnedContent.GetComponentInChildren<ViewpointPuzzleController>(true);
            if (viewpoint == null || viewpoint.targetViewPoint == null)
            {
                NotifyEncounterStartFailed("Puzzle target viewpoint missing.", generation);
                ClearEncounter();
                return;
            }
            Transform target = viewpoint.targetViewPoint;
            spawnedContent.transform.rotation = parent.rotation * Quaternion.Inverse(target.rotation) * spawnedContent.transform.rotation;
            spawnedContent.transform.position += parent.position - target.position;
        }

        LogSpawnedContentState();
        StartEncounterDebugLogging();

        currentLifecycle = spawnedContent.GetComponentInChildren<EncounterLifecycle>(true);
        if (currentLifecycle == null)
        {
            NotifyEncounterStartFailed(
                $"{encounter.DisplayName} prefab is missing EncounterLifecycle.", generation);
            ClearEncounter();
            return;
        }

        SubscribeLifecycle();
        Debug.Log($"[Encounter] {encounter.DisplayName} started / Type: {encounter.Type}");
        currentLifecycle.Begin();
        LogDevelopment($"EncounterLifecycle.Begin: {encounter.SiteId}");
        placementInProgress = false;
        EncounterStarted?.Invoke();
    }

    private void NotifyEncounterStartFailed(string reason, int generation)
    {
        if (!IsCurrentPlacement(generation))
        {
            return;
        }

        placementInProgress = false;
        Debug.LogError($"[Encounter] Start failed: {reason}", this);
        EncounterStartFailed?.Invoke(reason);
    }

    private bool IsCurrentPlacement(int generation) => generation == placementGeneration;

    private static void DestroyStaleAnchor(ARGeospatialAnchor anchor)
    {
        if (anchor != null)
        {
            Destroy(anchor.gameObject);
        }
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
        for (int second = 1; second <= 120 && spawnedContent != null; second++)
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
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        Debug.Log($"[EncounterDebug] ClearEncounter called. stack={Environment.StackTrace}", this);
#endif
        // Invalidate callbacks before cancelling promises. A completed promise can resume
        // alongside a scene transition or a later encounter request.
        placementGeneration++;
        placementInProgress = false;

        if (localPlacementCoroutine != null)
        {
            StopCoroutine(localPlacementCoroutine);
            localPlacementCoroutine = null;
        }
        if (localPlacementAnchor != null)
        {
            ARAnchor anchorToRemove = localPlacementAnchor;
            localPlacementAnchor = null;
            RemoveLocalAnchor(anchorToRemove);
        }

        if (geospatialPlacementCoroutine != null)
        {
            StopCoroutine(geospatialPlacementCoroutine);
            geospatialPlacementCoroutine = null;
        }

        if (terrainAnchorPromise != null && terrainAnchorPromise.State == PromiseState.Pending)
        {
            terrainAnchorPromise.Cancel();
        }

        if (rooftopAnchorPromise != null && rooftopAnchorPromise.State == PromiseState.Pending)
        {
            rooftopAnchorPromise.Cancel();
        }

        terrainAnchorPromise = null;
        rooftopAnchorPromise = null;

        if (encounterDebugCoroutine != null)
        {
            StopCoroutine(encounterDebugCoroutine);
            encounterDebugCoroutine = null;
        }

        UnsubscribeLifecycle();

        currentLifecycle = null;

        if (spawnedContent != null)
        {
            Destroy(spawnedContent);
            spawnedContent = null;
        }

        if (geospatialAnchor != null)
        {
            Destroy(geospatialAnchor.gameObject);
            geospatialAnchor = null;
        }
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
        ClearEncounter();
    }

    private void LogDevelopment(string message)
    {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        Debug.Log("[EncounterDebug] " + message, this);
#endif
    }
}
