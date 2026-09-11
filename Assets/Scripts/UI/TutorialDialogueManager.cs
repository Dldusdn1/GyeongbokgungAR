using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Localization;
using UnityEngine.Localization.Settings;

public class TutorialDialogueManager : MonoBehaviour
{
    [Header("UI")]
    public TMP_Text dialogueText;
    public TMP_Text buttonText;
    public Button nextButton;

    [Header("Localized Dialogue")]
    public LocalizedString[] dialogues;
    public LocalizedString nextText;
    public LocalizedString startText;

    [Header("Panel")]
    public UIButtonManager uiButtonManager;

    [Header("Villain Images")]
    public GameObject hwamaImage;
    public GameObject bingmaImage;

    private int currentIndex = 0;

    private IEnumerator Start()
    {
        yield return LocalizationSettings.InitializationOperation;

        nextButton.onClick.AddListener(NextDialogue);

        ShowDialogue();
    }

    private void ShowDialogue()
    {
        dialogueText.text = dialogues[currentIndex].GetLocalizedString();

        // ȭ��/���� �̹��� ǥ��
        UpdateVillainImages();

        if (currentIndex == dialogues.Length - 1)
        {
            buttonText.text = startText.GetLocalizedString();
        }
        else
        {
            buttonText.text = nextText.GetLocalizedString();
        }
    }

    private void UpdateVillainImages()
    {
        // �ϴ� �� �� ����
        hwamaImage.SetActive(false);
        bingmaImage.SetActive(false);

        if (currentIndex >= 3)
        {
            hwamaImage.SetActive(true);
            bingmaImage.SetActive(true);
        }
    }

    private void NextDialogue()
    {
        if (currentIndex < dialogues.Length - 1)
        {
            currentIndex++;
            ShowDialogue();
        }
        else
        {
            nextButton.onClick.RemoveListener(NextDialogue);
            uiButtonManager.OpenMainPanel();
        }
    }
}