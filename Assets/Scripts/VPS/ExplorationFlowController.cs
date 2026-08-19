using TMPro;
using UnityEngine;
using UnityEngine.UI;

public sealed class ExplorationFlowController : MonoBehaviour
{
    [Header("GPS")]
    [SerializeField] private PlaceDetector placeDetector;

    [Header("VPS")]
    [SerializeField] private VpsLocalizationProvider vpsProvider;

    [Header("Encounter")]
    [SerializeField] private EncounterController encounterController;

    [Header("UI")]
    [SerializeField] private Button scanButton;
    [SerializeField] private TMP_Text statusText;

    private void Awake()
    {
        CreateRuntimeStatusText();

        if (scanButton != null)
        {
            scanButton.gameObject.SetActive(false);
            scanButton.onClick.AddListener(StartVpsScan);
        }
    }

    private void CreateRuntimeStatusText()
    {
        if (statusText == null)
        {
            return;
        }

        TMP_Text runtimeStatusText = Instantiate(
            statusText,
            statusText.transform.parent
        );

        runtimeStatusText.name = "VPS Status (Runtime)";
        runtimeStatusText.text = "VPS Status: Idle";
        runtimeStatusText.fontSize = 24f;
        runtimeStatusText.raycastTarget = false;

        RectTransform statusRect = runtimeStatusText.rectTransform;
        statusRect.anchoredPosition =
            statusText.rectTransform.anchoredPosition +
            new Vector2(0f, -70f);
        statusRect.sizeDelta = new Vector2(700f, 100f);

        statusText = runtimeStatusText;
    }

    private void OnEnable()
    {
        if (placeDetector != null)
        {
            placeDetector.PlaceEntered += HandlePlaceEntered;
            placeDetector.PlaceExited += HandlePlaceExited;
        }

        if (vpsProvider != null)
        {
            vpsProvider.StateChanged += HandleVpsStateChanged;
        }
    }

    private void OnDisable()
    {
        if (placeDetector != null)
        {
            placeDetector.PlaceEntered -= HandlePlaceEntered;
            placeDetector.PlaceExited -= HandlePlaceExited;
        }

        if (vpsProvider != null)
        {
            vpsProvider.StateChanged -= HandleVpsStateChanged;
        }
    }

    private void StartVpsScan()
    {
        if (vpsProvider == null)
        {
            Debug.LogError(
                "[ExplorationFlow] VPS Provider is missing.",
                this
            );
            return;
        }

        vpsProvider.StartLocalization();
    }

    private void HandlePlaceEntered(PlaceData place)
    {
        Debug.Log(
            $"[ExplorationFlow] Arrived at {place.placeName}"
        );

        if (place.encounter != null &&
            encounterController != null)
        {
            encounterController.SetEncounter(
                place.encounter
            );

            Debug.Log(
                $"[ExplorationFlow] Encounter selected: " +
                $"{place.encounter.DisplayName}"
            );
        }

        if (statusText != null)
        {
            statusText.text =
                $"VPS Status: Arrived at {place.placeName}.\n" +
                "Scan the surrounding area.";
        }

        if (scanButton != null)
        {
            scanButton.gameObject.SetActive(true);
            scanButton.interactable = true;
        }
    }

    private void HandlePlaceExited(PlaceData place)
    {
        Debug.Log(
            $"[ExplorationFlow] Left {place.placeName}"
        );

        if (scanButton != null)
        {
            scanButton.gameObject.SetActive(false);
        }

        if (statusText != null)
        {
            statusText.text =
                $"VPS Status: You left the {place.placeName} area.";
        }
    }

    private void HandleVpsStateChanged(
        VpsLocalizationState state)
    {
        switch (state)
        {
            case VpsLocalizationState.Idle:
                break;

            case VpsLocalizationState.Scanning:
                HandleScanning();
                break;

            case VpsLocalizationState.Localized:
                HandleLocalized();
                break;

            case VpsLocalizationState.Failed:
                HandleLocalizationFailed();
                break;

            case VpsLocalizationState.TrackingLost:
                HandleTrackingLost();
                break;
        }
    }

    private void HandleScanning()
    {
        if (statusText != null)
        {
            statusText.text =
                "VPS Status: Scanning\n" +
                "Move the camera slowly.";
        }

        if (scanButton != null)
        {
            scanButton.interactable = false;
        }
    }

    private void HandleLocalized()
    {
        if (statusText != null)
        {
            statusText.text =
                "VPS Status: Localized\n" +
                "AR content is ready.";
        }

        if (scanButton != null)
        {
            scanButton.gameObject.SetActive(false);
        }

        if (encounterController == null)
        {
            Debug.LogError(
                "[ExplorationFlow] Encounter Controller is missing.",
                this
            );
            return;
        }

        encounterController.StartEncounter();

        Debug.Log(
            "[ExplorationFlow] Encounter started after localization."
        );
    }

    private void HandleLocalizationFailed()
    {
        if (statusText != null)
        {
            statusText.text =
                "VPS Status: Failed\n" +
                "Please scan again.";
        }

        ShowRetryButton();
    }

    private void HandleTrackingLost()
    {
        if (statusText != null)
        {
            statusText.text =
                "VPS Status: Tracking Lost\n" +
                "Please scan again.";
        }

        ShowRetryButton();
    }

    private void ShowRetryButton()
    {
        if (scanButton == null)
        {
            return;
        }

        scanButton.gameObject.SetActive(true);
        scanButton.interactable = true;
    }

    private void OnDestroy()
    {
        if (scanButton != null)
        {
            scanButton.onClick.RemoveListener(
                StartVpsScan
            );
        }
    }
}
