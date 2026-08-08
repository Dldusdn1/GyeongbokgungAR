using System.Collections;
using UnityEngine;

public sealed class MockVpsLocalizer : MonoBehaviour
{
    [Header("필수 참조")]
    [SerializeField] private Transform arCamera;
    [SerializeField] private Transform mockSiteOrigin;
    [SerializeField] private GameObject puzzleRoot;
    [SerializeField] private EncounterController encounterController;

    [Header("가짜 VPS 설정")]
    [SerializeField] private float localizationDelaySeconds = 2f;
    [SerializeField] private float originDistanceMeters = 2f;
    [SerializeField] private bool localizeOnStart = true;

    private Coroutine localizationCoroutine;

    private void Awake()
    {
        if (puzzleRoot != null)
        {
            puzzleRoot.SetActive(false);
        }
    }

    private void Start()
    {
        if (localizeOnStart)
        {
            StartLocalization();
        }
    }

    /// <summary>
    /// 실제 VPS의 위치 인식 요청을 임시로 흉내 낸다.
    /// </summary>
    public void StartLocalization()
    {
        if (!ValidateReferences())
        {
            return;
        }

        if (localizationCoroutine != null)
        {
            StopCoroutine(localizationCoroutine);
        }

        localizationCoroutine = StartCoroutine(LocalizeRoutine());
    }

    /// <summary>
    /// 위치 추적 손실 상황을 임시로 재현한다.
    /// </summary>
    public void SimulateTrackingLoss()
    {
        if (localizationCoroutine != null)
        {
            StopCoroutine(localizationCoroutine);
            localizationCoroutine = null;
        }

        if (puzzleRoot != null)
        {
            puzzleRoot.SetActive(false);
        }

        Debug.Log("[Mock VPS] 위치 추적이 끊어졌습니다.");
    }

    private IEnumerator LocalizeRoutine()
    {
        puzzleRoot.SetActive(false);

        Debug.Log("[Mock VPS] 주변 공간을 인식하고 있습니다.");

        yield return new WaitForSeconds(localizationDelaySeconds);

        PlaceSiteOriginInFrontOfCamera();

        puzzleRoot.SetActive(true);
        encounterController.StartEncounter();
        localizationCoroutine = null;

        Debug.Log("[Mock VPS] 위치 인식 성공. AR 콘텐츠를 표시합니다.");
    }

    private void PlaceSiteOriginInFrontOfCamera()
    {
        Vector3 flatForward = Vector3.ProjectOnPlane(
            arCamera.forward,
            Vector3.up
        ).normalized;

        // 카메라가 정확히 위나 아래를 보고 있을 경우를 대비한다.
        if (flatForward.sqrMagnitude < 0.001f)
        {
            flatForward = Vector3.forward;
        }

        Vector3 originPosition =
            arCamera.position +
            flatForward * originDistanceMeters;

        Quaternion originRotation =
            Quaternion.LookRotation(flatForward, Vector3.up);

        mockSiteOrigin.SetPositionAndRotation(
            originPosition,
            originRotation
        );
    }

    private bool ValidateReferences()
    {
        if (arCamera == null)
        {
            Debug.LogError(
                "[Mock VPS] AR Camera가 연결되지 않았습니다.",
                this
            );

            return false;
        }

        if (mockSiteOrigin == null)
        {
            Debug.LogError(
                "[Mock VPS] Mock Site Origin이 연결되지 않았습니다.",
                this
            );

            return false;
        }

        if (puzzleRoot == null)
        {
            Debug.LogError(
                "[Mock VPS] Puzzle Root가 연결되지 않았습니다.",
                this
            );

            return false;
        }

        if (encounterController == null)
        {
            Debug.LogError(
                "[Mock VPS] EncounterController가 없습니다."
                );
            return false;
        }

        return true;
    }

    private void OnDisable()
    {
        if (localizationCoroutine != null)
        {
            StopCoroutine(localizationCoroutine);
            localizationCoroutine = null;
        }
    }
}