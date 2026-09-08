using UnityEngine;
using UnityEngine.Events;

public class ViewpointPuzzleController : MonoBehaviour
{
    [Header("타겟 및 카메라 세팅")]
    public Transform targetViewPoint; // 정답 판정이 되는 가상의 목표 위치/각도 Transform
    private Transform arCameraTransform; 
    public MissionProgressUI missionProgressUI;

    public UnityEvent onPuzzleCleared;

    [Header("판정 오차 범위")]
    public float distanceThreshold = 0.5f; // 허용 거리 오차 (미터 단위)
    public float angleThreshold = 15.0f;   // 허용 각도 오차 (도 단위)

    [Header("클리어 유지 시간")]
    public float requiredHoldTime = 1.5f;  // 해당 시점을 유지해야 하는 시간
    private float currentHoldTime = 0f;
    private bool isCleared = false;


    void Start()
    {
        // 메인 AR 카메라 트랜스폼 캐싱
        if (Camera.main != null)
        {
            arCameraTransform = Camera.main.transform;
        }
    }

    void Update()
    {
        if (isCleared || arCameraTransform == null) return;

        // 1. 현재 카메라와 목표 지점 간의 거리 및 각도 차이 계산
        float currentDistance = Vector3.Distance(arCameraTransform.position, targetViewPoint.position);
        float currentAngle = Quaternion.Angle(arCameraTransform.rotation, targetViewPoint.rotation);

        Debug.Log($"[퍼즐 추적] 남은 거리: {currentDistance:F2}m / 남은 각도: {currentAngle:F2}도");

        // 2. 오차 범위 내에 들어왔는지 판정
        if (currentDistance <= distanceThreshold && currentAngle <= angleThreshold)
        {
            currentHoldTime += Time.deltaTime; // 타이머 증가

            // 3. 목표 시간 도달 시 미션 클리어 처리
            if (currentHoldTime >= requiredHoldTime)
            {
                MissionComplete();
            }
        }
        else
        {
            currentHoldTime = 0f; // 범위를 벗어나면 타이머 초기화
        }
    }

    private void MissionComplete()
    {
        isCleared = true;
        Debug.Log("근정전 퍼즐 클리어! 조각들이 맞춰졌습니다.");
        onPuzzleCleared?.Invoke();
        if (missionProgressUI != null)
        {
            missionProgressUI.CompleteGeunjeongjeon();
        }
        // TODO: 역사 도감 해금, 수호령 대화 호출, 다음 퀘스트(사정전) 안내 로직 연결
    }
}
