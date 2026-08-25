using TMPro;
using UnityEngine;
using UnityEngine.UI;

public sealed class SajeongjeonIntegrationAdapter : MonoBehaviour
{
    [SerializeField] private EncounterLifecycle lifecycle;
    [SerializeField] private SajeongjeonManager puzzleManager;
    [SerializeField] private GameObject puzzleCanvas;
    [SerializeField] private TMP_InputField answerInputField;
    [SerializeField] private Button submitButton;

    public bool CompletionForwardingSupported => true;

    private bool listenerRegistered;
    private bool completionForwarded;

    private void Awake()
    {
        if (puzzleManager == null || lifecycle == null || puzzleCanvas == null ||
            answerInputField == null || submitButton == null)
        {
            Debug.LogError("[Sajeongjeon Adapter] Required reference is missing.", this);
            enabled = false;
            return;
        }

        puzzleManager.puzzleCanvas = puzzleCanvas;
        puzzleManager.answerInputField = answerInputField;
        puzzleManager.submitButton = submitButton;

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

    private void HandlePuzzleCleared()
    {
        if (completionForwarded || lifecycle == null)
        {
            return;
        }

        completionForwarded = true;
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        Debug.Log(
            $"[Sajeongjeon Adapter DEV] HandlePuzzleCleared entered. " +
            $"lifecycle IsRunning={lifecycle.IsRunning}, IsFinished={lifecycle.IsFinished}",
            this);
        Debug.Log("[Sajeongjeon Adapter DEV] EncounterLifecycle.Complete() is about to run.", this);
#endif
        lifecycle.Complete();
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        Debug.Log(
            $"[Sajeongjeon Adapter DEV] EncounterLifecycle.Complete() returned. " +
            $"lifecycle IsRunning={lifecycle.IsRunning}, IsFinished={lifecycle.IsFinished}",
            this);
#endif
    }
}
