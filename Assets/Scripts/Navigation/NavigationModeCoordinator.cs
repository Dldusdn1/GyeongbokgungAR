using System;
using UnityEngine;

// Integration boundary for Phase 7A. It intentionally stops at ArrivalReady:
// no VPS, AR lifecycle, or puzzle code is called here.
public sealed class NavigationModeCoordinator : MonoBehaviour
{
    [SerializeField] private NavigationManager navigationManager;
    [SerializeField] private GameObject navigationPresentationRoot;

    public IntegrationMode Mode { get; private set; } = IntegrationMode.Idle;
    public string ArrivedDestinationPlaceId { get; private set; }
    public NavigationTarget ActiveTarget { get; private set; }

    // Raised once when a compass-navigation target reaches its arrival radius.
    // VPS/puzzle code subscribes through a bridge rather than being coupled here.
    public event Action<string> ArrivalReady;

    private void Awake()
    {
        navigationManager ??= FindFirstObjectByType<NavigationManager>();
        SetNavigationPresentationVisible(false);
    }

    private void OnEnable()
    {
        if (navigationManager != null)
        {
            navigationManager.DestinationReached += HandleDestinationReached;
        }
    }

    private void OnDisable()
    {
        if (navigationManager != null)
        {
            navigationManager.DestinationReached -= HandleDestinationReached;
        }
    }

    public bool BeginCompassNavigation(NavigationTarget target)
    {
        if (target == null || !target.IsValid || navigationManager == null)
        {
            return false;
        }

        navigationManager.CancelNavigation();
        ArrivedDestinationPlaceId = null;
        ActiveTarget = null;

        if (!navigationManager.StartNavigation(target))
        {
            SetMode(IntegrationMode.Idle);
            return false;
        }

        ActiveTarget = target;
        SetMode(IntegrationMode.Navigation);
        return true;
    }

    public bool BeginCompassNavigation(
        string destinationPlaceId,
        NavigationWaypoint arrivalWaypoint)
    {
        if (arrivalWaypoint == null)
        {
            return false;
        }

        return BeginCompassNavigation(
            NavigationTarget.CreateDirectDestination(destinationPlaceId, arrivalWaypoint));
    }

    public void CancelNavigation()
    {
        navigationManager?.CancelNavigation();
        ActiveTarget = null;
        ArrivedDestinationPlaceId = null;
        SetMode(IntegrationMode.Idle);
    }

    private void HandleDestinationReached(string destinationPlaceId)
    {
        if (Mode != IntegrationMode.Navigation)
        {
            return;
        }

        // Capture before clearing the navigation session. This is the explicit
        // Phase 7A boundary that a later VPS handoff will consume.
        ArrivedDestinationPlaceId = destinationPlaceId;
        ActiveTarget = null;
        navigationManager?.CancelNavigation();
        SetMode(IntegrationMode.ArrivalReady);
        ArrivalReady?.Invoke(destinationPlaceId);
    }

    private void SetMode(IntegrationMode nextMode)
    {
        Mode = nextMode;
        SetNavigationPresentationVisible(nextMode == IntegrationMode.Navigation);
    }

    private void SetNavigationPresentationVisible(bool isVisible)
    {
        if (navigationPresentationRoot != null &&
            navigationPresentationRoot.activeSelf != isVisible)
        {
            navigationPresentationRoot.SetActive(isVisible);
        }
    }
}
