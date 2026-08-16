using UnityEngine;
using UnityEngine.Events;

public class PerspectivePuzzle : MonoBehaviour
{
    [Header("Puzzle Settings")]
    [Tooltip("TargetViewPoint")]
    public Transform targetViewPoint; 
    
    [Tooltip("허용 위치 오차 반경")]
    public float positionTolerance = 0.3f; 
    
    [Tooltip("허용 회전 오차 범위")]
    public float angleTolerance = 10.0f;

    [Header("State")]
    public bool isSolved = false;

    [Header("Events")]
    public UnityEvent onPuzzleSolved;

    private Transform arCamera;

    void Start()
    {
        if (Camera.main != null)
        {
            arCamera = Camera.main.transform;
        }
        else
        {
            Debug.LogError("MainCamera 태그를 가진 카메라를 찾을 수 없습니다.");
        }
    }

    void Update()
    {
        if (isSolved || arCamera == null) return;

        CheckPerspective();
    }

    private void CheckPerspective()
    {
        float distance = Vector3.Distance(arCamera.position, targetViewPoint.position);

        float angle = Vector3.Angle(arCamera.forward, targetViewPoint.forward);

        if (distance <= positionTolerance && angle <= angleTolerance)
        {
            CompletePuzzle();
        }
    }

    private void CompletePuzzle()
    {
        isSolved = true;
        Debug.Log("근정전 퍼즐 클리어");
        
        if (onPuzzleSolved != null)
        {
            onPuzzleSolved.Invoke();
        }
    }
}