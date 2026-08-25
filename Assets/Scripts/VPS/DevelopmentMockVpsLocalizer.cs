using System.Collections;
using UnityEngine;

/// <summary>Development-only localization signal provider. It owns no UI, AR placement, or puzzle content.</summary>
public sealed class DevelopmentMockVpsLocalizer : VpsLocalizationProvider
{
    [SerializeField] private float successDelaySeconds = 0.25f;
    [SerializeField] private bool succeed = true;
    private Coroutine routine;

    public override void StartLocalization()
    {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        CancelAndReset("A new localization request was received.");
        Debug.Log("[Development Mock VPS] Localization started.", this);
        routine = StartCoroutine(Localize());
#else
        Debug.LogError("[Development Mock VPS] Mock localization is unavailable in release builds.", this);
        ChangeState(VpsLocalizationState.Failed);
#endif
    }

    /// <summary>
    /// Cancels an in-flight development localization and returns this provider
    /// to its reusable idle state without toggling the component.
    /// </summary>
    public void CancelAndReset(string reason)
    {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        if (routine != null)
        {
            StopCoroutine(routine);
            routine = null;
        }

        if (State != VpsLocalizationState.Idle)
        {
            Debug.Log($"[Development Mock VPS] Localization reset to Idle. reason={reason}", this);
            ChangeState(VpsLocalizationState.Idle);
        }
#endif
    }

#if UNITY_EDITOR || DEVELOPMENT_BUILD
    private IEnumerator Localize()
    {
        ChangeState(VpsLocalizationState.Scanning);
        yield return new WaitForSeconds(successDelaySeconds);
        Debug.Log(succeed
            ? "[Development Mock VPS] Localization succeeded."
            : "[Development Mock VPS] Localization failed.", this);
        ChangeState(succeed ? VpsLocalizationState.Localized : VpsLocalizationState.Failed);
        routine = null;
    }
#endif

    private void OnDisable()
    {
        CancelAndReset("Provider was disabled.");
    }
}
