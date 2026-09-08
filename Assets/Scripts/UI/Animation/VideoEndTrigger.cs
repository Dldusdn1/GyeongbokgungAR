using UnityEngine;
using UnityEngine.Video;
using System.Collections;

public class VideoEndTrigger : MonoBehaviour
{
    [Header("Video")]
    public VideoPlayer videoPlayer;

    [Header("Transition")]
    public VideoPanelController transitionManager;

    [Header("Panels")]
    public GameObject currentPanel;
    public GameObject nextPanel;

    [Header("Video Settings")]
    public double startTime = 0.7;
    public float fadeBeforeEnd = 2f;

    private bool fadeStarted = false;

    void OnEnable()
    {
        fadeStarted = false;

        if (videoPlayer == null ||
            transitionManager == null)
            return;

        // ★ 제일 먼저 화면부터 검정으로 덮음
        transitionManager.ForceBlack();

        videoPlayer.playOnAwake = false;
        videoPlayer.isLooping = false;

        videoPlayer.loopPointReached += OnVideoFinished;

        StartCoroutine(PlayRoutine());
    }

    void OnDisable()
    {
        if (videoPlayer != null)
            videoPlayer.loopPointReached -= OnVideoFinished;
    }

    IEnumerator PlayRoutine()
    {
        // 기존 재생 완전히 정지
        videoPlayer.Stop();

        // 영상 준비
        videoPlayer.Prepare();

        while (!videoPlayer.isPrepared)
            yield return null;

        // ★ 앞부분 건너뛰기
        videoPlayer.time = startTime;

        // Seek가 적용될 시간을 조금 줌
        yield return null;
        yield return null;

        // 영상 재생
        videoPlayer.Play();

        while (!videoPlayer.isPlaying)
            yield return null;

        // ★ 이제서야 검정을 서서히 없앰
        transitionManager.StartFadeIn();

        while (videoPlayer.isPlaying)
        {
            double remaining =
                videoPlayer.length - videoPlayer.time;

            if (!fadeStarted &&
                remaining <= fadeBeforeEnd)
            {
                fadeStarted = true;

                transitionManager.StartFadeOut();
            }

            yield return null;
        }
    }

    void OnVideoFinished(VideoPlayer vp)
    {
        transitionManager.ChangePanel(
            currentPanel,
            nextPanel
        );
    }
}