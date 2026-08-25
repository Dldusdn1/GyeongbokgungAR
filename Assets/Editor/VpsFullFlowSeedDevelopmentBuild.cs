using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

public static class VpsFullFlowSeedDevelopmentBuild
{
    private const string ScenePath = "Assets/Scenes/Test_Scene/Test_AR_UI.unity";
    private const string OutputPath = "Builds/FieldFullFlow/GyeongbokgungAR-FullFlow-Unverified-Development.apk";
    private const string ExpectedPackageName = "com.ninestudy.GyeongbokgungAR";

    [MenuItem("Tools/VPS/Build Full Flow Seed Development APK")]
    public static void BuildFullFlowSeedDevelopmentApk()
    {
        string originalPackageName = PlayerSettings.applicationIdentifier;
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
                options = BuildOptions.Development | BuildOptions.AllowDebugging,
                extraScriptingDefines = new[] { "GYEONGBOKGUNG_FIELD_SEED_FULL_FLOW" }
            };

            BuildReport report = BuildPipeline.BuildPlayer(options);
            if (report.summary.result != BuildResult.Succeeded)
            {
                Debug.LogError($"[FIELD SEED FULL FLOW BUILD] failed={report.summary.result}, output={absoluteOutputPath}");
                return;
            }

            DateTime lastWriteTime = File.GetLastWriteTime(absoluteOutputPath);
            Debug.Log(
                $"[FIELD SEED FULL FLOW BUILD] succeeded. marker=FULL_FLOW_SEED_V1, " +
                $"path={absoluteOutputPath}, size={new FileInfo(absoluteOutputPath).Length}, " +
                $"LastWriteTime={lastWriteTime:O}, package={PlayerSettings.applicationIdentifier}");
        }
        catch (Exception exception)
        {
            Debug.LogError($"[FIELD SEED FULL FLOW BUILD] {exception.Message}");
            Debug.LogException(exception);
        }
        finally
        {
            if (PlayerSettings.applicationIdentifier != originalPackageName)
            {
                PlayerSettings.applicationIdentifier = originalPackageName;
            }
        }
    }

    private static void ValidateBuildPrerequisites()
    {
        if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.Android)
            throw new InvalidOperationException($"Android must be active. Current={EditorUserBuildSettings.activeBuildTarget}");
        if (AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath) == null)
            throw new InvalidOperationException($"Scene missing: {ScenePath}");
        if (PlayerSettings.applicationIdentifier != ExpectedPackageName)
            throw new InvalidOperationException($"Package name changed: {PlayerSettings.applicationIdentifier}");
    }

}
