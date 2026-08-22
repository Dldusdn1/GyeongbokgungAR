using UnityEngine;

public sealed class GeunjeongjeonIntegrationAdapter : MonoBehaviour
{
    [SerializeField] private EncounterLifecycle lifecycle;
    [SerializeField] private ViewpointPuzzleController puzzleManager;
    [SerializeField] private Transform targetViewPoint;

    private void Awake()
    {
        if (puzzleManager == null || lifecycle == null || targetViewPoint == null)
        {
            Debug.LogError("[Geunjeongjeon Adapter] Required reference is missing.", this);
            enabled = false;
            return;
        }

        puzzleManager.targetViewPoint = targetViewPoint;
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
