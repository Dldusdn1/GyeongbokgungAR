using UnityEngine;
using UnityEngine.UI;
using System.Collections;

public class FadeOutOnStart : MonoBehaviour
{
    [Header("Fade Settings")]
    public float fadeDuration = 3f; // 사라지는 데 걸리는 시간
    public float startDelay = 0f;   // 시작 전 기다리는 시간

    private Image fadeImage;

    void Awake()
    {
        fadeImage = GetComponent<Image>();
    }

    void OnEnable()
    {
        // 패널이 다시 켜져도 항상 검정부터 시작
        if (fadeImage != null)
        {
            Color color = fadeImage.color;
            color.a = 1f;
            fadeImage.color = color;
        }

        StartCoroutine(FadeOut());
    }

    IEnumerator FadeOut()
    {
        if (startDelay > 0f)
            yield return new WaitForSeconds(startDelay);

        float time = 0f;

        while (time < fadeDuration)
        {
            time += Time.deltaTime;

            float alpha = Mathf.Lerp(
                1f,
                0f,
                time / fadeDuration
            );

            Color color = fadeImage.color;
            color.a = alpha;
            fadeImage.color = color;

            yield return null;
        }

        // 완전히 투명하게
        Color finalColor = fadeImage.color;
        finalColor.a = 0f;
        fadeImage.color = finalColor;
    }
}