using UnityEngine;

public sealed class ExplorationSession : MonoBehaviour
{
    private static ExplorationSession instance;

    public static ExplorationSession Instance
    {
        get
        {
            if (instance != null) return instance;

            GameObject root = new(nameof(ExplorationSession));
            instance = root.AddComponent<ExplorationSession>();
            return instance;
        }
    }

    public bool HasPlayedIntro { get; private set; }
    public string SelectedPlaceId { get; private set; }

    private void Awake()
    {
        if (instance != null && instance != this)
        {
            Destroy(gameObject);
            return;
        }

        instance = this;
        DontDestroyOnLoad(gameObject);
    }

    public void MarkIntroPlayed() => HasPlayedIntro = true;

    public bool SelectPlace(string placeId)
    {
        if (string.IsNullOrWhiteSpace(placeId)) return false;
        SelectedPlaceId = placeId;
        return true;
    }

    public void CompleteSelectedPlace(string placeId)
    {
        if (SelectedPlaceId == placeId) SelectedPlaceId = null;
    }
}
