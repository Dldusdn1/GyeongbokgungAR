using UnityEngine;

// Presentation-only binding from NavigationManager's already-calculated
// relative target angle to an existing UI arrow. Attach this component to an
// object that remains active; do not attach it to the indicator it hides.
public sealed class NavigationArrowPresenter : MonoBehaviour
{
    [SerializeField] private NavigationManager navigationManager;

    [Tooltip("Existing arrow artwork. It must point up when its local Z rotation is 0 degrees.")]
    [SerializeField] private RectTransform arrowIndicator;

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
    }
}
