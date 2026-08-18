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

    public bool CompletionForwardingSupported => false;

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

        Debug.LogWarning(
            "[Sajeongjeon Adapter] Puzzle loading is connected, but completion forwarding " +
            "is pending an official puzzle completion event.",
            this
        );
    }
}
