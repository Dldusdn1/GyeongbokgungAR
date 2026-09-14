using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Events;
using UnityEngine.InputSystem;

public class GyeonghoeruPuzzleManager : MonoBehaviour
{
    [Header("수집 퍼즐 설정")]
    public GameObject patternPrefab; 
    public int totalPatternsToCollect = 5;
    private int currentCollected = 0;
    
    [Header("스폰 영역")]
    [Tooltip("중심점으로부터 최소 거리")]
    public float minRadius = 4.0f; 
    [Tooltip("중심점으로부터 최대 거리")]
    public float maxRadius = 15.0f; 
    [Tooltip("문양이 떠 있을 높이")]
    public float minHeight = 1.0f;
    public float maxHeight = 3.0f;

    [Header("UI 및 보상")]
    public Slider progressGauge; 
    public GameObject bronzeDragonPrefab; 
    [Tooltip("용은 클리어 시 유저가 볼 수 있게 유저 정면에 스폰")]
    public float dragonSpawnDistance = 10.0f;

    [Header("이벤트")]
    public UnityEvent onPuzzleCleared;

    private Transform arCamera;
    private GameObject currentPattern;
    private GameObject bronzeDragonInstance;
    
    // 맵 스폰의 기준이 될 절대 좌표 (퍼즐 시작 시점의 위치)
    private Vector3 puzzleCenter; 
    public MissionProgressUI missionProgressUI;

    void Start()
    {
        if (Camera.main == null)
        {
            Debug.LogError("[GyeonghoeruPuzzle] MainCamera was not found.", this);
            enabled = false;
            return;
        }

        if (patternPrefab == null || progressGauge == null || bronzeDragonPrefab == null)
        {
            Debug.LogError("[GyeonghoeruPuzzle] Required prefab or progress gauge is missing.", this);
            enabled = false;
            return;
        }

        arCamera = Camera.main.transform;
        
        progressGauge.maxValue = totalPatternsToCollect;
        progressGauge.value = 0;

        // 퍼즐 매니저가 켜진 순간의 위치(또는 XR Origin 위치)를 맵의 중심점으로 고정. Y축(높이)은 바닥(0)으로 평탄화.
        puzzleCenter = new Vector3(arCamera.position.x, 0, arCamera.position.z);
        
        SpawnNextPattern();
    }

    void SpawnNextPattern()
    {
        if (currentCollected >= totalPatternsToCollect) return;

        DestroyOwnedInstance(ref currentPattern);

        // 카메라 방향과 무관하게, 중심점을 기준으로 360도 랜덤한 위치를 계산 (맵 전체에 뿌림)
        Vector2 randomCircle = Random.insideUnitCircle.normalized * Random.Range(minRadius, maxRadius);
        
        // 최종 스폰 좌표 계산
        Vector3 spawnPos = new Vector3(
            puzzleCenter.x + randomCircle.x,
            Random.Range(minHeight, maxHeight), // 바닥에서 일정 높이 허공에 띄움
            puzzleCenter.z + randomCircle.y
        );

        currentPattern = Instantiate(patternPrefab, spawnPos, Quaternion.identity, transform);
        currentPattern.SetActive(true);

#if UNITY_EDITOR || DEVELOPMENT_BUILD
        Debug.Log(
            $"[GyeonghoeruPuzzle] spawned={currentPattern.name}, " +
            $"activeSelf={currentPattern.activeSelf}, " +
            $"activeInHierarchy={currentPattern.activeInHierarchy}, " +
            $"worldPosition={currentPattern.transform.position}",
            this);
#endif
    }

    void Update()
    {
        if (currentPattern != null)
        {
            Vector3 lookDir = arCamera.position - currentPattern.transform.position;
            lookDir.y = 0; 
            currentPattern.transform.rotation = Quaternion.LookRotation(lookDir);
        }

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

    void ProcessInput(Vector2 screenPosition)
    {
        Ray ray = Camera.main.ScreenPointToRay(screenPosition);
        RaycastHit hit;

        if (Physics.Raycast(ray, out hit))
        {
            if (hit.collider.CompareTag("Pattern") && hit.collider.gameObject == currentPattern)
            {
                CollectPattern();
            }
        }
    }

    void CollectPattern()
    {
        DestroyOwnedInstance(ref currentPattern);
        currentCollected++;
        progressGauge.value = currentCollected;

        if (currentCollected >= totalPatternsToCollect)
        {
            ClearPuzzle();
        }
        else
        {
            SpawnNextPattern();
        }
    }

    void ClearPuzzle()
    {
        Vector3 dragonPos = arCamera.position + (arCamera.forward * dragonSpawnDistance);
        dragonPos.y = arCamera.position.y; 
        
        DestroyOwnedInstance(ref bronzeDragonInstance);
        bronzeDragonInstance = Instantiate(
            bronzeDragonPrefab,
            dragonPos,
            Quaternion.identity,
            transform);
        
        Vector3 lookDir = arCamera.position - bronzeDragonInstance.transform.position;
        lookDir.y = 0;
        bronzeDragonInstance.transform.rotation =
            Quaternion.LookRotation(lookDir) * Quaternion.Euler(90f, 0f, 0f);

        Debug.Log("[시스템] 경회루 퍼즐 클리어. 청동 용이 등장했습니다.");
        onPuzzleCleared?.Invoke();
        if (missionProgressUI != null)
        {
            missionProgressUI.CompleteGyeonghoeru();
        }
    }

    private void OnDisable()
    {
        DestroyOwnedInstance(ref currentPattern);
        DestroyOwnedInstance(ref bronzeDragonInstance);
    }

    private void OnDestroy()
    {
        DestroyOwnedInstance(ref currentPattern);
        DestroyOwnedInstance(ref bronzeDragonInstance);
    }

    private static void DestroyOwnedInstance(ref GameObject instance)
    {
        if (instance == null)
        {
            instance = null;
            return;
        }

        Destroy(instance);
        instance = null;
    }
}
