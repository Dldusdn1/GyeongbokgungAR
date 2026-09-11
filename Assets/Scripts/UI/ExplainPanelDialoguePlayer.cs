using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Localization;

/// <summary>
/// ExplainPanel의 UI(대사 텍스트, Next/Start 버튼)를 소유하고 임의의 대사
/// 시퀀스를 재생하는 공용 컴포넌트. 호출자(튜토리얼/도착/엔딩)는 서로 모르고
/// 이 컴포넌트의 Play()만 호출한다.
/// </summary>
public class ExplainPanelDialoguePlayer : MonoBehaviour
{
    [Header("UI")]
    [SerializeField] private GameObject panelRoot;
    [SerializeField] private TMP_Text dialogueText;
    [SerializeField] private TMP_Text buttonText;
    [SerializeField] private Button nextButton;

    [Header("Button Labels")]
    [SerializeField] private LocalizedString nextText;
    [SerializeField] private LocalizedString startText;

    private LocalizedString[] lines;
    private int currentIndex;
    private Action onComplete;
    private Action<int> onIndexShown;
    private bool isPlaying;

    private void Awake()
    {
        nextButton.onClick.AddListener(HandleNextClicked);
    }

    /// <param name="sequence">순서대로 보여줄 대사</param>
    /// <param name="completion">마지막 줄까지 넘기면 호출됨</param>
    /// <param name="onLineShown">
    /// 선택. 줄이 바뀔 때마다 현재 인덱스를 알려줌 (예: 튜토리얼의 화마/빙마
    /// 이미지처럼 특정 줄에서만 보여줄 게 있을 때 사용)
    /// </param>
    public void Play(LocalizedString[] sequence, Action completion, Action<int> onLineShown = null)
    {
        if (sequence == null || sequence.Length == 0)
        {
            completion?.Invoke();
            return;
        }

        lines = sequence;
        onComplete = completion;
        onIndexShown = onLineShown;
        currentIndex = 0;
        isPlaying = true;

        if (panelRoot != null) 
        {
            panelRoot.transform.SetAsLastSibling();
            panelRoot.SetActive(true);
        }
        ShowLine();
    }

    private void ShowLine()
    {
        dialogueText.text = lines[currentIndex].GetLocalizedString();
        buttonText.text = currentIndex == lines.Length - 1
            ? startText.GetLocalizedString()
            : nextText.GetLocalizedString();
        onIndexShown?.Invoke(currentIndex);
    }

    private void HandleNextClicked()
    {
        if (!isPlaying) return;

        if (currentIndex < lines.Length - 1)
        {
            currentIndex++;
            ShowLine();
            return;
        }

        isPlaying = false;
        if (panelRoot != null) panelRoot.SetActive(false);

        Action callback = onComplete;
        onComplete = null;
        onIndexShown = null;
        callback?.Invoke();
    }
}