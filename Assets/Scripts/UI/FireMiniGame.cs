using UnityEngine;
using UnityEngine.UI;
using System.Collections;

public class FireMiniGame : MonoBehaviour
{
    public Slider progressSlider;

    public float tapIncrease = 10f;
    public float decreaseSpeed = 8f;

    public UIButtonManager uiButtonManager;

    public GameObject successText;

    private bool isCompleted = false;

    void Start()
    {
        progressSlider.minValue = 0f;
        progressSlider.maxValue = 100f;
        progressSlider.value = 0f;

        successText.SetActive(false);
    }

    void Update()
    {
        if (isCompleted)
            return;

        progressSlider.value -= decreaseSpeed * Time.deltaTime;

        progressSlider.value = Mathf.Clamp(
            progressSlider.value,
            0f,
            100f
        );
    }

    public void TapWater()
    {
        if (isCompleted)
            return;

        progressSlider.value += tapIncrease;

        if (progressSlider.value >= 100f)
        {
            progressSlider.value = 100f;
            StartCoroutine(CompleteGame());
        }
    }

    private IEnumerator CompleteGame()
    {
        isCompleted = true;

        // SUCCESS! 표시
        successText.SetActive(true);

        // 2초 기다리기
        yield return new WaitForSeconds(2f);

        // 엔딩 화면으로 이동
        uiButtonManager.OpenEndingPanel1();
    }
}