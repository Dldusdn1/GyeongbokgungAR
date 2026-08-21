using UnityEngine;
#if UNITY_ANDROID
using UnityEngine.Android;
#endif

public class PermissionManager : MonoBehaviour
{
    public UIButtonManager uiButtonManager;

    public void RequestPermissions()
    {
#if UNITY_ANDROID
        bool cameraGranted = Permission.HasUserAuthorizedPermission(Permission.Camera);
        bool locationGranted = Permission.HasUserAuthorizedPermission(Permission.FineLocation);

        if (cameraGranted && locationGranted)
        {
            uiButtonManager.OpenLoginPanel();
            return;
        }

        var callbacks = new PermissionCallbacks();

        callbacks.PermissionGranted += OnPermissionResult;
        callbacks.PermissionDenied += OnPermissionResult;
        callbacks.PermissionDeniedAndDontAskAgain += OnPermissionResult;

        string[] permissions =
        {
            Permission.Camera,
            Permission.FineLocation
        };

        Permission.RequestUserPermissions(permissions, callbacks);
#else
        // 에디터에서는 테스트용으로 바로 다음 패널로 이동
        uiButtonManager.OpenLoginPanel();
#endif
    }

    private void OnPermissionResult(string permissionName)
    {
#if UNITY_ANDROID
        bool cameraGranted = Permission.HasUserAuthorizedPermission(Permission.Camera);
        bool locationGranted = Permission.HasUserAuthorizedPermission(Permission.FineLocation);

        if (cameraGranted && locationGranted)
        {
            uiButtonManager.OpenLoginPanel();
        }
#endif
    }
}