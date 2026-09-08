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
        PuzzleClearMessageUI clearMessage = Object.FindFirstObjectByType<PuzzleClearMessageUI>(
            FindObjectsInactive.Include);

        if (missionProgress == null)
        {
            Debug.LogWarning("[Puzzle Feedback] MissionProgressUI was not found in the active scene.", context);
        }
        else
        {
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

        if (clearMessage == null || HasPersistentClearMessageListener(sourceEvent, clearMessage, site))
        {
            return;
        }

        switch (site)
        {
            case PalacePuzzleSite.Geunjeongjeon:
                clearMessage.ShowGeunjeongjeonMessage();
                break;
            case PalacePuzzleSite.Sajeongjeon:
                clearMessage.ShowSajeongjeonMessage();
                break;
            case PalacePuzzleSite.Gyeonghoeru:
                clearMessage.ShowGyeonghoeruMessage();
                break;
        }
    }

    private static bool HasPersistentClearMessageListener(
        UnityEvent sourceEvent,
        PuzzleClearMessageUI target,
        PalacePuzzleSite site)
    {
        if (sourceEvent == null)
        {
            return false;
        }

        string expectedMethod = site switch
        {
            PalacePuzzleSite.Geunjeongjeon => nameof(PuzzleClearMessageUI.ShowGeunjeongjeonMessage),
            PalacePuzzleSite.Sajeongjeon => nameof(PuzzleClearMessageUI.ShowSajeongjeonMessage),
            _ => nameof(PuzzleClearMessageUI.ShowGyeonghoeruMessage)
        };

        for (int index = 0; index < sourceEvent.GetPersistentEventCount(); index++)
        {
            if (sourceEvent.GetPersistentTarget(index) == target &&
                sourceEvent.GetPersistentMethodName(index) == expectedMethod)
            {
                return true;
            }
        }

        return false;
    }
}
