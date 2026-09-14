using System;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public static class VpsPuzzleIntegrationSetup
{
    private const string ScenePath = "Assets/Scenes/Test_Scene/Test_AR_UI.unity";
    private const string IntegrationRoot = "Assets/VpsPuzzleIntegration";
    private const string CatalogPath = IntegrationRoot + "/PlaceCatalog.asset";
    private const string EncounterFolder = IntegrationRoot + "/Encounters";

    private const string GeunDumuPuzzlePath =
        "Assets/Prefabs/Puzzle/SM_GJJ_Dumu.prefab";
    private const string SajeongViewpointPuzzlePath =
        "Assets/Prefabs/Puzzle/근정전/GeunjeongjeonPuzzlePrefab.prefab";
    private const string GyeongManagerPath =
        "Assets/Prefabs/Puzzle/경회루/GyeonghoeruPuzzleManager.prefab";
    private const string GyeongCanvasPath =
        "Assets/Prefabs/Puzzle/경회루/Canvas-경회루.prefab";
    private const string SajeongManagerPath =
        "Assets/Prefabs/Puzzle/사정전/SajeongjeonManager.prefab";
    private const string SajeongCanvasPath =
        "Assets/Prefabs/Puzzle/사정전/Canvas-사정전.prefab";
    private const string SajeongBookPath =
        "Assets/Prefabs/Puzzle/사정전/Book.prefab";

    [InitializeOnLoadMethod]
    private static void ScheduleInitialBuild()
    {
        if (AssetDatabase.LoadAssetAtPath<PlaceCatalog>(CatalogPath) == null)
        {
            EditorApplication.delayCall += BuildAfterCompilation;
        }
    }

    private static void BuildAfterCompilation()
    {
        if (EditorApplication.isCompiling || EditorApplication.isUpdating)
        {
            EditorApplication.delayCall += BuildAfterCompilation;
            return;
        }

        if (AssetDatabase.LoadAssetAtPath<PlaceCatalog>(CatalogPath) == null)
        {
            Build();
        }
    }

    [MenuItem("Tools/VPS/Build Puzzle Integration Assets")]
    public static void Build()
    {
        EnsureFolder("Assets", "VpsPuzzleIntegration");
        EnsureFolder(IntegrationRoot, "Encounters");

        GameObject geunWrapper = BuildGeunjeongjeonWrapper();
        GameObject gyeongWrapper = BuildGyeonghoeruWrapper();
        GameObject sajeongWrapper = BuildSajeongjeonWrapper();

        EncounterDefinition geunEncounter = CreateEncounter(
            EncounterFolder + "/GeunjeongjeonEncounter.asset",
            "GEUNJEONGJEON",
            "Geunjeongjeon",
            geunWrapper
        );
        EncounterDefinition sajeongEncounter = CreateEncounter(
            EncounterFolder + "/SajeongjeonEncounter.asset",
            "SAJEONGJEON",
            "Sajeongjeon",
            sajeongWrapper
        );
        EncounterDefinition gyeongEncounter = CreateEncounter(
            EncounterFolder + "/GyeonghoeruEncounter.asset",
            "GYEONGHOERU",
            "Gyeonghoeru",
            gyeongWrapper
        );

        PlaceCatalog catalog = CreateCatalog(
            geunEncounter,
            sajeongEncounter,
            gyeongEncounter
        );

        WireScene(catalog);
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        Debug.Log("[VPS Integration Setup] Assets and copied scene configured successfully.");
    }

    [MenuItem("Tools/VPS/Rebuild Swapped Palace Puzzle Wrappers")]
    public static void RebuildSwappedPalacePuzzleWrappers()
    {
        EnsureFolder("Assets", "VpsPuzzleIntegration");
        EnsureFolder(IntegrationRoot, "Encounters");

        GameObject geunWrapper = BuildGeunjeongjeonWrapper();
        GameObject gyeongWrapper = BuildGyeonghoeruWrapper();
        GameObject sajeongWrapper = BuildSajeongjeonWrapper();

        UpdateEncounterContent(
            EncounterFolder + "/GeunjeongjeonEncounter.asset",
            geunWrapper,
            groundAligned: true);
        UpdateEncounterContent(
            EncounterFolder + "/GyeonghoeruEncounter.asset",
            gyeongWrapper);
        UpdateEncounterContent(
            EncounterFolder + "/SajeongjeonEncounter.asset",
            sajeongWrapper,
            groundAligned: true,
            altitudeAboveSurface: 1.5d);

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log("[VPS Integration Setup] Swapped palace puzzle wrappers rebuilt.");
    }

    [MenuItem("Tools/Navigation/Configure Compass Phase 7A")]
    public static void ConfigureCompassNavigationPhase7A()
    {
        Scene scene = SceneManager.GetSceneByPath(ScenePath);
        bool sceneWasAlreadyLoaded = scene.IsValid() && scene.isLoaded;

        if (sceneWasAlreadyLoaded && scene.isDirty)
        {
            throw new InvalidOperationException(
                "The integration scene has unsaved changes. Save or close it before configuring navigation.");
        }

        if (!sceneWasAlreadyLoaded)
        {
            scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Additive);
        }

        ConfigureCompassNavigationPhase7A(scene);
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene, ScenePath);

        if (!sceneWasAlreadyLoaded)
        {
            EditorSceneManager.CloseScene(scene, true);
        }

        Debug.Log("[Navigation Phase 7A] Runtime components configured. " +
                  "TEST/PLACEHOLDER HUD text and arrow references require Inspector wiring.");
    }

    [MenuItem("Tools/Navigation/Configure Compass Phase 7A.5 TEST Harness")]
    public static void ConfigureCompassNavigationPhase7Point5TestHarness()
    {
        Scene scene = SceneManager.GetSceneByPath(ScenePath);
        bool sceneWasAlreadyLoaded = scene.IsValid() && scene.isLoaded;

        if (sceneWasAlreadyLoaded && scene.isDirty)
        {
            throw new InvalidOperationException(
                "The integration scene has unsaved changes. Save or close it before configuring the test harness.");
        }

        if (!sceneWasAlreadyLoaded)
        {
            scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Additive);
        }

        ConfigureCompassNavigationPhase7A(scene);
        ConfigureCompassNavigationPhase7Point5TestHarness(scene);
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene, ScenePath);

        if (!sceneWasAlreadyLoaded)
        {
            EditorSceneManager.CloseScene(scene, true);
        }

        Debug.Log("[Navigation Phase 7A.5] TEST_ONLY Android compass harness configured.");
    }

    private static GameObject BuildGeunjeongjeonWrapper()
    {
        const string path = EncounterFolder + "/GeunjeongjeonEncounterWrapper.prefab";

        GameObject root = new("GeunjeongjeonEncounterWrapper");
        EncounterLifecycle lifecycle = root.AddComponent<EncounterLifecycle>();
        DumuIntegrationAdapter adapter = root.AddComponent<DumuIntegrationAdapter>();

        GameObject puzzle = InstantiateNestedPrefab(GeunDumuPuzzlePath, root.transform);
        AlignNestedPrefabToGround(puzzle, root.transform);
        DumuManager manager = RequireComponent<DumuManager>(puzzle, GeunDumuPuzzlePath);

        SerializedObject serializedAdapter = new(adapter);
        SetReference(serializedAdapter, "lifecycle", lifecycle);
        SetReference(serializedAdapter, "puzzleManager", manager);
        serializedAdapter.ApplyModifiedPropertiesWithoutUndo();

        return SaveWrapper(root, path);
    }

    private static GameObject BuildGyeonghoeruWrapper()
    {
        const string path = EncounterFolder + "/GyeonghoeruEncounterWrapper.prefab";

        GameObject root = new("GyeonghoeruEncounterWrapper");
        EncounterLifecycle lifecycle = root.AddComponent<EncounterLifecycle>();
        GyeonghoeruIntegrationAdapter adapter =
            root.AddComponent<GyeonghoeruIntegrationAdapter>();

        GameObject managerObject = InstantiateNestedPrefab(GyeongManagerPath, root.transform);
        GameObject canvasObject = InstantiateNestedPrefab(GyeongCanvasPath, root.transform);
        GyeonghoeruPuzzleManager manager =
            RequireComponent<GyeonghoeruPuzzleManager>(managerObject, GyeongManagerPath);
        Slider slider = RequireComponentInChildren<Slider>(canvasObject, GyeongCanvasPath);

        SerializedObject serializedAdapter = new(adapter);
        SetReference(serializedAdapter, "lifecycle", lifecycle);
        SetReference(serializedAdapter, "puzzleManager", manager);
        SetReference(serializedAdapter, "progressGauge", slider);
        SetReference(serializedAdapter, "puzzleCanvas", canvasObject);
        serializedAdapter.ApplyModifiedPropertiesWithoutUndo();

        return SaveWrapper(root, path);
    }

    private static GameObject BuildSajeongjeonWrapper()
    {
        const string path = EncounterFolder + "/SajeongjeonEncounterWrapper.prefab";

        GameObject root = new("SajeongjeonEncounterWrapper");
        EncounterLifecycle lifecycle = root.AddComponent<EncounterLifecycle>();
        SajeongjeonViewpointIntegrationAdapter adapter =
            root.AddComponent<SajeongjeonViewpointIntegrationAdapter>();

        GameObject puzzle = InstantiateNestedPrefab(SajeongViewpointPuzzlePath, root.transform);
        AlignNestedPrefabToGround(puzzle, root.transform);
        ViewpointPuzzleController manager = RequireComponent<ViewpointPuzzleController>(
            puzzle,
            SajeongViewpointPuzzlePath);

        // Keep the target viewpoint at the anchor height (Terrain offset: 1.5m).
        // Ground-aligning the artwork would raise this viewpoint by about 7m.
        Vector3 viewpointPosition = root.transform.InverseTransformPoint(manager.targetViewPoint.position);
        puzzle.transform.localPosition -= Vector3.up * viewpointPosition.y;

        SerializedObject serializedAdapter = new(adapter);
        SetReference(serializedAdapter, "lifecycle", lifecycle);
        SetReference(serializedAdapter, "puzzleManager", manager);
        serializedAdapter.ApplyModifiedPropertiesWithoutUndo();

        return SaveWrapper(root, path);
    }

    private static void UpdateEncounterContent(
        string path,
        GameObject wrapperPrefab,
        bool groundAligned = false,
        double altitudeAboveSurface = 0d)
    {
        EncounterDefinition definition = AssetDatabase.LoadAssetAtPath<EncounterDefinition>(path);
        if (definition == null)
        {
            throw new InvalidOperationException($"Missing encounter definition: {path}");
        }

        SerializedObject serializedDefinition = new(definition);
        SetReference(serializedDefinition, "contentPrefab", wrapperPrefab);
        if (groundAligned)
        {
            serializedDefinition.FindProperty("positionOffset").vector3Value = Vector3.zero;
            serializedDefinition.FindProperty("altitudeAboveSurface").doubleValue =
                altitudeAboveSurface;
        }
        serializedDefinition.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(definition);
    }

    private static void AlignNestedPrefabToGround(GameObject puzzle, Transform wrapperRoot)
    {
        Renderer[] renderers = puzzle.GetComponentsInChildren<Renderer>(true);
        if (renderers.Length == 0)
        {
            throw new InvalidOperationException(
                $"Puzzle prefab has no renderer to align: {puzzle.name}");
        }

        Bounds combinedBounds = renderers[0].bounds;
        for (int i = 1; i < renderers.Length; i++)
        {
            combinedBounds.Encapsulate(renderers[i].bounds);
        }

        Vector3 boundsCenter = wrapperRoot.InverseTransformPoint(combinedBounds.center);
        Vector3 boundsBottom = wrapperRoot.InverseTransformPoint(
            new Vector3(combinedBounds.center.x, combinedBounds.min.y, combinedBounds.center.z));

        puzzle.transform.localPosition += new Vector3(
            -boundsCenter.x,
            -boundsBottom.y,
            -boundsCenter.z);
    }

    private static GameObject SaveWrapper(GameObject root, string path)
    {
        GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, path);
        UnityEngine.Object.DestroyImmediate(root);

        if (prefab == null)
        {
            throw new InvalidOperationException($"Could not save wrapper prefab: {path}");
        }

        return prefab;
    }

    private static EncounterDefinition CreateEncounter(
        string path,
        string siteId,
        string displayName,
        GameObject wrapperPrefab)
    {
        DeleteGeneratedAsset(path);
        EncounterDefinition definition = ScriptableObject.CreateInstance<EncounterDefinition>();
        AssetDatabase.CreateAsset(definition, path);

        SerializedObject serializedDefinition = new(definition);
        serializedDefinition.FindProperty("siteId").stringValue = siteId;
        serializedDefinition.FindProperty("displayName").stringValue = displayName;
        serializedDefinition.FindProperty("encounterType").enumValueIndex = 0;
        serializedDefinition.FindProperty("contentPrefab").objectReferenceValue = wrapperPrefab;
        serializedDefinition.FindProperty("positionOffset").vector3Value = Vector3.zero;
        serializedDefinition.FindProperty("rotationOffset").vector3Value = Vector3.zero;
        serializedDefinition.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(definition);
        return definition;
    }

    private static PlaceCatalog CreateCatalog(
        EncounterDefinition geunEncounter,
        EncounterDefinition sajeongEncounter,
        EncounterDefinition gyeongEncounter)
    {
        DeleteGeneratedAsset(CatalogPath);
        PlaceCatalog catalog = ScriptableObject.CreateInstance<PlaceCatalog>();
        AssetDatabase.CreateAsset(catalog, CatalogPath);

        SerializedObject serializedCatalog = new(catalog);
        SerializedProperty places = serializedCatalog.FindProperty("places");
        places.arraySize = 3;

        ConfigurePlace(
            places.GetArrayElementAtIndex(0),
            true,
            "GEUNJEONGJEON",
            "Geunjeongjeon",
            37.578556d,
            126.977333d,
            30f,
            50f,
            geunEncounter
        );
        ConfigurePlace(
            places.GetArrayElementAtIndex(1),
            true,
            "SAJEONGJEON",
            "Sajeongjeon",
            37.579143d,
            126.977055d,
            30f,
            50f,
            sajeongEncounter
        );
        ConfigurePlace(
            places.GetArrayElementAtIndex(2),
            true,
            "GYEONGHOERU",
            "Gyeonghoeru",
            37.579709d,
            126.975990d,
            30f,
            50f,
            gyeongEncounter
        );

        serializedCatalog.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(catalog);
        return catalog;
    }

    private static void ConfigurePlace(
        SerializedProperty place,
        bool locationEnabled,
        string placeId,
        string displayName,
        double latitude,
        double longitude,
        float enterRadius,
        float exitRadius,
        EncounterDefinition encounter)
    {
        place.FindPropertyRelative("locationEnabled").boolValue = locationEnabled;
        place.FindPropertyRelative("placeId").stringValue = placeId;
        place.FindPropertyRelative("displayName").stringValue = displayName;
        place.FindPropertyRelative("latitude").doubleValue = latitude;
        place.FindPropertyRelative("longitude").doubleValue = longitude;
        place.FindPropertyRelative("enterRadiusMeters").floatValue = enterRadius;
        place.FindPropertyRelative("exitRadiusMeters").floatValue = exitRadius;
        place.FindPropertyRelative("encounter").objectReferenceValue = encounter;
    }

    private static void WireScene(PlaceCatalog catalog)
    {
        Scene scene = SceneManager.GetSceneByPath(ScenePath);
        bool sceneWasAlreadyLoaded = scene.IsValid() && scene.isLoaded;

        if (sceneWasAlreadyLoaded && scene.isDirty)
        {
            throw new InvalidOperationException(
                "The copied integration scene has unsaved changes. " +
                "Save or close it before running the setup tool."
            );
        }

        if (!sceneWasAlreadyLoaded)
        {
            scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Additive);
        }

        GameObject vpsRoot = FindSceneObject(scene, "VpsTest");
        GameObject puzzleRootObject = FindSceneObject(scene, "PuzzleRoot");
        GameObject scanButtonObject = FindSceneObject(scene, "ScanButton");
        GameObject statusTextObject = FindSceneObject(scene, "StatusText");
        GameObject placeDetectorObject = FindSceneObject(scene, "PlaceDetector");

        EncounterController encounterController =
            RequireComponent<EncounterController>(vpsRoot, ScenePath);
        ArCoreVpsLocalizer localizer =
            RequireComponent<ArCoreVpsLocalizer>(vpsRoot, ScenePath);
        Button scanButton = RequireComponent<Button>(scanButtonObject, ScenePath);
        TMP_Text statusText = RequireComponent<TMP_Text>(statusTextObject, ScenePath);

        ExplorationFlowController legacyFlow =
            vpsRoot.GetComponent<ExplorationFlowController>();
        if (legacyFlow != null)
        {
            UnityEngine.Object.DestroyImmediate(legacyFlow);
        }

        PlaceDetector legacyPlaceDetector = placeDetectorObject.GetComponent<PlaceDetector>();
        if (legacyPlaceDetector != null)
        {
            legacyPlaceDetector.enabled = false;
        }

        RemoveIfPresent<PuzzleIntegrationFlow>(vpsRoot);
        RemoveIfPresent<PlaceCatalogLocationSelector>(vpsRoot);
        RemoveIfPresent<PuzzleIntegrationProgress>(vpsRoot);

        PuzzleIntegrationProgress progress =
            vpsRoot.AddComponent<PuzzleIntegrationProgress>();
        PlaceCatalogLocationSelector selector =
            vpsRoot.AddComponent<PlaceCatalogLocationSelector>();
        PuzzleIntegrationFlow flow =
            vpsRoot.AddComponent<PuzzleIntegrationFlow>();

        SerializedObject serializedSelector = new(selector);
        SetReference(serializedSelector, "catalog", catalog);
        SetReference(serializedSelector, "progress", progress);
        serializedSelector.ApplyModifiedPropertiesWithoutUndo();

        SerializedObject serializedFlow = new(flow);
        SetReference(serializedFlow, "catalog", catalog);
        SetReference(serializedFlow, "locationSelector", selector);
        SetReference(serializedFlow, "vpsProvider", localizer);
        SetReference(serializedFlow, "encounterController", encounterController);
        SetReference(serializedFlow, "progress", progress);
        SetReference(serializedFlow, "puzzleRoot", puzzleRootObject.transform);
        SetReference(serializedFlow, "scanButton", scanButton);
        SetReference(serializedFlow, "statusText", statusText);
        serializedFlow.ApplyModifiedPropertiesWithoutUndo();

        SerializedObject serializedLocalizer = new(localizer);
        SerializedProperty debugLocalization =
            serializedLocalizer.FindProperty("forceDebugLocalization");
        if (debugLocalization != null)
        {
            debugLocalization.boolValue = false;
            serializedLocalizer.ApplyModifiedPropertiesWithoutUndo();
        }

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene, ScenePath);

        if (!sceneWasAlreadyLoaded)
        {
            EditorSceneManager.CloseScene(scene, true);
        }
    }

    private static void ConfigureCompassNavigationPhase7A(Scene scene)
    {
        GameObject vpsRoot = FindSceneObject(scene, "VpsTest");
        GameObject canvasObject = FindSceneObject(scene, "Canvas");
        PlaceCatalog catalog = AssetDatabase.LoadAssetAtPath<PlaceCatalog>(CatalogPath);

        DeviceHeadingProvider headingProvider =
            GetOrAddComponent<DeviceHeadingProvider>(vpsRoot);
        NavigationManager navigationManager =
            GetOrAddComponent<NavigationManager>(vpsRoot);
        NavigationModeCoordinator coordinator =
            GetOrAddComponent<NavigationModeCoordinator>(vpsRoot);

        Transform presentationTransform = canvasObject.transform.Find(
            "NavigationPresentation_TEST_PLACEHOLDER");
        GameObject presentationRoot;

        if (presentationTransform == null)
        {
            presentationRoot = new GameObject(
                "NavigationPresentation_TEST_PLACEHOLDER",
                typeof(RectTransform));
            presentationRoot.transform.SetParent(canvasObject.transform, false);
            presentationRoot.SetActive(false);
        }
        else
        {
            presentationRoot = presentationTransform.gameObject;
        }

        NavigationHudPresenter hud =
            GetOrAddComponent<NavigationHudPresenter>(presentationRoot);

        SerializedObject serializedNavigationManager = new(navigationManager);
        SetReference(serializedNavigationManager, "placeCatalog", catalog);
        SetReference(serializedNavigationManager, "headingProvider", headingProvider);
        serializedNavigationManager.ApplyModifiedPropertiesWithoutUndo();

        SerializedObject serializedCoordinator = new(coordinator);
        SetReference(serializedCoordinator, "navigationManager", navigationManager);
        SetReference(serializedCoordinator, "navigationPresentationRoot", presentationRoot);
        serializedCoordinator.ApplyModifiedPropertiesWithoutUndo();

        SerializedObject serializedHud = new(hud);
        SetReference(serializedHud, "navigationManager", navigationManager);
        SetReference(serializedHud, "coordinator", coordinator);
        serializedHud.ApplyModifiedPropertiesWithoutUndo();
    }

    private static void ConfigureCompassNavigationPhase7Point5TestHarness(Scene scene)
    {
        GameObject vpsRoot = FindSceneObject(scene, "VpsTest");
        GameObject canvasObject = FindSceneObject(scene, "Canvas");
        NavigationManager navigationManager =
            RequireComponent<NavigationManager>(vpsRoot, ScenePath);
        NavigationModeCoordinator coordinator =
            RequireComponent<NavigationModeCoordinator>(vpsRoot, ScenePath);

        GameObject safeAreaRoot = FindOrCreateUiObject(
            canvasObject.transform,
            "NavigationTestSafeArea_TEST_ONLY");
        RectTransform safeAreaRect = RequireComponent<RectTransform>(safeAreaRoot, ScenePath);
        safeAreaRect.anchorMin = Vector2.zero;
        safeAreaRect.anchorMax = Vector2.one;
        safeAreaRect.offsetMin = Vector2.zero;
        safeAreaRect.offsetMax = Vector2.zero;
        GetOrAddComponent<NavigationTestSafeAreaFitter_TEST_ONLY>(safeAreaRoot);

        Transform legacyRoot = canvasObject.transform.Find(
            "NavigationDeviceTestHarness_TEST_ONLY");
        GameObject root = legacyRoot != null
            ? legacyRoot.gameObject
            : FindOrCreateUiObject(
                safeAreaRoot.transform,
                "NavigationDeviceTestHarness_TEST_ONLY");
        root.transform.SetParent(safeAreaRoot.transform, false);

        // Phase 7A.5 originally kept the arrow inside the panel. Move that
        // existing object before resolving it so rerunning this setup does not
        // leave a duplicate indicator behind.
        Transform existingArrow = root.transform.Find("Arrow_TEST_ONLY");
        if (existingArrow != null)
        {
            existingArrow.SetParent(safeAreaRoot.transform, false);
        }

        RectTransform rootRect = RequireComponent<RectTransform>(root, ScenePath);
        rootRect.anchorMin = new Vector2(0f, 1f);
        rootRect.anchorMax = new Vector2(0f, 1f);
        rootRect.pivot = new Vector2(0f, 1f);
        rootRect.anchoredPosition = Vector2.zero;
        rootRect.sizeDelta = new Vector2(620f, 1280f);

        Image background = GetOrAddComponent<Image>(root);
        background.color = new Color(0.015f, 0.025f, 0.05f, 0.78f);

        NavigationDeviceTestHarness harness =
            GetOrAddComponent<NavigationDeviceTestHarness>(root);
        NavigationArrowPresenter arrowPresenter =
            GetOrAddComponent<NavigationArrowPresenter>(root);

        GameObject diagnosticsViewport = FindOrCreateUiObject(
            root.transform,
            "DiagnosticsViewport_TEST_ONLY");
        RectTransform diagnosticsViewportRect =
            RequireComponent<RectTransform>(diagnosticsViewport, ScenePath);
        SetTopLeftLayout(
            diagnosticsViewportRect,
            new Vector2(20f, -22f),
            new Vector2(580f, 880f));
        Image diagnosticsViewportImage = GetOrAddComponent<Image>(diagnosticsViewport);
        diagnosticsViewportImage.color = new Color(0f, 0f, 0f, 0.08f);
        Mask diagnosticsMask = GetOrAddComponent<Mask>(diagnosticsViewport);
        diagnosticsMask.showMaskGraphic = false;
        ScrollRect diagnosticsScroll = GetOrAddComponent<ScrollRect>(diagnosticsViewport);
        diagnosticsScroll.horizontal = false;
        diagnosticsScroll.vertical = true;
        diagnosticsScroll.movementType = ScrollRect.MovementType.Clamped;
        diagnosticsScroll.scrollSensitivity = 36f;

        Transform existingDiagnostics = root.transform.Find("DiagnosticsText_TEST_ONLY");
        if (existingDiagnostics != null)
        {
            existingDiagnostics.SetParent(diagnosticsViewport.transform, false);
        }

        TMP_Text diagnostics = CreateOrUpdateTestText(
            diagnosticsViewport.transform,
            "DiagnosticsText_TEST_ONLY",
            Vector2.zero,
            new Vector2(560f, 880f),
            24f,
            TextAlignmentOptions.TopLeft,
            "TEST ONLY COMPASS NAVIGATION");
        diagnostics.rectTransform.anchorMin = new Vector2(0f, 1f);
        diagnostics.rectTransform.anchorMax = new Vector2(1f, 1f);
        diagnostics.rectTransform.pivot = new Vector2(0.5f, 1f);
        diagnostics.rectTransform.anchoredPosition = Vector2.zero;
        diagnostics.rectTransform.sizeDelta = new Vector2(-12f, 0f);
        diagnostics.lineSpacing = 6f;
        ContentSizeFitter diagnosticsSizeFitter =
            GetOrAddComponent<ContentSizeFitter>(diagnostics.gameObject);
        diagnosticsSizeFitter.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
        diagnosticsSizeFitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
        diagnosticsScroll.viewport = diagnosticsViewportRect;
        diagnosticsScroll.content = diagnostics.rectTransform;

        TMP_Text status = CreateOrUpdateTestText(
            root.transform,
            "StatusText_TEST_ONLY",
            new Vector2(20f, -922f),
            new Vector2(560f, 76f),
            28f,
            TextAlignmentOptions.MidlineLeft,
            "TEST: GPS 신호를 확인 중입니다.");
        SetTopLeftLayout(status.rectTransform, new Vector2(20f, -922f), new Vector2(580f, 76f));

        TMP_Text arrow = CreateOrUpdateTestText(
            safeAreaRoot.transform,
            "Arrow_TEST_ONLY",
            Vector2.zero,
            new Vector2(160f, 160f),
            128f,
            TextAlignmentOptions.Center,
            "↑");
        SetTopRightLayout(arrow.rectTransform, new Vector2(-28f, -24f), new Vector2(160f, 160f));
        arrow.color = Color.yellow;

        Button saveButton = CreateOrUpdateTestButton(
            root.transform,
            "SaveCurrentPositionButton_TEST_ONLY",
            "Save Current Position as TEST Destination",
            new Vector2(20f, -1010f),
            new Vector2(580f, 68f));
        SetTopLeftLayout(saveButton.GetComponent<RectTransform>(), new Vector2(20f, -1010f), new Vector2(580f, 68f));
        Button startButton = CreateOrUpdateTestButton(
            root.transform,
            "StartNavigationButton_TEST_ONLY",
            "Start Navigation to Saved Destination",
            new Vector2(20f, -1088f),
            new Vector2(580f, 68f));
        SetTopLeftLayout(startButton.GetComponent<RectTransform>(), new Vector2(20f, -1088f), new Vector2(580f, 68f));
        Button cancelButton = CreateOrUpdateTestButton(
            root.transform,
            "CancelNavigationButton_TEST_ONLY",
            "Cancel Navigation",
            new Vector2(20f, -1166f),
            new Vector2(580f, 68f));
        SetTopLeftLayout(cancelButton.GetComponent<RectTransform>(), new Vector2(20f, -1166f), new Vector2(580f, 68f));

        SerializedObject serializedHarness = new(harness);
        SetReference(serializedHarness, "navigationManager", navigationManager);
        SetReference(serializedHarness, "coordinator", coordinator);
        SetReference(serializedHarness, "diagnosticsText", diagnostics);
        SetReference(serializedHarness, "statusText", status);
        SetReference(serializedHarness, "saveCurrentPositionButton", saveButton);
        SetReference(serializedHarness, "startNavigationButton", startButton);
        SetReference(serializedHarness, "cancelNavigationButton", cancelButton);
        serializedHarness.ApplyModifiedPropertiesWithoutUndo();

        SerializedObject serializedArrowPresenter = new(arrowPresenter);
        SetReference(serializedArrowPresenter, "navigationManager", navigationManager);
        SetReference(serializedArrowPresenter, "arrowIndicator", arrow.rectTransform);
        serializedArrowPresenter.ApplyModifiedPropertiesWithoutUndo();
    }

    private static void SetTopLeftLayout(
        RectTransform rect,
        Vector2 anchoredPosition,
        Vector2 size)
    {
        rect.anchorMin = new Vector2(0f, 1f);
        rect.anchorMax = new Vector2(0f, 1f);
        rect.pivot = new Vector2(0f, 1f);
        rect.anchoredPosition = anchoredPosition;
        rect.sizeDelta = size;
    }

    private static void SetTopRightLayout(
        RectTransform rect,
        Vector2 topRightMargin,
        Vector2 size)
    {
        rect.anchorMin = new Vector2(1f, 1f);
        rect.anchorMax = new Vector2(1f, 1f);
        // Keep the arrow's geometric centre fixed while NavigationArrowPresenter
        // rotates it. The previous top-right pivot made the glyph orbit around
        // the screen corner instead of rotating in place.
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = new Vector2(
            topRightMargin.x - (size.x * 0.5f),
            topRightMargin.y - (size.y * 0.5f));
        rect.sizeDelta = size;
    }

    private static GameObject FindOrCreateUiObject(Transform parent, string name)
    {
        Transform existing = parent.Find(name);
        if (existing != null)
        {
            return existing.gameObject;
        }

        GameObject gameObject = new(name, typeof(RectTransform));
        gameObject.transform.SetParent(parent, false);
        return gameObject;
    }

    private static TMP_Text CreateOrUpdateTestText(
        Transform parent,
        string name,
        Vector2 anchoredPosition,
        Vector2 size,
        float fontSize,
        TextAlignmentOptions alignment,
        string text)
    {
        GameObject gameObject = FindOrCreateUiObject(parent, name);
        RectTransform rect = RequireComponent<RectTransform>(gameObject, ScenePath);
        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = anchoredPosition;
        rect.sizeDelta = size;

        TextMeshProUGUI tmp = GetOrAddComponent<TextMeshProUGUI>(gameObject);
        tmp.font = TMP_Settings.defaultFontAsset;
        tmp.fontSize = fontSize;
        tmp.alignment = alignment;
        tmp.enableWordWrapping = true;
        tmp.color = Color.white;
        tmp.text = text;
        return tmp;
    }

    private static Button CreateOrUpdateTestButton(
        Transform parent,
        string name,
        string label,
        Vector2 anchoredPosition,
        Vector2 size)
    {
        GameObject gameObject = FindOrCreateUiObject(parent, name);
        RectTransform rect = RequireComponent<RectTransform>(gameObject, ScenePath);
        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = anchoredPosition;
        rect.sizeDelta = size;

        Image image = GetOrAddComponent<Image>(gameObject);
        image.sprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");
        image.type = Image.Type.Sliced;
        image.color = new Color(0.18f, 0.42f, 0.7f, 0.95f);
        Button button = GetOrAddComponent<Button>(gameObject);
        button.targetGraphic = image;

        TMP_Text buttonText = CreateOrUpdateTestText(
            gameObject.transform,
            "Text_TMP_TEST_ONLY",
            Vector2.zero,
            size - new Vector2(12f, 4f),
            24f,
            TextAlignmentOptions.Center,
            label);
        buttonText.raycastTarget = false;
        return button;
    }

    private static GameObject InstantiateNestedPrefab(string path, Transform parent)
    {
        GameObject asset = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        if (asset == null)
        {
            throw new InvalidOperationException($"Missing required prefab: {path}");
        }

        GameObject instance = (GameObject)PrefabUtility.InstantiatePrefab(asset, parent);
        if (instance == null)
        {
            throw new InvalidOperationException($"Could not instantiate prefab: {path}");
        }

        return instance;
    }

    private static GameObject FindSceneObject(Scene scene, string name)
    {
        foreach (GameObject root in scene.GetRootGameObjects())
        {
            Transform match = FindChildRecursive(root.transform, name);
            if (match != null)
            {
                return match.gameObject;
            }
        }

        throw new InvalidOperationException($"Scene object '{name}' was not found in {ScenePath}.");
    }

    private static Transform FindChildRecursive(Transform current, string name)
    {
        if (current.name == name)
        {
            return current;
        }

        foreach (Transform child in current)
        {
            Transform match = FindChildRecursive(child, name);
            if (match != null)
            {
                return match;
            }
        }

        return null;
    }

    private static T RequireComponent<T>(GameObject gameObject, string context)
        where T : Component
    {
        T component = gameObject.GetComponent<T>();
        if (component == null)
        {
            throw new InvalidOperationException(
                $"{typeof(T).Name} was not found on '{gameObject.name}' ({context})."
            );
        }

        return component;
    }

    private static T GetOrAddComponent<T>(GameObject gameObject) where T : Component
    {
        T component = gameObject.GetComponent<T>();
        return component != null ? component : gameObject.AddComponent<T>();
    }

    private static T RequireComponentInChildren<T>(GameObject gameObject, string context)
        where T : Component
    {
        T component = gameObject.GetComponentInChildren<T>(true);
        if (component == null)
        {
            throw new InvalidOperationException(
                $"{typeof(T).Name} was not found under '{gameObject.name}' ({context})."
            );
        }

        return component;
    }

    private static void SetReference(
        SerializedObject serializedObject,
        string propertyName,
        UnityEngine.Object value)
    {
        SerializedProperty property = serializedObject.FindProperty(propertyName);
        if (property == null)
        {
            throw new InvalidOperationException(
                $"Serialized property '{propertyName}' was not found on " +
                serializedObject.targetObject.GetType().Name
            );
        }

        property.objectReferenceValue = value;
    }

    private static void RemoveIfPresent<T>(GameObject gameObject) where T : Component
    {
        T component = gameObject.GetComponent<T>();
        if (component != null)
        {
            UnityEngine.Object.DestroyImmediate(component);
        }
    }

    private static void EnsureFolder(string parent, string child)
    {
        string path = parent + "/" + child;
        if (!AssetDatabase.IsValidFolder(path))
        {
            AssetDatabase.CreateFolder(parent, child);
        }
    }

    private static void DeleteGeneratedAsset(string path)
    {
        if (AssetDatabase.LoadMainAssetAtPath(path) != null)
        {
            AssetDatabase.DeleteAsset(path);
        }
    }
}
