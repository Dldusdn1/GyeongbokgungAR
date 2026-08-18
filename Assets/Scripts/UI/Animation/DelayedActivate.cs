//using System.Collections;
//using UnityEngine;

//public class DelayedActivate : MonoBehaviour
//{
//    [Header("활성화할 오브젝트")]
//    [SerializeField] private GameObject targetObject;

//    [Header("지연 시간(초)")]
//    [SerializeField] private float delay = 2f;

//    private IEnumerator Start()
//    {
//        if (targetObject == null)
//        {
//            Debug.LogWarning("Target Object가 지정되지 않았습니다.");
//            yield break;
//        }

//        // 시작할 때는 숨김
//        targetObject.SetActive(false);

//        // 지정한 시간만큼 대기
//        yield return new WaitForSeconds(delay);

//        // 활성화
//        targetObject.SetActive(true);
//    }
//}

using System.Collections;
using UnityEngine;

public class DelayedActivate : MonoBehaviour
{
    [Header("등장할 오브젝트")]
    [SerializeField] private GameObject targetObject;

    [Header("연출 설정")]
    [SerializeField] private float delay = 2f;
    [SerializeField] private float startHeight = 3f;
    [SerializeField] private float moveDuration = 1.5f;

    private Vector3 finalLocalPosition;
    private Renderer[] targetRenderers;

    private IEnumerator Start()
    {
        if (targetObject == null)
        {
            Debug.LogWarning("Target Object가 지정되지 않았습니다.", this);
            yield break;
        }

        Transform targetTransform = targetObject.transform;

        // 원래 배치 위치 저장
        finalLocalPosition = targetTransform.localPosition;

        // 자식까지 포함한 모든 Renderer 가져오기
        targetRenderers =
            targetObject.GetComponentsInChildren<Renderer>(true);

        // 시작할 때 화면에서 숨기기
        SetRenderersEnabled(false);

        // 위쪽 시작 위치로 이동
        targetTransform.localPosition =
            finalLocalPosition + Vector3.up * startHeight;

        // 2초 대기
        yield return new WaitForSeconds(delay);

        // 이동 시작 직전에 보이게 하기
        SetRenderersEnabled(true);

        Vector3 startPosition = targetTransform.localPosition;
        float elapsed = 0f;

        while (elapsed < moveDuration)
        {
            elapsed += Time.deltaTime;

            float progress = Mathf.Clamp01(elapsed / moveDuration);
            float easedProgress = Mathf.SmoothStep(0f, 1f, progress);

            targetTransform.localPosition = Vector3.Lerp(
                startPosition,
                finalLocalPosition,
                easedProgress
            );

            yield return null;
        }

        targetTransform.localPosition = finalLocalPosition;
    }

    private void SetRenderersEnabled(bool enabled)
    {
        foreach (Renderer targetRenderer in targetRenderers)
        {
            if (targetRenderer != null)
                targetRenderer.enabled = enabled;
        }
    }
}