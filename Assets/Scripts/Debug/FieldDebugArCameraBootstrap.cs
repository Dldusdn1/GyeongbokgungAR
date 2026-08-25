using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.XR.ARFoundation;

/// <summary>
/// Supplies the AR camera feed for the standalone FieldDebug scene without
/// changing its existing UI canvas. The Overlay canvas therefore stays above
/// the device camera image.
/// </summary>
public static class FieldDebugArCameraBootstrap
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void CreateCameraFeedForFieldDebug()
    {
        if (SceneManager.GetActiveScene().name != "FieldDebug" ||
            Object.FindFirstObjectByType<ARCameraManager>() != null)
        {
            return;
        }

        new GameObject("FieldDebug AR Session", typeof(ARSession), typeof(ARInputManager));

        var cameraObject = new GameObject(
            "FieldDebug AR Camera",
            typeof(Camera),
            typeof(AudioListener),
            typeof(ARCameraManager),
            typeof(ARCameraBackground));
        cameraObject.tag = "MainCamera";

        Camera camera = cameraObject.GetComponent<Camera>();
        camera.clearFlags = CameraClearFlags.SolidColor;
        camera.backgroundColor = Color.black;
        camera.nearClipPlane = 0.1f;
        camera.farClipPlane = 20f;
    }
}
