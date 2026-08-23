using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Development-build-only round-trip navigation between the map and FieldDebug.
/// The controls are created at runtime so production scene YAML and user-facing
/// UI bindings remain untouched.
/// </summary>
public sealed class DebugSceneNavigationController : MonoBehaviour
{
    private const string MapSceneName = "Test_AR_UI";
    private const string FieldDebugSceneName = "FieldDebug";
    private const string MapPanelName = "MapPanel";
    private const string SafeAreaName = "SafeArea";

    private Button navigationButton;
    private string destinationSceneName;
    private bool isLoading;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void CreateForSupportedScene()
    {
        if (!ShouldShowDeveloperControls())
        {
            return;
        }

        Scene activeScene = SceneManager.GetActiveScene();
        if (activeScene.name != MapSceneName && activeScene.name != FieldDebugSceneName)
        {
            return;
        }

        if (FindFirstObjectByType<DebugSceneNavigationController>() != null)
        {
            return;
        }

        new GameObject(nameof(DebugSceneNavigationController))
            .AddComponent<DebugSceneNavigationController>();
    }

    private void Awake()
    {
        string activeSceneName = SceneManager.GetActiveScene().name;
        destinationSceneName = activeSceneName == MapSceneName
            ? FieldDebugSceneName
            : MapSceneName;

        CreateNavigationButton(activeSceneName == MapSceneName);
    }

    private void OnDestroy()
    {
        if (navigationButton != null)
        {
            navigationButton.onClick.RemoveListener(LoadDestinationScene);
        }
    }

    /// <summary>Opens the standalone FieldDebug scene without changing exploration state.</summary>
    public void OpenFieldDebug()
    {
        if (SceneManager.GetActiveScene().name == MapSceneName)
        {
            LoadDestinationScene();
        }
    }

    /// <summary>Returns to the map without emitting puzzle-completion events.</summary>
    public void ReturnToMap()
    {
        if (SceneManager.GetActiveScene().name == FieldDebugSceneName)
        {
            LoadDestinationScene();
        }
    }

    private void LoadDestinationScene()
    {
        if (isLoading || string.IsNullOrWhiteSpace(destinationSceneName))
        {
            return;
        }

        isLoading = true;
        if (navigationButton != null)
        {
            navigationButton.interactable = false;
        }

        AsyncOperation loadOperation = SceneManager.LoadSceneAsync(
            destinationSceneName,
            LoadSceneMode.Single);

        if (loadOperation == null)
        {
            isLoading = false;
            if (navigationButton != null)
            {
                navigationButton.interactable = true;
            }

            Debug.LogError($"[FieldDebug] Unable to load scene '{destinationSceneName}'.", this);
        }
    }

    private void CreateNavigationButton(bool isMapScene)
    {
        Transform parent = FindPreferredParent(isMapScene);
        if (parent == null)
        {
            Debug.LogWarning("[FieldDebug] No active Canvas was found; developer navigation was not created.", this);
            return;
        }

        Button styleButton = parent.GetComponentInChildren<Button>(true);
        TMP_Text styleText = parent.GetComponentInChildren<TMP_Text>(true);

        var buttonObject = new GameObject(
            isMapScene ? "Field Debug (Development)" : "Return To Map (Development)",
            typeof(RectTransform),
            typeof(CanvasRenderer),
            typeof(Image),
            typeof(Button),
            typeof(LayoutElement));
        buttonObject.transform.SetParent(parent, false);

        RectTransform rectTransform = buttonObject.GetComponent<RectTransform>();
        rectTransform.anchorMin = Vector2.one;
        rectTransform.anchorMax = Vector2.one;
        rectTransform.pivot = Vector2.one;
        rectTransform.sizeDelta = isMapScene ? new Vector2(164f, 48f) : new Vector2(236f, 48f);
        rectTransform.anchoredPosition = isMapScene ? new Vector2(-16f, -16f) : new Vector2(-16f, -72f);

        // FieldDebug's SafeArea uses a VerticalLayoutGroup. This control is
        // intentionally an overlay, not another row in that layout.
        buttonObject.GetComponent<LayoutElement>().ignoreLayout = true;

        navigationButton = buttonObject.GetComponent<Button>();
        CopyButtonStyle(styleButton, navigationButton);
        navigationButton.onClick.AddListener(LoadDestinationScene);

        CreateLabel(buttonObject.transform, isMapScene ? "Field Debug" : "지도 화면으로 돌아가기", styleText);
    }

    private static Transform FindPreferredParent(bool isMapScene)
    {
        string preferredName = isMapScene ? MapPanelName : SafeAreaName;
        foreach (GameObject root in SceneManager.GetActiveScene().GetRootGameObjects())
        {
            foreach (Transform candidate in root.GetComponentsInChildren<Transform>(true))
            {
                if (candidate.name == preferredName)
                {
                    return candidate;
                }
            }
        }

        Canvas[] canvases = FindObjectsByType<Canvas>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
        foreach (Canvas canvas in canvases)
        {
            if (canvas.isRootCanvas && canvas.gameObject.activeInHierarchy)
            {
                return canvas.transform;
            }
        }

        return null;
    }

    private static void CopyButtonStyle(Button sourceButton, Button targetButton)
    {
        Image targetImage = targetButton.GetComponent<Image>();

        if (sourceButton == null)
        {
            targetImage.color = new Color(0.14f, 0.23f, 0.31f, 0.94f);
            return;
        }

        targetButton.transition = sourceButton.transition;
        targetButton.colors = sourceButton.colors;
        targetButton.spriteState = sourceButton.spriteState;

        Image sourceImage = sourceButton.GetComponent<Image>();
        if (sourceImage == null)
        {
            return;
        }

        targetImage.sprite = sourceImage.sprite;
        targetImage.type = sourceImage.type;
        targetImage.preserveAspect = sourceImage.preserveAspect;
        targetImage.color = sourceImage.color;
    }

    private static void CreateLabel(Transform parent, string label, TMP_Text sourceText)
    {
        var labelObject = new GameObject("Text (TMP)", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
        labelObject.transform.SetParent(parent, false);

        RectTransform labelTransform = labelObject.GetComponent<RectTransform>();
        labelTransform.anchorMin = Vector2.zero;
        labelTransform.anchorMax = Vector2.one;
        labelTransform.offsetMin = Vector2.zero;
        labelTransform.offsetMax = Vector2.zero;

        TextMeshProUGUI text = labelObject.GetComponent<TextMeshProUGUI>();
        text.font = sourceText != null ? sourceText.font : TMP_Settings.defaultFontAsset;
        text.fontSize = sourceText != null ? sourceText.fontSize : 22f;
        text.color = sourceText != null ? sourceText.color : Color.white;
        text.alignment = TextAlignmentOptions.Center;
        text.enableWordWrapping = false;
        text.text = label;
        text.raycastTarget = false;
    }

    private static bool ShouldShowDeveloperControls()
    {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        return true;
#else
        return Debug.isDebugBuild;
#endif
    }
}
