using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class FireMiniGame : MonoBehaviour
{
    [Header("Progress")]
    public Slider progressSlider;

    public float tapIncrease = 10f;
    public float decreaseSpeed = 8f;

    [Header("Timer")]
    public float timeLimit = 10f;
    public TMP_Text timerText;

    [Header("UI")]
    public UIButtonManager uiButtonManager;

    private float remainingTime;
    private bool isCompleted = false;

    private void OnEnable()
    {
        isCompleted = false;

        progressSlider.minValue = 0f;
        progressSlider.maxValue = 100f;
        progressSlider.value = 0f;

        remainingTime = timeLimit;
        UpdateTimerText();
    }

    void Update()
    {
        if (isCompleted)
            return;

        // 시간 감소
        remainingTime -= Time.deltaTime;

        if (remainingTime < 0f)
            remainingTime = 0f;

        UpdateTimerText();

        // 진행률 자동 감소
        progressSlider.value -= decreaseSpeed * Time.deltaTime;

        progressSlider.value = Mathf.Clamp(
            progressSlider.value,
            0f,
            100f
        );

        // 10초가 끝나면 결과 판정
        if (remainingTime <= 0f)
        {
            FinishGame();
        }
    }

    public void TapWater()
    {
        if (isCompleted)
            return;

        progressSlider.value += tapIncrease;

        progressSlider.value = Mathf.Clamp(
            progressSlider.value,
            0f,
            100f
        );

        // 100% 달성하면 즉시 엔딩 1
        if (progressSlider.value >= 100f)
        {
            FinishGame();
        }
    }

    private void UpdateTimerText()
    {
        if (timerText != null)
        {
            timerText.text = Mathf.CeilToInt(remainingTime).ToString();
        }
    }

    private void FinishGame()
    {
        if (isCompleted)
            return;

        isCompleted = true;

        float finalProgress = progressSlider.value;

        // 100% 성공
        if (finalProgress >= 100f)
        {
            uiButtonManager.OpenEndingPanel1();
        }
        // 50% 이상
        else if (finalProgress >= 50f)
        {
            uiButtonManager.OpenEndingPanel2();
        }
        // 50% 미만
        else
        {
            uiButtonManager.OpenEndingPanel3();
        }
    }
}