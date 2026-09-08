using UnityEngine;

public sealed class SajeongjeonViewpointIntegrationAdapter : MonoBehaviour
{
    [SerializeField] private EncounterLifecycle lifecycle;
    [SerializeField] private ViewpointPuzzleController puzzleManager;

    private bool listenerRegistered;
    private bool completionForwarded;

    private void Awake()
    {
        if (puzzleManager != null && lifecycle != null)
        {
            return;
        }

        Debug.LogError("[Sajeongjeon Viewpoint Adapter] Required reference is missing.", this);
        enabled = false;
    }

    private void OnEnable()
    {
        if (puzzleManager == null || listenerRegistered)
        {
            return;
        }

        puzzleManager.onPuzzleCleared.AddListener(HandlePuzzleCleared);
        listenerRegistered = true;
    }

    private void OnDisable()
    {
        if (puzzleManager == null || !listenerRegistered)
        {
            return;
        }

        puzzleManager.onPuzzleCleared.RemoveListener(HandlePuzzleCleared);
        listenerRegistered = false;
    }

    public void FailPuzzle()
    {
        lifecycle?.Fail();
    }

    public void ReportWrongAnswer()
    {
        lifecycle?.ReportWrongAnswer();
    }

    private void HandlePuzzleCleared()
    {
        if (completionForwarded || lifecycle == null)
        {
            return;
        }

        completionForwarded = true;
        PalacePuzzleRuntimeFeedback.ReportCompletion(
            PalacePuzzleSite.Sajeongjeon,
            puzzleManager.onPuzzleCleared,
            this);
        lifecycle.Complete();
    }
}
