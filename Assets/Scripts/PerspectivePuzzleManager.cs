using UnityEngine;
using UnityEngine.Events;

public class PerspectivePuzzleManager : MonoBehaviour
{
    [Header("퍼즐 판정 설정")]
    [Tooltip("Ctrl+Shift+F로 맞춘 정답 시점 오브젝트")]
    public Transform targetViewPoint; 
    
    [Tooltip("위치 오차 허용 범위 (미터) - AR은 떨림이 있으니 넉넉하게 주세요")]
    public float positionTolerance = 0.5f; 
    
    [Tooltip("회전 오차 허용 범위 (각도)")]
    public float rotationTolerance = 15.0f;

    [Header("클리어 이벤트")]
    public UnityEvent onPuzzleCleared;

    private Transform arCamera;
    private bool isCleared = false;

    void Start()
    {
        if (Camera.main != null) arCamera = Camera.main.transform;
    }

    void Update()
    {
        if (isCleared || arCamera == null || targetViewPoint == null) return;

        // 1. 유저 폰(카메라)과 정답 위치 사이의 거리 계산
        float distance = Vector3.Distance(arCamera.position, targetViewPoint.position);
        
        // 2. 유저 폰(카메라)과 정답 시야각 사이의 차이 계산
        float angleDifference = Quaternion.Angle(arCamera.rotation, targetViewPoint.rotation);

        // 3. 위치와 각도 모두 오차 허용 범위 안으로 들어왔는지 판정
        if (distance <= positionTolerance && angleDifference <= rotationTolerance)
        {
            ClearPuzzle();
        }
    }

    void ClearPuzzle()
    {
        isCleared = true;
        Debug.Log("[시스템] 근정전 퍼즐 클리어! 조각들이 하나로 맞춰졌습니다.");
        
        // 여기에 조각들이 황금빛으로 합쳐지는 연출이나 다음 UI 팝업을 연결하시면 됩니다.
        onPuzzleCleared?.Invoke();
    }
}