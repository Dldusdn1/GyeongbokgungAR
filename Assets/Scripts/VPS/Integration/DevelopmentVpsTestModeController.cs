using TMPro;
using UnityEngine;

/// <summary>Development-only explicit selector for the real and mock VPS providers.</summary>
public sealed class DevelopmentVpsTestModeController : MonoBehaviour
{
    [SerializeField] private PuzzleIntegrationFlow flow;
    [SerializeField] private GameObject developmentUiRoot;
    [SerializeField] private GameObject developmentOverlayRoot;
    [SerializeField] private TMP_Text modeLabel;

    private void Awake()
    {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        if (developmentUiRoot != null) developmentUiRoot.SetActive(true);
        if (developmentOverlayRoot != null) developmentOverlayRoot.SetActive(true);
        RefreshLabel();
#else
        if (developmentUiRoot != null) developmentUiRoot.SetActive(false);
        if (developmentOverlayRoot != null) developmentOverlayRoot.SetActive(false);
#endif
    }

    public void UseRealVps()
    {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        flow?.SetDevelopmentMockLocalization(false);
        RefreshLabel();
#endif
    }

    public void UseDevelopmentMockVps()
    {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        if (flow != null && !flow.SetDevelopmentMockLocalization(true))
            Debug.LogWarning("[DEV VPS] Mock mode could not be selected.", this);
        RefreshLabel();
#endif
    }

    public void ToggleVpsMode()
    {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        if (flow == null) return;
        bool useMock = flow.LocalizationMode != PuzzleIntegrationLocalizationMode.DevelopmentMock;
        if (!flow.SetDevelopmentMockLocalization(useMock))
            Debug.LogWarning("[DEV VPS] Mode toggle was rejected while a flow is active.", this);
        RefreshLabel();
#endif
    }

    private void RefreshLabel()
    {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        if (modeLabel != null)
            modeLabel.text = flow != null && flow.LocalizationMode == PuzzleIntegrationLocalizationMode.DevelopmentMock
                ? "[DEV] Mock VPS" : "[DEV] 실제 VPS";
#endif
    }
}
