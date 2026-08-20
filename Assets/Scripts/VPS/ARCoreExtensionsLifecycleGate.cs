using Google.XR.ARCoreExtensions;
using UnityEngine;

[DefaultExecutionOrder(-10000)]
public sealed class ARCoreExtensionsLifecycleGate : MonoBehaviour
{
    [SerializeField] private ARCoreExtensions arCoreExtensions;

    private void Awake()
    {
        arCoreExtensions ??= GetComponent<ARCoreExtensions>();

#if UNITY_EDITOR
        SetExtensionsEnabled(false);
        Debug.Log(
            "[VPS] Real ARCore VPS is unavailable in Editor simulation; use mock or Android device testing.",
            this
        );
#else
        SetExtensionsEnabled(true);
#endif
    }

    private void Update()
    {
#if UNITY_EDITOR
        SetExtensionsEnabled(false);
#endif
    }

    private void SetExtensionsEnabled(bool enabled)
    {
        if (arCoreExtensions != null && arCoreExtensions.enabled != enabled)
        {
            arCoreExtensions.enabled = enabled;
        }
    }
}
