using UnityEngine;
using UnityEngine.SceneManagement;

public sealed class PuzzleSceneSessionBootstrapper : MonoBehaviour
{
    private const string PuzzleSceneName = "VpsPuzzleIntegration";

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void CreateForPuzzleScene()
    {
        if (SceneManager.GetActiveScene().name != PuzzleSceneName ||
            FindFirstObjectByType<PuzzleSceneSessionBootstrapper>() != null) return;

        new GameObject(nameof(PuzzleSceneSessionBootstrapper))
            .AddComponent<PuzzleSceneSessionBootstrapper>();
    }

    private void Start()
    {
        string placeId = ExplorationSession.Instance.SelectedPlaceId;
        PuzzleIntegrationFlow flow = FindFirstObjectByType<PuzzleIntegrationFlow>();
        if (string.IsNullOrWhiteSpace(placeId) || flow == null || !flow.PreparePlace(placeId))
        {
            Debug.LogWarning("[Puzzle Session] A valid selected place is required before entering the AR scene.", this);
        }
    }
}
