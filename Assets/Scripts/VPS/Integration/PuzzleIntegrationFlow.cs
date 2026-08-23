using TMPro;
using UnityEngine;
using UnityEngine.UI;

public enum PuzzleIntegrationState
{
    SearchingPlace,
    Arrived,
    VpsScanning,
    EncounterPlaying,
    EncounterPaused,
    EncounterCompleted
}

public sealed class PuzzleIntegrationFlow : MonoBehaviour
{
    [Header("Data")]
    [SerializeField] private PlaceCatalog catalog;

    [Header("Runtime Services")]
    [SerializeField] private PlaceCatalogLocationSelector locationSelector;
    [SerializeField] private VpsLocalizationProvider vpsProvider;
    [SerializeField] private EncounterController encounterController;
    [SerializeField] private PuzzleIntegrationProgress progress;
    [SerializeField] private Transform puzzleRoot;

    [Header("Existing UI")]
    [SerializeField] private Button scanButton;
    [SerializeField] private TMP_Text statusText;

    private IntegrationPlaceDefinition selectedPlace;
    private bool encounterActive;

    public PuzzleIntegrationState State { get; private set; } =
        PuzzleIntegrationState.SearchingPlace;

    // Development calibration reads the already-loaded catalog only. It does not
    // modify selection, progress, or the normal encounter flow.
    public PlaceCatalog Catalog => catalog;

    private void Awake()
    {
        if (scanButton != null)
        {
            scanButton.gameObject.SetActive(false);
            scanButton.onClick.AddListener(StartVpsScan);
        }

        SetStatus("Move to an investigation location.");
    }

    private void OnEnable()
    {
        if (locationSelector != null)
        {
            locationSelector.PlaceEntered += HandlePlaceEntered;
            locationSelector.PlaceExited += HandlePlaceExited;
        }

        if (vpsProvider != null)
        {
            vpsProvider.StateChanged += HandleVpsStateChanged;
        }

        if (encounterController != null)
        {
            encounterController.EncounterCompleted += HandleEncounterCompleted;
            encounterController.EncounterStarted += HandleEncounterStarted;
            encounterController.EncounterStartFailed += HandleEncounterStartFailed;
        }
    }

    private void OnDisable()
    {
        if (locationSelector != null)
        {
            locationSelector.PlaceEntered -= HandlePlaceEntered;
            locationSelector.PlaceExited -= HandlePlaceExited;
        }

        if (vpsProvider != null)
        {
            vpsProvider.StateChanged -= HandleVpsStateChanged;
        }

        if (encounterController != null)
        {
            encounterController.EncounterCompleted -= HandleEncounterCompleted;
            encounterController.EncounterStarted -= HandleEncounterStarted;
            encounterController.EncounterStartFailed -= HandleEncounterStartFailed;
        }
    }

    private void HandlePlaceEntered(IntegrationPlaceDefinition place)
    {
        PreparePlace(place);
    }

    /// <summary>
    /// Prepares an existing catalog place for VPS scanning without spawning its
    /// encounter. This is the explicit entry point used by compass navigation.
    /// </summary>
    public bool PreparePlace(string placeId)
    {
        if (catalog?.Places == null || string.IsNullOrWhiteSpace(placeId))
        {
            return false;
        }

        foreach (IntegrationPlaceDefinition place in catalog.Places)
        {
            if (place != null && place.PlaceId == placeId)
            {
                return PreparePlace(place);
            }
        }

        Debug.LogWarning($"[Puzzle Integration] Unknown place id: {placeId}", this);
        return false;
    }

    private bool PreparePlace(IntegrationPlaceDefinition place)
    {
        if (place == null || place.Encounter == null || encounterActive)
        {
            return false;
        }

        if (progress != null && progress.IsCompleted(place.PlaceId))
        {
            return false;
        }

        selectedPlace = place;
        encounterController.SetEncounter(place.Encounter);
        State = PuzzleIntegrationState.Arrived;

        SetStatus($"Arrived at {place.DisplayName}. Scan the surrounding area.");
        SetScanButtonVisible(true, true);
        return true;
    }

