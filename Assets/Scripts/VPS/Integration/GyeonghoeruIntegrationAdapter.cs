using System.Collections;
using UnityEngine;
using UnityEngine.UI;

public sealed class GyeonghoeruIntegrationAdapter : MonoBehaviour
{
    [SerializeField] private EncounterLifecycle lifecycle;
    [SerializeField] private GyeonghoeruPuzzleManager puzzleManager;
    [SerializeField] private Slider progressGauge;
    [SerializeField] private GameObject puzzleCanvas;
    [SerializeField, Min(0f)] private float completionDelaySeconds = 5f;

    private bool listenerRegistered;
    private bool completionForwarded;

    private void Awake()
    {
        if (puzzleManager == null || lifecycle == null ||
            progressGauge == null || puzzleCanvas == null)
        {
            Debug.LogError("[Gyeonghoeru Adapter] Required reference is missing.", this);
            enabled = false;
            return;
        }

        puzzleManager.progressGauge = progressGauge;
        puzzleCanvas.SetActive(true);
        puzzleManager.gameObject.SetActive(true);
    }

    private void OnEnable()
    {
        if (puzzleManager != null && !listenerRegistered)
        {
            puzzleManager.onPuzzleCleared.AddListener(HandlePuzzleCleared);
            listenerRegistered = true;
        }
    }

    private void OnDisable()
    {
        if (puzzleManager != null && listenerRegistered)
        {
            puzzleManager.onPuzzleCleared.RemoveListener(HandlePuzzleCleared);
            listenerRegistered = false;
        }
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
        StartCoroutine(CompleteAfterDragonDisplay());
    }

    private IEnumerator CompleteAfterDragonDisplay()
    {
        if (completionDelaySeconds > 0f)
        {
            yield return new WaitForSeconds(completionDelaySeconds);
        }

        PalacePuzzleRuntimeFeedback.ReportCompletion(
            PalacePuzzleSite.Gyeonghoeru,
            puzzleManager.onPuzzleCleared,
            this);
        lifecycle?.Complete();
    }
}
