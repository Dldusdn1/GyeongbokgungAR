using UnityEngine;
using TMPro;
using UnityEngine.UI;

// Presentation-only binding from NavigationManager's already-calculated
// relative target angle to an existing UI arrow. Attach this component to an
// object that remains active; do not attach it to the indicator it hides.
public sealed class NavigationArrowPresenter : MonoBehaviour
{
    [SerializeField] private NavigationManager navigationManager;

    [Tooltip("Existing arrow artwork. It must point up when its local Z rotation is 0 degrees.")]
    [SerializeField] private RectTransform arrowIndicator;

    private TMP_Text arrowText;

    private bool hasReportedVisibility;
    private bool lastReportedVisibility;

    private void Awake()
    {
        navigationManager ??= FindFirstObjectByType<NavigationManager>();
        arrowText = arrowIndicator != null ? arrowIndicator.GetComponent<TMP_Text>() : null;

        BuildArrowArtwork();
    }

    private void OnEnable()
    {
        RefreshPresentation();
    }

    private void Update()
    {
        RefreshPresentation();
    }

    private void RefreshPresentation()
    {
        bool isDirectionAvailable =
            navigationManager != null &&
            navigationManager.IsNavigating &&
            navigationManager.RelativeTargetDirection.IsAvailable;

        SetIndicatorVisible(isDirectionAvailable);

        if (!isDirectionAvailable || arrowIndicator == null)
        {
            return;
        }

        // UI positive Z is counter-clockwise: an up-facing arrow rotates left
        // at +90 degrees. Navigation's positive relative angle means right,
        // so negate it: 0 -> up, +90 -> right, -90 -> left, +/-180 -> down.
        float visualZRotationDegrees =
            -(float)navigationManager.RelativeTargetAngleDegrees;
        arrowIndicator.localRotation = Quaternion.Euler(0f, 0f, visualZRotationDegrees);
    }

    private void SetIndicatorVisible(bool isVisible)
    {
        if (arrowIndicator == null)
        {
            return;
        }

        GameObject indicatorObject = arrowIndicator.gameObject;

        if (indicatorObject.activeSelf != isVisible)
        {
            indicatorObject.SetActive(isVisible);
        }

        if (hasReportedVisibility && lastReportedVisibility == isVisible)
        {
            return;
        }

        hasReportedVisibility = true;
        lastReportedVisibility = isVisible;

        string mode = navigationManager != null && navigationManager.IsNavigating
            ? "Navigating"
            : "NotNavigating";
        string waypoint = navigationManager != null &&
                          navigationManager.CurrentWaypoint != null
            ? navigationManager.CurrentWaypoint.WaypointId
            : "<none>";
        string source = navigationManager != null
            ? navigationManager.HeadingSource.ToString()
            : "<none>";
        string readiness = navigationManager != null
            ? navigationManager.HeadingState.ToString()
            : "<none>";

        Debug.Log(
            $"[NAVIGATION ARROW] Visible={isVisible}, mode={mode}, " +
            $"waypoint={waypoint}, headingSource={source}, " +
            $"headingReadiness={readiness}.",
            this);
    }

    // The original artwork was only a triangle. Build a shaft underneath that
    // existing arrowhead so the indicator remains a real, readable arrow even
    // when the configured TMP font has no dedicated arrow-glyph fallback.
    private void BuildArrowArtwork()
    {
        if (arrowIndicator == null)
        {
            return;
        }

        arrowIndicator.sizeDelta = new Vector2(120f, 150f);

        if (arrowText != null)
        {
            arrowText.text = "▲";
            arrowText.fontSize = 76f;
            arrowText.alignment = TextAlignmentOptions.Top;
        }

    }
}
