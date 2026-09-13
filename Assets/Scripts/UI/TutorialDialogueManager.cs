using System.Collections;
using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.Localization.Settings;

public class TutorialDialogueManager : MonoBehaviour
{
    [SerializeField] private ExplainPanelDialoguePlayer dialoguePlayer;
    [SerializeField] private LocalizedString[] dialogues;
    [SerializeField] private UIButtonManager uiButtonManager;

    // 부팅 시 자동 실행하지 않는다. UIButtonManager.OpenExplainPanel()이
    // ExplainPanel을 실제로 여는 시점에 이 메서드를 호출해서 시작한다.
    public void BeginTutorial()
    {
        StartCoroutine(BeginTutorialRoutine());
    }

    private IEnumerator BeginTutorialRoutine()
    {
        yield return LocalizationSettings.InitializationOperation;
        dialoguePlayer.Play(dialogues, HandleTutorialComplete);
    }

    private void HandleTutorialComplete()
    {
        uiButtonManager.OpenMainPanel();
    }
}