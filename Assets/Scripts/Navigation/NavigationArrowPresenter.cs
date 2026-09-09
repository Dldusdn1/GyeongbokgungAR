using UnityEngine;
using UnityEngine.Serialization;

// Presentation-only binding from NavigationManager's already-calculated
// relative target angle to the compass needle and the target marker orbit.
// Attach this component to an object that remains active; do not attach it to
// the visual root it hides.
public sealed class NavigationArrowPresenter : MonoBehaviour
{
    [SerializeField] private NavigationManager navigationManager;

    [Tooltip("Root containing the ring, target marker, and compass needle.")]
    [SerializeField] private GameObject directionVisualRoot;

    [FormerlySerializedAs("arrowIndicator")]
    [Tooltip("Compass needle artwork. The source image leans clockwise, so its art offset is applied separately from the target direction.")]
    [SerializeField] private RectTransform compassNeedle;

    [Tooltip("Counter-clockwise correction that makes the red artwork tip point exactly up. Measured from the source PNG pivot to its red tip.")]
    [SerializeField] private float compassNeedleArtworkOffsetDegrees = 6.7f;

    [Tooltip("Pivot at the ring centre. The target diamond is its child on the upper rim.")]
    [SerializeField] private RectTransform targetDiamondOrbit;

    private bool hasReportedVisibility;
    private bool lastReportedVisibility;

    private void Awake()
    {
        navigationManager ??= FindFirstObjectByType<NavigationManager>();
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

        if (!isDirectionAvailable)
        {
            return;
        }

        // UI positive Z is counter-clockwise: an up-facing arrow rotates left
        // at +90 degrees. Navigation's positive relative angle means right,
        // so negate it: 0 -> up, +90 -> right, -90 -> left, +/-180 -> down.
        float visualZRotationDegrees =
            -(float)navigationManager.RelativeTargetAngleDegrees;

        Quaternion directionRotation =
            Quaternion.Euler(0f, 0f, visualZRotationDegrees);

        if (compassNeedle != null)
        {
            compassNeedle.localRotation = Quaternion.Euler(
                0f,
                0f,
                visualZRotationDegrees + compassNeedleArtworkOffsetDegrees);
        }

        if (targetDiamondOrbit != null)
        {
            // The diamond is offset to the upper rim and inherits this rotation.
            // Its left/right points therefore remain tangent to the ring.
            targetDiamondOrbit.localRotation = directionRotation;
        }
    }

    private void SetIndicatorVisible(bool isVisible)
    {
        GameObject indicatorObject = directionVisualRoot != null
            ? directionVisualRoot
            : compassNeedle != null
                ? compassNeedle.gameObject
                : null;

        if (indicatorObject == null)
        {
            return;
        }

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

}
