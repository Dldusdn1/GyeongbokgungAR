using TMPro;
using UnityEngine;

/// <summary>
/// Serialized bridge from MapPanel destination cards to the existing camera HUD.
/// </summary>
public sealed class MapPanelNavigationBridge : MonoBehaviour
{
    [SerializeField] private NavigationManager navigationManager;
    [SerializeField] private NavigationModeCoordinator coordinator;
    [SerializeField] private GameObject mapPanel;
    [SerializeField] private GameObject mainPanel;
    [SerializeField] private TMP_Text failureText;

    /// <summary>Serialized directly into each destination card Button.OnClick.</summary>
    public void SelectDestination(string placeId)
    {
        IntegrationPlaceDefinition place = FindPlace(placeId);
        if (place == null || coordinator == null)
        {
            ShowFailure("내비게이션을 시작할 수 없습니다. 위치와 센서를 확인해 주세요.");
            return;
        }

        NavigationWaypoint waypoint = new(
            place.PlaceId,
            place.DisplayName,
            place.Latitude,
            place.Longitude,
            place.EnterRadiusMeters);

        if (!coordinator.BeginCompassNavigation(NavigationTarget.CreateDirectDestination(place.PlaceId, waypoint)))
        {
            ShowFailure("내비게이션을 시작할 수 없습니다. 위치와 센서를 확인해 주세요.");
            return;
        }

        // NavigationHudPresenter owns the serialized destination, distance,
        // status, and arrow objects. This only returns to the camera screen.
        if (mapPanel != null) mapPanel.SetActive(false);
        if (mainPanel != null) mainPanel.SetActive(true);
    }

    private IntegrationPlaceDefinition FindPlace(string placeId)
    {
        if (navigationManager?.PlaceCatalog?.Places == null) return null;
        foreach (IntegrationPlaceDefinition place in navigationManager.PlaceCatalog.Places)
        {
            if (place != null && place.PlaceId == placeId) return place;
        }
        return null;
    }

    private void ShowFailure(string message)
    {
        if (failureText != null) failureText.text = message;
    }
}
