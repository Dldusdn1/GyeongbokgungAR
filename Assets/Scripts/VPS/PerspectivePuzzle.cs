using UnityEngine;
using UnityEngine.Events;

public sealed class PerspectivePuzzle : MonoBehaviour
{
    [Header("정렬 기준점")]
    [Tooltip("각 파편의 AlignmentPoint를 순서대로 등록합니다.")]
    [SerializeField] private Transform[] alignmentPoints;

    [Header("완성 결과")]
    [SerializeField] private GameObject[] fragments;
    [SerializeField] private GameObject completedVisual;

    [Header("판정 설정")]
    [Tooltip("화면에서 기준점들이 이 거리 이하로 모이면 정렬된 것으로 판단합니다.")]
    [SerializeField] private float maxViewportDistance = 0.035f;

    [Tooltip("정답 상태를 유지해야 하는 시간")]
    [SerializeField] private float requiredHoldSeconds = 0.8f;

    [Header("완료 이벤트")]
    [SerializeField] private UnityEvent onSolved;

    private Camera arCamera;

    private float holdTime;
    private bool solved;
    private bool wasAligned;

    private void Start()
    {
        arCamera = Camera.main;

        if (arCamera == null)
        {
            Debug.LogError(
                "[Perspective Puzzle] Main Camera를 찾지 못했습니다.",
                this
            );

            enabled = false;
            return;
        }

        if (alignmentPoints == null ||
            alignmentPoints.Length < 2)
        {
            Debug.LogError(
                "[Perspective Puzzle] AlignmentPoint가 부족합니다.",
                this
            );

            enabled = false;
            return;
        }

        if (completedVisual != null)
        {
            completedVisual.SetActive(false);
        }
    }

    private void Update()
    {
        if (solved)
        {
            return;
        }

        bool aligned = CheckAlignment();

        if (aligned)
        {
            if (!wasAligned)
            {
                Debug.Log(
                    "[Perspective Puzzle] " +
                    "파편이 정렬되고 있습니다."
                );
            }

            holdTime += Time.deltaTime;

            if (holdTime >= requiredHoldSeconds)
            {
                CompletePuzzle();
            }
        }
        else
        {
            holdTime = 0f;
        }

        wasAligned = aligned;
    }

    private bool CheckAlignment()
    {
        Vector3 firstViewport =
            arCamera.WorldToViewportPoint(
                alignmentPoints[0].position
            );

        // 카메라 뒤에 있으면 실패
        if (firstViewport.z <= 0f)
        {
            return false;
        }

        Vector2 reference =
            new Vector2(
                firstViewport.x,
                firstViewport.y
            );

        for (int i = 1; i < alignmentPoints.Length; i++)
        {
            Vector3 viewport =
                arCamera.WorldToViewportPoint(
                    alignmentPoints[i].position
                );

            if (viewport.z <= 0f)
            {
                return false;
            }

            Vector2 current =
                new Vector2(
                    viewport.x,
                    viewport.y
                );

            float distance =
                Vector2.Distance(reference, current);

            if (distance > maxViewportDistance)
            {
                return false;
            }
        }

        return true;
    }

    private void CompletePuzzle()
    {
        solved = true;

        foreach (GameObject fragment in fragments)
        {
            if (fragment != null)
            {
                fragment.SetActive(false);
            }
        }

        if (completedVisual != null)
        {
            completedVisual.SetActive(true);
        }

        Debug.Log(
            "[Perspective Puzzle] 근정전 퍼즐 클리어!"
        );

        onSolved?.Invoke();
    }
}