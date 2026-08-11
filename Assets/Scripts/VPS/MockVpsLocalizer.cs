using System;
using System.Collections;
using UnityEngine;

public sealed class MockVpsLocalizer : VpsLocalizationProvider
{
    [Header("Required References")]
    [SerializeField] private Transform arCamera;
    [SerializeField] private Transform mockSiteOrigin;
    [SerializeField] private GameObject puzzleRoot;
    [SerializeField] private EncounterController encounterController;

    [Header("Mock VPS Settings")]
    [SerializeField] private float localizationDelaySeconds = 2f;
    [SerializeField] private float originDistanceMeters = 2f;

    [Tooltip("Disable this to test localization failure.")]
    [SerializeField] private bool localizationSucceeds = true;

    private Coroutine localizationCoroutine;

    private void Awake()
    {
        if (puzzleRoot != null)
        {
            puzzleRoot.SetActive(false);
        }

        ChangeState(VpsLocalizationState.Idle);
    }

    public override void StartLocalization()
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

    private IEnumerator LocalizeRoutine()
    {
        puzzleRoot.SetActive(false);

        ChangeState(VpsLocalizationState.Scanning);

        Debug.Log("[Mock VPS] Scanning started.");

        yield return new WaitForSeconds(localizationDelaySeconds);

        if (!localizationSucceeds)
        {
            HandleLocalizationFailure();
            yield break;
        }

        HandleLocalizationSuccess();
    }

    private void HandleLocalizationSuccess()
    {
        PlaceSiteOriginInFrontOfCamera();

        puzzleRoot.SetActive(true);

        ChangeState(VpsLocalizationState.Localized);

        encounterController.StartEncounter();

        localizationCoroutine = null;

        Debug.Log(
            "[Mock VPS] Localization succeeded."
        );
    }

    private void HandleLocalizationFailure()
    {
        puzzleRoot.SetActive(false);

        ChangeState(VpsLocalizationState.Failed);

        localizationCoroutine = null;

        Debug.Log(
            "[Mock VPS] Localization failed."
        );
    }

    public void DebugLoseTracking()
    {
        if (State != VpsLocalizationState.Localized)
        {
            Debug.LogWarning(
                "[Mock VPS] Tracking can only be lost " +
                "after localization."
            );

            return;
        }

        puzzleRoot.SetActive(false);

        ChangeState(VpsLocalizationState.TrackingLost);

        Debug.Log("[Mock VPS] Tracking lost.");
    }

    private void PlaceSiteOriginInFrontOfCamera()
    {
        Vector3 flatForward = Vector3.ProjectOnPlane(
            arCamera.forward,
            Vector3.up
        ).normalized;

        if (flatForward.sqrMagnitude < 0.001f)
        {
            flatForward = Vector3.forward;
        }

        Vector3 originPosition =
            arCamera.position +
            flatForward * originDistanceMeters;

        Quaternion originRotation =
            Quaternion.LookRotation(
                flatForward,
                Vector3.up
            );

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
                "[Mock VPS] AR Camera is missing.",
                this
            );
            return false;
        }

        if (mockSiteOrigin == null)
        {
            Debug.LogError(
                "[Mock VPS] Mock Site Origin is missing.",
                this
            );
            return false;
        }

        if (puzzleRoot == null)
        {
            Debug.LogError(
                "[Mock VPS] Puzzle Root is missing.",
                this
            );
            return false;
        }

        if (encounterController == null)
        {
            Debug.LogError(
                "[Mock VPS] Encounter Controller is missing.",
                this
            );
            return false;
        }

        return true;
    }

}