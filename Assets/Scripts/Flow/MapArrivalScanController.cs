using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Map-scene UI bridge for the arrival-to-AR handoff. It owns only the small
/// arrival panel; navigation, VPS, and puzzle behavior remain in their services.
/// </summary>
public sealed class MapArrivalScanController : MonoBehaviour
{
    private const string MapSceneName = "Test_AR_UI";
    private const string PuzzleSceneName = "VpsPuzzleIntegration";

    private NavigationModeCoordinator coordinator;
    private GameObject panel;
    private TMP_Text placeNameText;
    private string arrivedPlaceId;
    private bool sceneLoadRequested;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void CreateForMapScene()
    {
        if (SceneManager.GetActiveScene().name != MapSceneName ||
            FindFirstObjectByType<MapArrivalScanController>() != null)
        {
            return;
        }

        new GameObject(nameof(MapArrivalScanController))
            .AddComponent<MapArrivalScanController>();
    }

    private void Awake()
    {
        coordinator = FindFirstObjectByType<NavigationModeCoordinator>();
        panel = CreatePanel(FindSceneObject("MapPanel")?.transform);
    }

    private void OnEnable()
    {
        if (coordinator != null)
        {
            coordinator.ArrivalReady += HandleArrivalReady;
        }
    }

    private void OnDisable()
    {
        if (coordinator != null)
        {
            coordinator.ArrivalReady -= HandleArrivalReady;
        }
    }

    private void HandleArrivalReady(string placeId)
    {
        if (panel == null || sceneLoadRequested || string.IsNullOrWhiteSpace(placeId))
        {
            return;
        }

        arrivedPlaceId = placeId;
        placeNameText.text = FindPlaceDisplayName(placeId);
        panel.SetActive(true);
    }

    private void StartArScan()
    {
        if (sceneLoadRequested || !ExplorationSession.Instance.SelectPlace(arrivedPlaceId))
        {
            return;
        }

        sceneLoadRequested = true;
        SceneManager.LoadScene(PuzzleSceneName);
    }

    private void CancelArrival()
    {
        arrivedPlaceId = null;
        panel.SetActive(false);
        coordinator?.CancelNavigation();
    }

    private GameObject CreatePanel(Transform parent)
    {
        if (parent == null)
        {
            Debug.LogWarning("[Map Arrival] MapPanel was not found.", this);
            return null;
        }

        GameObject root = CreateUiObject("ArrivalScanPanel", parent);
        Stretch(root.GetComponent<RectTransform>());

        Image dim = root.AddComponent<Image>();
        dim.color = new Color(0f, 0f, 0f, 0.55f);

        GameObject card = CreateUiObject("ScanCard", root.transform);
        RectTransform cardRect = card.GetComponent<RectTransform>();
        cardRect.anchorMin = new Vector2(0.5f, 0.5f);
        cardRect.anchorMax = new Vector2(0.5f, 0.5f);
        cardRect.pivot = new Vector2(0.5f, 0.5f);
        cardRect.anchoredPosition = Vector2.zero;
        cardRect.sizeDelta = new Vector2(310f, 255f);
        Image cardImage = card.AddComponent<Image>();
        cardImage.color = new Color(0.08f, 0.1f, 0.14f, 0.97f);

        VerticalLayoutGroup layout = card.AddComponent<VerticalLayoutGroup>();
        layout.padding = new RectOffset(24, 24, 26, 22);
        layout.spacing = 12f;
        layout.childAlignment = TextAnchor.MiddleCenter;
        layout.childControlWidth = true;
        layout.childControlHeight = false;
        layout.childForceExpandWidth = true;
        layout.childForceExpandHeight = false;

        CreateText("Title", card.transform, "목적지에 도착했습니다", 25f, FontStyles.Bold);
        placeNameText = CreateText("PlaceName", card.transform, string.Empty, 21f, FontStyles.Bold);
        CreateText("Description", card.transform, "주변을 스캔해 퍼즐을 시작하세요.", 15f, FontStyles.Normal);
        CreateButton("StartArScanButton", card.transform, "AR 스캔 시작", StartArScan);
        CreateButton("CancelButton", card.transform, "나중에", CancelArrival);

        root.SetActive(false);
        return root;
    }

    private static GameObject CreateUiObject(string name, Transform parent)
    {
        GameObject gameObject = new(name, typeof(RectTransform));
        gameObject.transform.SetParent(parent, false);
        return gameObject;
    }

    private static TMP_Text CreateText(string name, Transform parent, string content, float size, FontStyles style)
    {
        GameObject textObject = CreateUiObject(name, parent);
        TextMeshProUGUI text = textObject.AddComponent<TextMeshProUGUI>();
        text.font = TMP_Settings.defaultFontAsset;
        text.text = content;
        text.fontSize = size;
        text.fontStyle = style;
        text.alignment = TextAlignmentOptions.Center;
        text.color = Color.white;
        textObject.AddComponent<LayoutElement>().preferredHeight = size + 12f;
        return text;
    }

    private static void CreateButton(string name, Transform parent, string label, UnityEngine.Events.UnityAction callback)
    {
        GameObject buttonObject = CreateUiObject(name, parent);
        Image image = buttonObject.AddComponent<Image>();
        image.color = new Color(0.18f, 0.49f, 0.86f, 1f);
        Button button = buttonObject.AddComponent<Button>();
        button.onClick.AddListener(callback);
        buttonObject.AddComponent<LayoutElement>().preferredHeight = 42f;

        TMP_Text text = CreateText("Text", buttonObject.transform, label, 18f, FontStyles.Bold);
        Stretch(text.rectTransform);
    }

    private string FindPlaceDisplayName(string placeId)
    {
        NavigationManager manager = FindFirstObjectByType<NavigationManager>();
        if (manager?.PlaceCatalog?.Places != null)
        {
            foreach (IntegrationPlaceDefinition place in manager.PlaceCatalog.Places)
            {
                if (place != null && place.PlaceId == placeId) return place.DisplayName;
            }
        }

        return placeId;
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

    private static void Stretch(RectTransform rectTransform)
    {
        rectTransform.anchorMin = Vector2.zero;
        rectTransform.anchorMax = Vector2.one;
        rectTransform.offsetMin = Vector2.zero;
        rectTransform.offsetMax = Vector2.zero;
    }
}
