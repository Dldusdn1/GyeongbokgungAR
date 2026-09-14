using UnityEngine;
using UnityEngine.Video;
using UnityEngine.Events;
using System.Collections;

public class VideoEndTrigger : MonoBehaviour
{
    [Header("Video")]
    public VideoPlayer videoPlayer;

    [Header("Transition")]
    public VideoPanelController transitionManager;

    [Header("Panels")]
    public GameObject currentPanel;
    public UnityEvent onOpenNextPanel; // GameObject nextPanel 대신

    [Header("Video Settings")]
    public double startTime = 0.7;
    public float fadeBeforeEnd = 2f;

    private bool fadeStarted = false;

    void OnEnable()
    {
        fadeStarted = false;
        if (videoPlayer == null || transitionManager == null) return;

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
        videoPlayer.Stop();
        videoPlayer.Prepare();
        while (!videoPlayer.isPrepared) yield return null;

        videoPlayer.time = startTime;
        yield return null;
        yield return null;

        videoPlayer.Play();
        while (!videoPlayer.isPlaying) yield return null;

        transitionManager.StartFadeIn();

        while (videoPlayer.isPlaying)
        {
            double remaining = videoPlayer.length - videoPlayer.time;
            if (!fadeStarted && remaining <= fadeBeforeEnd)
            {
                fadeStarted = true;
                transitionManager.StartFadeOut();
            }
            yield return null;
        }
    }

    void OnVideoFinished(VideoPlayer vp)
    {
        transitionManager.ChangePanel(currentPanel, onOpenNextPanel);
    }
}