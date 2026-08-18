using UnityEngine;
using UnityEngine.UI;

public sealed class GyeonghoeruIntegrationAdapter : MonoBehaviour
{
    [SerializeField] private EncounterLifecycle lifecycle;
    [SerializeField] private GyeonghoeruPuzzleManager puzzleManager;
    [SerializeField] private Slider progressGauge;
    [SerializeField] private GameObject puzzleCanvas;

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
        if (puzzleManager != null)
        {
            puzzleManager.onPuzzleCleared.AddListener(HandlePuzzleCleared);
        }
    }

    private void OnDisable()
    {
        if (puzzleManager != null)
        {
            puzzleManager.onPuzzleCleared.RemoveListener(HandlePuzzleCleared);
        }
    }

    private void HandlePuzzleCleared()
    {
        lifecycle.Complete();
    }
}
