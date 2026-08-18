using System;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public static class VpsPuzzleIntegrationSetup
{
    private const string ScenePath = "Assets/Scenes/VpsPuzzleIntegration.unity";
    private const string IntegrationRoot = "Assets/VpsPuzzleIntegration";
    private const string CatalogPath = IntegrationRoot + "/PlaceCatalog.asset";
    private const string EncounterFolder = IntegrationRoot + "/Encounters";

    private const string GeunPuzzlePath =
        "Assets/Prefabs/Puzzle/근정전/GeunJeongJeonPuzzle.prefab";
    private const string GeunTargetPath =
        "Assets/Prefabs/Puzzle/근정전/TargetViewPoint.prefab";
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

    private static GameObject BuildGeunjeongjeonWrapper()
    {
        const string path = EncounterFolder + "/GeunjeongjeonEncounterWrapper.prefab";
        DeleteGeneratedAsset(path);

        GameObject root = new("GeunjeongjeonEncounterWrapper");
        EncounterLifecycle lifecycle = root.AddComponent<EncounterLifecycle>();
        GeunjeongjeonIntegrationAdapter adapter =
            root.AddComponent<GeunjeongjeonIntegrationAdapter>();

        GameObject puzzle = InstantiateNestedPrefab(GeunPuzzlePath, root.transform);
        GameObject target = InstantiateNestedPrefab(GeunTargetPath, root.transform);
        PerspectivePuzzleManager manager =
            RequireComponent<PerspectivePuzzleManager>(puzzle, GeunPuzzlePath);

        SerializedObject serializedAdapter = new(adapter);
        SetReference(serializedAdapter, "lifecycle", lifecycle);
        SetReference(serializedAdapter, "puzzleManager", manager);
        SetReference(serializedAdapter, "targetViewPoint", target.transform);
        serializedAdapter.ApplyModifiedPropertiesWithoutUndo();

        return SaveWrapper(root, path);
    }

    private static GameObject BuildGyeonghoeruWrapper()
    {
        const string path = EncounterFolder + "/GyeonghoeruEncounterWrapper.prefab";
        DeleteGeneratedAsset(path);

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
        DeleteGeneratedAsset(path);

        GameObject root = new("SajeongjeonEncounterWrapper");
        EncounterLifecycle lifecycle = root.AddComponent<EncounterLifecycle>();
        SajeongjeonIntegrationAdapter adapter =
            root.AddComponent<SajeongjeonIntegrationAdapter>();

        GameObject managerObject = InstantiateNestedPrefab(SajeongManagerPath, root.transform);
        GameObject canvasObject = InstantiateNestedPrefab(SajeongCanvasPath, root.transform);
        GameObject bookObject = InstantiateNestedPrefab(SajeongBookPath, root.transform);
        bookObject.tag = "SajeongDoc";
        if (bookObject.GetComponent<Collider>() == null)
        {
            BoxCollider collider = bookObject.AddComponent<BoxCollider>();
            collider.size = new Vector3(0.46665138f, 0.3016396f, 0.022432456f);
            collider.center = new Vector3(-0.0014947355f, 0.006603226f, 0.04581306f);
        }
        SajeongjeonManager manager =
            RequireComponent<SajeongjeonManager>(managerObject, SajeongManagerPath);
        TMP_InputField inputField =
            RequireComponentInChildren<TMP_InputField>(canvasObject, SajeongCanvasPath);
        Button submitButton =
            RequireComponentInChildren<Button>(canvasObject, SajeongCanvasPath);

        SerializedObject serializedAdapter = new(adapter);
        SetReference(serializedAdapter, "lifecycle", lifecycle);
        SetReference(serializedAdapter, "puzzleManager", manager);
        SetReference(serializedAdapter, "puzzleCanvas", canvasObject);
        SetReference(serializedAdapter, "answerInputField", inputField);
        SetReference(serializedAdapter, "submitButton", submitButton);
        serializedAdapter.ApplyModifiedPropertiesWithoutUndo();

        return SaveWrapper(root, path);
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
            37.578530d,
            126.976923d,
            30f,
            50f,
            geunEncounter
        );
        ConfigurePlace(
            places.GetArrayElementAtIndex(1),
            true,
            "SAJEONGJEON",
            "Sajeongjeon",
            37.579069d,
            126.977006d,
            30f,
            50f,
            sajeongEncounter
        );
        ConfigurePlace(
            places.GetArrayElementAtIndex(2),
            true,
            "GYEONGHOERU",
            "Gyeonghoeru",
            37.579750d,
            126.975889d,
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
