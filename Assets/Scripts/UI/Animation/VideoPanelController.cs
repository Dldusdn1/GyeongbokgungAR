using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Events;
using System.Collections;

public class VideoPanelController : MonoBehaviour
{
    public Image fadeImage;

    [Header("Fade Settings")]
    public float fadeInDuration = 3f;
    public float fadeOutDuration = 2f;
    public float nextPanelFadeInDuration = 0.5f;

    private Coroutine fadeCoroutine;

    void Start() => SetAlpha(1f);

    public void ForceBlack()
    {
        StopCurrentFade();
        SetAlpha(1f);
    }

    public void StartFadeIn()
    {
        StopCurrentFade();
        fadeCoroutine = StartCoroutine(FadeTo(0f, fadeInDuration));
    }

    public void StartFadeOut()
    {
        StopCurrentFade();
        fadeCoroutine = StartCoroutine(FadeTo(1f, fadeOutDuration));
    }

    // currentPanel을 끄고, onOpenNextPanel로 다음 패널을 열게 한 뒤 페이드
    public void ChangePanel(GameObject currentPanel, UnityEvent onOpenNextPanel)
    {
        StopCurrentFade();
        SetAlpha(1f);

        currentPanel.SetActive(false);
        onOpenNextPanel?.Invoke();

        fadeCoroutine = StartCoroutine(FadeTo(0f, nextPanelFadeInDuration));
    }

    IEnumerator FadeTo(float targetAlpha, float duration)
    {
        float startAlpha = fadeImage.color.a;
        float time = 0f;

        while (time < duration)
        {
            time += Time.deltaTime;
            SetAlpha(Mathf.Lerp(startAlpha, targetAlpha, Mathf.Clamp01(time / duration)));
            yield return null;
        }

        SetAlpha(targetAlpha);
        fadeCoroutine = null;
    }

    void StopCurrentFade()
    {
        if (fadeCoroutine != null)
        {
            StopCoroutine(fadeCoroutine);
            fadeCoroutine = null;
        }
    }

    void SetAlpha(float alpha)
    {
        if (fadeImage == null) return;
        Color c = fadeImage.color;
        c.a = alpha;
        fadeImage.color = c;
    }
}