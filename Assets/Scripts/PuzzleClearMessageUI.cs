using System.Collections;
using UnityEngine;
using TMPro;

public class PuzzleClearMessageUI : MonoBehaviour
{
    public GameObject messagePanel;
    public TMP_Text messageText;
    public float displayTime = 2f;

    private Coroutine hideCoroutine;

    public void ShowGyeonghoeruMessage()
    {
        ShowMessage("거대한 열기가 이 주변을 피해 배회하고 있다...");
    }

    public void ShowGeunjeongjeonMessage()
    {
        ShowMessage("붉은 기운이 다시 요동치고 있다...");
    }

    public void ShowSajeongjeonMessage()
    {
        ShowMessage("메마른 재 냄새가 진동한다...");
    }

    private void ShowMessage(string message)
    {
        Debug.Log("문구 표시 함수 실행");
        messageText.text = message;
        messagePanel.SetActive(true);

        if (hideCoroutine != null)
        {
            StopCoroutine(hideCoroutine);
        }

        hideCoroutine = StartCoroutine(HideMessage());
    }

    private IEnumerator HideMessage()
    {
        Debug.Log("2초 카운트 시작");
        yield return new WaitForSecondsRealtime(displayTime);
        Debug.Log("문구 숨김 함수 실행");
        messagePanel.SetActive(false);
        hideCoroutine = null;
    }
}