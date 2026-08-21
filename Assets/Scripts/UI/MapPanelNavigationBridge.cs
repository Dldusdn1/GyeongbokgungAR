using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Connects the existing MapPanel place cards to the shared navigation pipeline.
/// Place coordinates stay exclusively in PlaceCatalog.
/// </summary>
public sealed class MapPanelNavigationBridge : MonoBehaviour
{
    private const string SceneName = "Test_UI_StartScene";

    private NavigationManager navigationManager;
    private NavigationModeCoordinator coordinator;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void CreateForMapScene()
    {
        if (SceneManager.GetActiveScene().name != SceneName ||
            FindFirstObjectByType<MapPanelNavigationBridge>() != null)
        {
            return;
        }

        new GameObject(nameof(MapPanelNavigationBridge))
            .AddComponent<MapPanelNavigationBridge>();
    }

    private void Awake()
    {
        navigationManager = FindFirstObjectByType<NavigationManager>();
        coordinator = FindFirstObjectByType<NavigationModeCoordinator>();
        Bind("Text_GeunjeongjeonDistance", "GEUNJEONGJEON");
        Bind("Text_SajeongjeonDistance", "SAJEONGJEON");
        Bind("Text_GyeonghoeruDistance", "GYEONGHOERU");
    }

    private void Bind(string distanceTextName, string placeId)
    {
        GameObject textObject = FindSceneObject(distanceTextName);
        Button button = textObject != null
            ? textObject.GetComponentInParent<Button>()
            : null;

        if (button != null)
        {
            button.onClick.AddListener(() => BeginNavigation(placeId));
        }
        else
        {
            Debug.LogWarning($"[Map Navigation] Button for '{placeId}' was not found.", this);
        }
    }

    private void BeginNavigation(string placeId)
    {
        IntegrationPlaceDefinition place = FindPlace(placeId);
        if (place == null || coordinator == null)
        {
            Debug.LogWarning($"[Map Navigation] Cannot start '{placeId}'.", this);
            return;
        }

        NavigationWaypoint waypoint = new(
            place.PlaceId,
            place.DisplayName,
            place.Latitude,
            place.Longitude,
            place.EnterRadiusMeters);
        coordinator.BeginCompassNavigation(
            NavigationTarget.CreateDirectDestination(place.PlaceId, waypoint));
    }

    private IntegrationPlaceDefinition FindPlace(string placeId)
    {
        if (navigationManager?.PlaceCatalog?.Places == null)
        {
            return null;
        }

        foreach (IntegrationPlaceDefinition place in navigationManager.PlaceCatalog.Places)
        {
            if (place != null && place.PlaceId == placeId)
            {
                return place;
            }
        }

        return null;
    }

    private static GameObject FindSceneObject(string name)
    {
        foreach (GameObject root in SceneManager.GetActiveScene().GetRootGameObjects())
        {
            Transform found = FindRecursive(root.transform, name);
            if (found != null) return found.gameObject;
        }

        return null;
    }

    private static Transform FindRecursive(Transform current, string name)
    {
        if (current.name == name) return current;
        for (int index = 0; index < current.childCount; index++)
        {
            Transform found = FindRecursive(current.GetChild(index), name);
            if (found != null) return found;
        }

        return null;
    }
}
