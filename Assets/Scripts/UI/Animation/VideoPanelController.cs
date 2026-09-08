using UnityEngine;
using UnityEngine.UI;
using System.Collections;

public class VideoPanelController : MonoBehaviour
{
    public Image fadeImage;

    [Header("Fade Settings")]
    public float fadeInDuration = 3f;
    public float fadeOutDuration = 2f;
    public float nextPanelFadeInDuration = 0.5f;

    private Coroutine fadeCoroutine;

    void Start()
    {
        SetAlpha(1f);
    }

    // 영상 켜기 전에 무조건 검정
    public void ForceBlack()
    {
        StopCurrentFade();
        SetAlpha(1f);
    }

    // 영상 시작 후 검정 → 투명
    public void StartFadeIn()
    {
        StopCurrentFade();
        fadeCoroutine = StartCoroutine(
            FadeTo(0f, fadeInDuration)
        );
    }

    // 영상 끝부분 투명 → 검정
    public void StartFadeOut()
    {
        StopCurrentFade();
        fadeCoroutine = StartCoroutine(
            FadeTo(1f, fadeOutDuration)
        );
    }

    public void ChangePanel(
        GameObject currentPanel,
        GameObject nextPanel)
    {
        StopCurrentFade();

        SetAlpha(1f);

        currentPanel.SetActive(false);
        nextPanel.SetActive(true);

        fadeCoroutine = StartCoroutine(
            FadeTo(0f, nextPanelFadeInDuration)
        );
    }

    IEnumerator FadeTo(float targetAlpha, float duration)
    {
        float startAlpha = fadeImage.color.a;
        float time = 0f;

        while (time < duration)
        {
            time += Time.deltaTime;

            float t = Mathf.Clamp01(time / duration);

            SetAlpha(
                Mathf.Lerp(startAlpha, targetAlpha, t)
            );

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
        if (fadeImage == null)
            return;

        Color c = fadeImage.color;
        c.a = alpha;
        fadeImage.color = c;
    }
}