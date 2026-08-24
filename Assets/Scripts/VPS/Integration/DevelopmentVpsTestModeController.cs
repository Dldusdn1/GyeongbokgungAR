using TMPro;
using UnityEngine;

/// <summary>Development-only explicit selector for Real, Field Seed WGS84, HOME Terrain, and Mock modes.</summary>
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
#if DEVELOPMENT_BUILD && GYEONGBOKGUNG_FIELD_SEED_FULL_FLOW
        RefreshLabel();
#else
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        flow?.SetDevelopmentMockLocalization(false);
        RefreshLabel();
#endif
#endif
    }

    public void UseDevelopmentMockVps()
    {
#if DEVELOPMENT_BUILD && GYEONGBOKGUNG_FIELD_SEED_FULL_FLOW
        RefreshLabel();
#else
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        if (flow != null && !flow.SetDevelopmentMockLocalization(true))
            Debug.LogWarning("[DEV VPS] Mock mode could not be selected.", this);
        RefreshLabel();
#endif
#endif
    }

    public void UseDevelopmentFieldSeedWgs84()
    {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        if (flow != null && !flow.SetDevelopmentFieldSeedWgs84(true))
            Debug.LogWarning("[DEV VPS] FIELD SEED WGS84 mode could not be selected.", this);
        RefreshLabel();
#endif
    }

    public void ToggleVpsMode()
    {
#if DEVELOPMENT_BUILD && GYEONGBOKGUNG_FIELD_SEED_FULL_FLOW
        RefreshLabel();
#else
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        if (flow == null) return;
        bool useMock = flow.LocalizationMode != PuzzleIntegrationLocalizationMode.DevelopmentMock;
        if (!flow.SetDevelopmentMockLocalization(useMock))
            Debug.LogWarning("[DEV VPS] Mode toggle was rejected while a flow is active.", this);
        RefreshLabel();
#endif
#endif
    }

    private void RefreshLabel()
    {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        if (modeLabel != null)
        {
#if DEVELOPMENT_BUILD && GYEONGBOKGUNG_FIELD_SEED_FULL_FLOW
            modeLabel.text = "[DEV] FIELD SEED WGS84";
#else
            modeLabel.text = flow == null
                ? "[DEV] VPS"
                : flow.LocalizationMode == PuzzleIntegrationLocalizationMode.DevelopmentMock
                    ? "[DEV] Mock VPS"
                    : flow.LocalizationMode == PuzzleIntegrationLocalizationMode.DevelopmentFieldSeedWgs84
                        ? "[DEV] FIELD SEED WGS84"
                    : flow.LocalizationMode == PuzzleIntegrationLocalizationMode.DevelopmentHomeTerrainTest
                        ? "[DEV] HOME Terrain"
                        : "[DEV] 실제 VPS";
#endif
        }
#endif
    }
}
