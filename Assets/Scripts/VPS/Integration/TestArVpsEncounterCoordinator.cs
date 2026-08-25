using UnityEngine;

/// <summary>
/// Bridges Test_AR_UI arrival UI and the existing VPS flow without owning AR
/// placement, puzzle lifecycle, completion records, or scene transitions.
/// </summary>
public sealed class TestArVpsEncounterCoordinator : MonoBehaviour
{
    [SerializeField] private PuzzleIntegrationFlow flow;
    [SerializeField] private MapArrivalScanController arrivalController;
    [SerializeField] private GameObject vpsStatusPanel;

    private string activePlaceId;

    private void Awake()
    {
        if (vpsStatusPanel != null)
        {
            vpsStatusPanel.SetActive(false);
        }
    }

    private void OnEnable()
    {
        if (flow == null)
        {
            return;
        }

        flow.ScanStarted += ShowVpsStatus;
        flow.ReturnRequested += HandleCancelled;
        flow.EncounterFlowCompleted += HandleCompleted;
    }

    private void OnDisable()
    {
        if (flow == null)
        {
            return;
        }

        flow.ScanStarted -= ShowVpsStatus;
        flow.ReturnRequested -= HandleCancelled;
        flow.EncounterFlowCompleted -= HandleCompleted;
    }

    public bool BeginVpsScan(string placeId)
    {
        if (flow == null || string.IsNullOrWhiteSpace(placeId))
        {
            return false;
        }

        activePlaceId = placeId;
        ShowVpsStatus();
        bool started = flow.PrepareAndStartVpsScan(placeId);
        if (!started)
        {
            HideVpsStatus();
            activePlaceId = null;
        }

        return started;
    }

    private void HandleCancelled()
    {
        string cancelledPlaceId = activePlaceId;
        activePlaceId = null;
        HideVpsStatus();

        if (!string.IsNullOrWhiteSpace(cancelledPlaceId))
        {
            arrivalController?.RestoreAfterVps(
                cancelledPlaceId,
                "VPS 스캔이 취소되었습니다. 다시 시도할 수 있습니다."
            );
        }
    }

    private void HandleCompleted()
    {
        string completedPlaceId = activePlaceId;
        activePlaceId = null;
        HideVpsStatus();

        if (!string.IsNullOrWhiteSpace(completedPlaceId))
        {
            arrivalController?.CompleteVps(completedPlaceId);
        }
    }

    private void ShowVpsStatus()
    {
        if (vpsStatusPanel != null)
        {
            vpsStatusPanel.transform.SetAsLastSibling();
            vpsStatusPanel.SetActive(true);
        }
    }

    private void HideVpsStatus()
    {
        if (vpsStatusPanel != null)
        {
            vpsStatusPanel.SetActive(false);
        }
    }
}
