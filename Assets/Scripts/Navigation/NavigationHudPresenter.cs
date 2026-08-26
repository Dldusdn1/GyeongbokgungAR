using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Presentation-only HUD. Direction rotation remains NavigationArrowPresenter's
// responsibility; this component only decides whether that indicator is shown.
public sealed class NavigationHudPresenter : MonoBehaviour
{
    [SerializeField] private NavigationManager navigationManager;
    [SerializeField] private NavigationModeCoordinator coordinator;
    [SerializeField] private GameObject mapPanel;
    [SerializeField] private GameObject mainPanel;
    [SerializeField] private GameObject navigationUiRoot;
    [SerializeField] private TMP_Text destinationText;
    [SerializeField] private TMP_Text distanceText;
    [SerializeField] private TMP_Text gpsStatusText;
    [SerializeField] private TMP_Text headingStatusText;
    [SerializeField] private TMP_Text arrivalStatusText;
    [SerializeField] private GameObject directionIndicator;
    [SerializeField] private Button cancelButton;

    private void Awake()
    {
        navigationManager ??= FindFirstObjectByType<NavigationManager>();
        coordinator ??= FindFirstObjectByType<NavigationModeCoordinator>();
        mainPanel ??= FindFirstObjectByType<UIButtonManager>()?.mainPanel;
    }

    private void OnEnable()
    {
        if (cancelButton != null)
        {
            cancelButton.onClick.AddListener(CancelNavigation);
        }

        Refresh();
    }

    private void OnDisable()
    {
        if (cancelButton != null)
        {
            cancelButton.onClick.RemoveListener(CancelNavigation);
        }
    }

    private void Update() => Refresh();

    private void CancelNavigation() => coordinator?.CancelNavigation();

    private void Refresh()
    {
        bool isNavigating = coordinator != null &&
            coordinator.Mode == IntegrationMode.Navigation;
        bool mapIsVisible = mapPanel != null && mapPanel.activeSelf;
        bool mainScreenIsVisible = mainPanel == null || mainPanel.activeInHierarchy;
        bool showNavigationHud = isNavigating && !mapIsVisible && mainScreenIsVisible;

        if (navigationUiRoot != null && navigationUiRoot.activeSelf != showNavigationHud)
        {
            navigationUiRoot.SetActive(showNavigationHud);
        }

        string destinationName =
        navigationManager?.DestinationDisplayName ?? string.Empty;

        SetText(
            destinationText,
            isNavigating && !string.IsNullOrWhiteSpace(destinationName)
                ? $"{destinationName}{GetDirectionParticle(destinationName)} 이동 중"
                : string.Empty
        );

        RefreshGps(isNavigating);
        RefreshHeading(isNavigating);
        SetText(arrivalStatusText, isNavigating ? string.Empty : string.Empty);
    }

    private void RefreshGps(bool isNavigating)
    {
        if (!isNavigating || navigationManager == null || !navigationManager.HasLocation)
        {
            SetText(distanceText, string.Empty);
            SetText(gpsStatusText, isNavigating ? "GPS 신호를 확인 중입니다." : string.Empty);
            return;
        }

        SetText(distanceText, navigationManager.CurrentWaypointMetrics.IsAvailable
            ? FormatDistance(navigationManager.DistanceToCurrentWaypointMeters)
            : string.Empty);

        SetText(gpsStatusText,
            navigationManager.IsLocationSuitableForArrival
                ? "GPS 신호가 양호합니다."
                : "GPS 정확도가 낮아 도착 확인을 보류합니다.");
    }

    private void RefreshHeading(bool isNavigating)
    {
        bool directionAvailable = isNavigating && navigationManager != null &&
            navigationManager.HasRelativeTargetAngle;

        if (directionIndicator != null && directionIndicator.activeSelf != directionAvailable)
        {
            directionIndicator.SetActive(directionAvailable);
        }

        SetText(headingStatusText, isNavigating && !directionAvailable
            ? "나침반 신호를 확인 중입니다. 기기를 천천히 움직여 주세요."
            : string.Empty);
    }

    public static string FormatDistance(double meters)
    {
        if (double.IsNaN(meters) || double.IsInfinity(meters) || meters < 0d)
        {
            return string.Empty;
        }

        return meters < 1000d
            ? $"{Mathf.RoundToInt((float)meters)} m"
            : $"{meters / 1000d:F1} km";
    }

    private static void SetText(TMP_Text text, string value)
    {
        if (text != null && text.text != value)
        {
            text.text = value;
        }
    }

    private static string GetDirectionParticle(string word)
    {
        if (string.IsNullOrWhiteSpace(word))
        {
            return string.Empty;
        }

        char lastCharacter = word[^1];

        const char firstHangul = '가';
        const char lastHangul = '힣';

        // 한글 음절이 아니면 기본값으로 "로" 사용
        if (lastCharacter < firstHangul || lastCharacter > lastHangul)
        {
            return "로";
        }

        int finalConsonantIndex = (lastCharacter - firstHangul) % 28;

        // 받침 없음 또는 ㄹ 받침이면 "로"
        // ㄹ은 종성 배열에서 8번
        return finalConsonantIndex == 0 || finalConsonantIndex == 8
            ? "로"
            : "으로";
    }
}
