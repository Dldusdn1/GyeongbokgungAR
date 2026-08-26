using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.XR.ARFoundation;
using Google.XR.ARCoreExtensions;
using Unity.XR.CoreUtils;

public static class VpsCalibrationDevelopmentBuild
{
    private const string ScenePath = "Assets/Scenes/VpsPuzzleIntegration.unity";
    private const string OutputPath = "Builds/Calibration/GyeongbokgungCalibration-Development.apk";

    [MenuItem("Tools/VPS/Build Calibration Development APK")]
    public static void BuildCalibrationDevelopmentApk()
    {
        try
        {
            ValidateBuildPrerequisites();

            string absoluteOutputPath = Path.GetFullPath(OutputPath);
            Directory.CreateDirectory(Path.GetDirectoryName(absoluteOutputPath));

            BuildPlayerOptions options = new BuildPlayerOptions
            {
                scenes = new[] { ScenePath },
                locationPathName = absoluteOutputPath,
                target = BuildTarget.Android,
                options = BuildOptions.Development | BuildOptions.AllowDebugging
            };

            BuildReport report = BuildPipeline.BuildPlayer(options);
            BuildSummary summary = report.summary;
            if (summary.result != BuildResult.Succeeded)
            {
                string failure = $"Calibration Development APK build failed: {summary.result}. " +
                                 $"Output: {absoluteOutputPath}";
                Debug.LogError("[VPS Calibration Build] " + failure);
                EditorUtility.DisplayDialog("Calibration APK", failure, "확인");
                return;
            }

            DateTime lastWriteTime = File.GetLastWriteTime(absoluteOutputPath);
            string success = $"Calibration Development APK build succeeded.\n" +
                             $"Path: {absoluteOutputPath}\n" +
                             $"LastWriteTime: {lastWriteTime:O}";
            Debug.Log("[VPS Calibration Build] " + success);
            EditorUtility.DisplayDialog("Calibration APK", success, "확인");
        }
        catch (Exception exception)
        {
            string failure = "Calibration Development APK prerequisites failed: " + exception.Message;
            Debug.LogError("[VPS Calibration Build] " + failure);
            Debug.LogException(exception);
            EditorUtility.DisplayDialog("Calibration APK", failure, "확인");
        }
    }

    private static void ValidateBuildPrerequisites()
    {
        if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.Android)
        {
            throw new InvalidOperationException(
                $"Android must already be the active Build Target. Current target: {EditorUserBuildSettings.activeBuildTarget}.");
        }

        if (AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath) == null)
        {
            throw new InvalidOperationException($"Calibration scene was not found: {ScenePath}");
        }

        if (typeof(VpsPuzzleCalibrationController) == null)
        {
            throw new InvalidOperationException("VpsPuzzleCalibrationController type is unavailable.");
        }

        Scene scene = SceneManager.GetSceneByPath(ScenePath);
        bool sceneWasLoaded = scene.IsValid() && scene.isLoaded;
        if (!sceneWasLoaded)
        {
            scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Additive);
        }

        try
        {
            if (!HasComponent<ARSession>(scene))
                throw new InvalidOperationException("AR Session is missing from VpsPuzzleIntegration.");
            if (!HasComponent<XROrigin>(scene))
                throw new InvalidOperationException("XR Origin is missing from VpsPuzzleIntegration.");
            if (!HasMainCamera(scene))
                throw new InvalidOperationException("Main Camera is missing from VpsPuzzleIntegration.");
            if (!HasComponent<AREarthManager>(scene))
                throw new InvalidOperationException("AREarthManager is missing from VpsPuzzleIntegration.");
        }
        finally
        {
            if (!sceneWasLoaded)
            {
                EditorSceneManager.CloseScene(scene, true);
            }
        }
    }

    private static bool HasComponent<T>(Scene scene) where T : Component
    {
        foreach (GameObject root in scene.GetRootGameObjects())
        {
            if (root.GetComponentInChildren<T>(true) != null) return true;
        }

        return false;
    }

    private static bool HasMainCamera(Scene scene)
    {
        foreach (GameObject root in scene.GetRootGameObjects())
        {
            foreach (Camera camera in root.GetComponentsInChildren<Camera>(true))
            {
                if (camera.CompareTag("MainCamera") || camera.gameObject.name == "Main Camera") return true;
            }
        }

        return false;
    }
}
