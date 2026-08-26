using UnityEngine;
using UnityEngine.SceneManagement;

public sealed class PuzzleCompletionReturnToMap : MonoBehaviour
{
    private const string PuzzleSceneName = "VpsPuzzleIntegration";
    private const string MapSceneName = "Test_AR_UI";

    private PuzzleIntegrationProgress progress;
    private bool returningToMap;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void CreateForPuzzleScene()
    {
        if (SceneManager.GetActiveScene().name != PuzzleSceneName ||
            FindFirstObjectByType<PuzzleCompletionReturnToMap>() != null) return;

        new GameObject(nameof(PuzzleCompletionReturnToMap))
            .AddComponent<PuzzleCompletionReturnToMap>();
    }

    private void Awake() => progress = FindFirstObjectByType<PuzzleIntegrationProgress>();

    private void OnEnable()
    {
        if (progress != null) progress.PlaceCompleted += ReturnToMap;
    }

    private void OnDisable()
    {
        if (progress != null) progress.PlaceCompleted -= ReturnToMap;
    }

    private void ReturnToMap(string completedPlaceId)
    {
        if (returningToMap) return;

        returningToMap = true;
        ExplorationSession.Instance.CompleteSelectedPlace(completedPlaceId);
        SceneManager.LoadScene(MapSceneName);
    }
}
