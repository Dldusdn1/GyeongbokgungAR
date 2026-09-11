using System;
using TMPro;
using UnityEngine;
using UnityEngine.Localization;

/// <summary>
/// Map-scene UI bridge for the arrival-to-AR handoff. It owns only the small
/// arrival panel; navigation, VPS, and puzzle behavior remain in their services.
/// </summary>
public sealed class MapArrivalScanController : MonoBehaviour
{
    [Serializable]
    public sealed class PlaceDialogue
    {
        public string placeId;
        public LocalizedString[] lines;
    }

    [SerializeField] private NavigationModeCoordinator coordinator;
    [SerializeField] private NavigationManager navigationManager;
    // Kept only for existing Test_AR_UI serialization compatibility while the
    // temporary smoke-test host remains in the scene. It is no longer invoked.
    [SerializeField] private MainScenePuzzleHost puzzleHost;
    [SerializeField] private GameObject mapPanel;
    [SerializeField] private GameObject panel;
    [SerializeField] private TMP_Text placeNameText;
    [SerializeField] private TestArVpsEncounterCoordinator vpsEncounterCoordinator;

    [Header("Arrival Dialogue (Haechi, on ExplainPanel)")]
    [SerializeField] private ExplainPanelDialoguePlayer dialoguePlayer;
    [SerializeField] private GameObject startArScanButton;    // 기존 버튼, OnClick=StartArScan 그대로 유지
    [SerializeField] private GameObject chatWithHaechiButton; // 복제한 버튼, OnClick=OnChatWithHaechiClicked
    [SerializeField] private PlaceDialogue[] arrivalDialogues;

    private string arrivedPlaceId;
    private bool puzzleStartRequested;
    private bool arrivalDialoguePlayed;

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
        if (panel == null || puzzleStartRequested || string.IsNullOrWhiteSpace(placeId))
        {
            return;
        }

        arrivedPlaceId = placeId;
        arrivalDialoguePlayed = false;
        if (mapPanel != null) mapPanel.SetActive(false);
        if (placeNameText != null) placeNameText.text = FindPlaceDisplayName(placeId);
        UpdateArrivalButtons();
        panel.transform.SetAsLastSibling();
        panel.SetActive(true);
    }

    /// <summary>
    /// ChatWithHaechiButton의 OnClick에 연결. 도착 장소의 해치 대사를
    /// ExplainPanel에서 재생하고, 끝나면 OnArrivalDialogueComplete가 실행된다.
    /// </summary>
    public void OnChatWithHaechiClicked()
    {
        LocalizedString[] lines = FindArrivalDialogue(arrivedPlaceId);
        if (lines == null || lines.Length == 0 || dialoguePlayer == null)
        {
            arrivalDialoguePlayed = true;
            UpdateArrivalButtons();
            return;
        }

        if (panel != null) panel.SetActive(false);
        dialoguePlayer.Play(lines, OnArrivalDialogueComplete);
    }

    private void OnArrivalDialogueComplete()
    {
        arrivalDialoguePlayed = true;
        UpdateArrivalButtons();

        if (panel != null)
        {
            panel.transform.SetAsLastSibling();
            panel.SetActive(true);
        }
    }

    private void UpdateArrivalButtons()
    {
        if (chatWithHaechiButton != null) chatWithHaechiButton.SetActive(!arrivalDialoguePlayed);
        if (startArScanButton != null) startArScanButton.SetActive(arrivalDialoguePlayed);
    }

    private LocalizedString[] FindArrivalDialogue(string placeId)
    {
        if (arrivalDialogues == null) return null;

        foreach (PlaceDialogue entry in arrivalDialogues)
        {
            if (entry != null && entry.placeId == placeId) return entry.lines;
        }

        return null;
    }

    public void StartArScan()
    {
        if (puzzleStartRequested ||
            coordinator == null ||
            coordinator.Mode != IntegrationMode.ArrivalReady ||
            string.IsNullOrWhiteSpace(arrivedPlaceId))
        {
            return;
        }

        if (!ExplorationSession.Instance.SelectPlace(arrivedPlaceId))
        {
            return;
        }

        puzzleStartRequested = true;
        if (panel != null) panel.SetActive(false);

        if (vpsEncounterCoordinator == null ||
            !vpsEncounterCoordinator.BeginVpsScan(arrivedPlaceId))
        {
            puzzleStartRequested = false;
            ExplorationSession.Instance.CompleteSelectedPlace(arrivedPlaceId);
            RestoreAfterVps(
                arrivedPlaceId,
                "VPS 스캔을 시작할 수 없습니다. 다시 시도해 주세요."
            );
        }
    }

    public void CancelArrival()
    {
        arrivedPlaceId = null;
        panel.SetActive(false);
        coordinator?.CancelNavigation();
        if (mapPanel != null) mapPanel.SetActive(true);
    }

    public void RestoreAfterVps(string placeId, string message)
    {
        puzzleStartRequested = false;
        arrivedPlaceId = placeId;
        if (mapPanel != null) mapPanel.SetActive(false);
        if (placeNameText != null)
        {
            placeNameText.text = $"{FindPlaceDisplayName(placeId)}\n{message}";
        }

        UpdateArrivalButtons();

        if (panel != null)
        {
            panel.transform.SetAsLastSibling();
            panel.SetActive(true);
        }
    }

    public void CompleteVps(string completedPlaceId)
    {
        puzzleStartRequested = false;
        arrivedPlaceId = null;
        if (panel != null) panel.SetActive(false);
        coordinator?.CancelNavigation();
        if (mapPanel != null) mapPanel.SetActive(true);
        ExplorationSession.Instance.CompleteSelectedPlace(completedPlaceId);
    }


    private string FindPlaceDisplayName(string placeId)
    {
        if (navigationManager?.PlaceCatalog?.Places != null)
        {
            foreach (IntegrationPlaceDefinition place in navigationManager.PlaceCatalog.Places)
            {
                if (place != null && place.PlaceId == placeId) return place.DisplayName;
            }
        }

        return placeId;
    }

}