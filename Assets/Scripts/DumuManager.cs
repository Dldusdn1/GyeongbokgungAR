using UnityEngine;
using UnityEngine.Events;
using UnityEngine.InputSystem;

/// <summary>
/// 근정전(두무) 퍼즐 매니저.
/// 이 스크립트는 A 오브젝트(터치 대상)에 컴포넌트로 붙인다.
/// A를 터치할 때마다 B 오브젝트의 y값이 stepHeight만큼 올라가고,
/// 목표 높이(maxHeight)에 도달하면 퍼즐이 클리어된다.
/// </summary>
public class DumuManager : MonoBehaviour
{
    [Header("대상 오브젝트")]
    [Tooltip("터치할 때마다 위로 올라갈 오브젝트 (B)")]
    public Transform targetObject;

    [Header("상승 설정")]
    [Tooltip("터치 1회당 올라가는 높이")]
    public float stepHeight = 0.5f;
    [Tooltip("시작 위치에서부터의 목표 상승 높이 (max_h)")]
    public float maxHeight = 3.0f;
    [Tooltip("초당 이동 속도. 0 이하이면 즉시 이동")]
    public float moveSpeed = 2.0f;

    [Header("UI 및 이벤트")]
    public MissionProgressUI missionProgressUI;
    public UnityEvent onPuzzleCleared;

    private float startY;       // B의 시작 y (부모 로컬 기준)
    private float goalY;        // 클리어 판정 y
    private float targetY;      // 현재 목표 y (터치할 때마다 증가)
    private bool isCleared;

    void Start()
    {
        if (targetObject == null)
        {
            Debug.LogError("[Dumu] Target object is missing.", this);
            enabled = false;
            return;
        }

        startY = targetObject.localPosition.y;
        targetY = startY;
        goalY = startY + maxHeight;
    }

    void Update()
    {
        MoveTarget();

        if (isCleared) return;

        if (Touchscreen.current != null)
        {
            var touch = Touchscreen.current.primaryTouch;
            if (touch.press.wasPressedThisFrame)
            {
                ProcessInput(touch.position.ReadValue());
                return;
            }
        }

        if (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame)
        {
            ProcessInput(Mouse.current.position.ReadValue());
        }
    }

    /// <summary>목표 y를 향해 B를 부드럽게 이동시키고, 도달하면 클리어 판정.</summary>
    void MoveTarget()
    {
        if (targetObject == null) return;

        Vector3 pos = targetObject.localPosition;

        if (!Mathf.Approximately(pos.y, targetY))
        {
            pos.y = moveSpeed > 0f
                ? Mathf.MoveTowards(pos.y, targetY, moveSpeed * Time.deltaTime)
                : targetY;

            targetObject.localPosition = pos;
        }

        if (!isCleared && pos.y >= goalY - 0.001f)
        {
            ClearPuzzle();
        }
    }

    void ProcessInput(Vector2 screenPosition)
    {
        if (Camera.main == null) return;

        Ray ray = Camera.main.ScreenPointToRay(screenPosition);

        if (Physics.Raycast(ray, out RaycastHit hit))
        {
            // 이 스크립트가 붙은 오브젝트(A) 또는 그 자식 콜라이더를 터치했는지 확인
            if (hit.collider.transform == transform || hit.collider.transform.IsChildOf(transform))
            {
                RaiseTarget();
            }
        }
    }

    void RaiseTarget()
    {
        targetY = Mathf.Min(targetY + stepHeight, goalY);

#if UNITY_EDITOR || DEVELOPMENT_BUILD
        Debug.Log(
            $"[Dumu DEV] 터치 감지. currentLocalY={targetObject.localPosition.y:F2}, " +
            $"targetY={targetY:F2}, goalY={goalY:F2}",
            this);
#endif
    }

    void ClearPuzzle()
    {
        isCleared = true;

        // 오차 보정: 정확히 목표 높이에 스냅
        Vector3 pos = targetObject.localPosition;
        pos.y = goalY;
        targetObject.localPosition = pos;

        Debug.Log("[시스템] 근정전 퍼즐 클리어.");

        onPuzzleCleared?.Invoke();

        if (missionProgressUI != null)
        {
            missionProgressUI.CompleteGeunjeongjeon();
        }
    }
}
