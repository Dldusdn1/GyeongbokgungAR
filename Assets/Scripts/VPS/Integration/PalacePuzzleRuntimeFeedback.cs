using UnityEngine;
using UnityEngine.Events;

public enum PalacePuzzleSite
{
    Geunjeongjeon,
    Sajeongjeon,
    Gyeonghoeru
}

public static class PalacePuzzleRuntimeFeedback
{
    public static void ReportCompletion(
        PalacePuzzleSite site,
        UnityEvent sourceEvent,
        Component context)
    {
        MissionProgressUI missionProgress = Object.FindFirstObjectByType<MissionProgressUI>(
            FindObjectsInactive.Include);

        if (missionProgress == null)
        {
            Debug.LogWarning("[Puzzle Feedback] MissionProgressUI was not found in the active scene.", context);
            return;
        }

        switch (site)
        {
            case PalacePuzzleSite.Geunjeongjeon:
                missionProgress.CompleteGeunjeongjeon();
                break;
            case PalacePuzzleSite.Sajeongjeon:
                missionProgress.CompleteSajeongjeon();
                break;
            case PalacePuzzleSite.Gyeonghoeru:
                missionProgress.CompleteGyeonghoeru();
                break;
        }
    }
}