    private void HandlePlaceExited(IntegrationPlaceDefinition place)
    {
        if (encounterActive)
        {
            return;
        }

        if (selectedPlace == place)
        {
            selectedPlace = null;
        }

        State = PuzzleIntegrationState.SearchingPlace;
        SetScanButtonVisible(false, false);
        SetStatus($"You left the {place.DisplayName} area.");
    }

    private void StartVpsScan()
    {
        if (selectedPlace == null || vpsProvider == null || encounterActive)
        {
            return;
        }

        State = PuzzleIntegrationState.VpsScanning;
        SetScanButtonVisible(true, false);
        SetStatus("VPS scanning. Move the camera slowly.");
        vpsProvider.StartLocalization();
    }

    private void HandleVpsStateChanged(VpsLocalizationState state)
    {
        switch (state)
        {
            case VpsLocalizationState.Localized:
                HandleLocalized();
                break;

            case VpsLocalizationState.Failed:
                if (!encounterActive)
                {
                    State = PuzzleIntegrationState.Arrived;
                    SetStatus("VPS localization failed. Please scan again.");
                    SetScanButtonVisible(true, true);
                }
                break;

            case VpsLocalizationState.TrackingLost:
                if (encounterActive)
                {
                    State = PuzzleIntegrationState.EncounterPaused;
                    SetStatus("Tracking is temporarily unavailable. The puzzle is preserved.");
                }
                break;
        }
    }

    private void HandleLocalized()
    {
        if (encounterActive)
        {
            State = PuzzleIntegrationState.EncounterPlaying;
            SetStatus($"Continue the {selectedPlace?.DisplayName} puzzle.");
            return;
        }

        if (selectedPlace == null ||
            encounterController == null ||
            (progress != null && progress.IsCompleted(selectedPlace.PlaceId)))
        {
            return;
        }

        if (puzzleRoot != null && puzzleRoot.childCount > 0)
        {
            encounterController.ClearEncounter();
        }

        encounterController.StartEncounter();
    }

    private void HandleEncounterStarted()
    {
        if (selectedPlace == null)
        {
            return;
        }

        encounterActive = true;
        State = PuzzleIntegrationState.EncounterPlaying;
        SetScanButtonVisible(false, false);
        SetStatus($"{selectedPlace.DisplayName} puzzle started.");
    }

    private void HandleEncounterStartFailed(string reason)
    {
        if (encounterActive || selectedPlace == null)
        {
            return;
        }

        State = PuzzleIntegrationState.Arrived;
        SetScanButtonVisible(true, true);
        SetStatus($"Unable to place {selectedPlace.DisplayName}. {reason}");
    }

    private void HandleEncounterCompleted(EncounterDefinition completedEncounter)
    {
        if (!encounterActive || selectedPlace == null ||
            completedEncounter != selectedPlace.Encounter)
        {
            return;
        }

        State = PuzzleIntegrationState.EncounterCompleted;
        progress?.MarkCompleted(selectedPlace.PlaceId);
        encounterController.ClearEncounter();
        encounterActive = false;
        locationSelector?.ReleaseCurrentPlace();

        IntegrationPlaceDefinition completedPlace = selectedPlace;
        selectedPlace = null;
        SetScanButtonVisible(false, false);

        IntegrationPlaceDefinition nextPlace = catalog?.FindNextAfter(completedPlace.PlaceId);

        if (nextPlace == null)
        {
            SetStatus($"{completedPlace.DisplayName} completed.");
        }
        else if (!nextPlace.LocationEnabled)
        {
            SetStatus(
                $"{completedPlace.DisplayName} completed. Next: {nextPlace.DisplayName} " +
                "(location configuration pending)."
            );
        }
        else
        {
            SetStatus($"{completedPlace.DisplayName} completed. Next: {nextPlace.DisplayName}.");
        }
    }

    private void SetScanButtonVisible(bool visible, bool interactable)
    {
        if (scanButton == null)
        {
            return;
        }

        scanButton.gameObject.SetActive(visible);
        scanButton.interactable = interactable;
    }

    private void SetStatus(string message)
    {
        if (statusText != null)
        {
            statusText.text = message;
        }
    }

    private void OnDestroy()
    {
        if (scanButton != null)
        {
            scanButton.onClick.RemoveListener(StartVpsScan);
        }
    }
}
