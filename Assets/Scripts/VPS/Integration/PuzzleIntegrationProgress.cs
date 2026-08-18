using System;
using UnityEngine;

public sealed class PuzzleIntegrationProgress : MonoBehaviour
{
    private const string KeyPrefix = "VpsPuzzleIntegration.Completed.";

    public event Action<string> PlaceCompleted;

    public bool IsCompleted(string placeId)
    {
        return !string.IsNullOrWhiteSpace(placeId) &&
               PlayerPrefs.GetInt(KeyPrefix + placeId, 0) == 1;
    }

    public void MarkCompleted(string placeId)
    {
        if (string.IsNullOrWhiteSpace(placeId) || IsCompleted(placeId))
        {
            return;
        }

        PlayerPrefs.SetInt(KeyPrefix + placeId, 1);
        PlayerPrefs.Save();
        PlaceCompleted?.Invoke(placeId);
    }
}
