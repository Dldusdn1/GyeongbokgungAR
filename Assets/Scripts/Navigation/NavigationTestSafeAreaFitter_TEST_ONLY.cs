using UnityEngine;

// TEST_ONLY presentation helper. It keeps the device navigation harness inside
// the operating system safe area without owning any navigation state.
[ExecuteAlways]
public sealed class NavigationTestSafeAreaFitter_TEST_ONLY : MonoBehaviour
{
    [SerializeField] private Vector2 paddingPixels = new(28f, 28f);

    private Rect lastSafeArea;
    private Vector2Int lastScreenSize;

    private void OnEnable() => ApplySafeArea();

    private void Update()
    {
        Rect safeArea = Screen.safeArea;
        Vector2Int screenSize = new(Screen.width, Screen.height);

        if (safeArea != lastSafeArea || screenSize != lastScreenSize)
        {
            ApplySafeArea();
        }
    }

    private void ApplySafeArea()
    {
        RectTransform rectTransform = transform as RectTransform;

        if (rectTransform == null || Screen.width <= 0 || Screen.height <= 0)
        {
            return;
        }

        Rect safeArea = Screen.safeArea;
        rectTransform.anchorMin = new Vector2(
            safeArea.xMin / Screen.width,
            safeArea.yMin / Screen.height);
        rectTransform.anchorMax = new Vector2(
            safeArea.xMax / Screen.width,
            safeArea.yMax / Screen.height);
        rectTransform.offsetMin = paddingPixels;
        rectTransform.offsetMax = -paddingPixels;

        lastSafeArea = safeArea;
        lastScreenSize = new Vector2Int(Screen.width, Screen.height);
    }
}
