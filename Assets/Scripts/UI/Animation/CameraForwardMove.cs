using System.Collections;
using UnityEngine;

public class CameraForwardMove : MonoBehaviour
{
    [Header("Z축 이동 설정")]
    [SerializeField] private float startZ = -15f;
    [SerializeField] private float endZ = 10f;
    [SerializeField] private float moveDuration = 5f;

    [Header("시작 지연")]
    [SerializeField] private float startDelay = 0f;

    private IEnumerator Start()
    {
        if (ExplorationSession.Instance.HasPlayedIntro)
        {
            Vector3 returnPosition = transform.localPosition;
            returnPosition.z = endZ;
            transform.localPosition = returnPosition;
            yield break;
        }

        Vector3 startPosition = transform.localPosition;
        startPosition.z = startZ;
        transform.localPosition = startPosition;

        if (startDelay > 0f)
            yield return new WaitForSeconds(startDelay);

        Vector3 endPosition = startPosition;
        endPosition.z = endZ;

        float elapsed = 0f;

        while (elapsed < moveDuration)
        {
            elapsed += Time.deltaTime;

            float progress = Mathf.Clamp01(elapsed / moveDuration);
            float easedProgress = Mathf.SmoothStep(0f, 1f, progress);

            transform.localPosition = Vector3.Lerp(
                startPosition,
                endPosition,
                easedProgress
            );

            yield return null;
        }

        transform.localPosition = endPosition;
        ExplorationSession.Instance.MarkIntroPlayed();
    }
}