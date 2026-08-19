using System;
using UnityEngine;

public abstract class VpsLocalizationProvider : MonoBehaviour
{
    public VpsLocalizationState State { get; protected set; }
        = VpsLocalizationState.Idle;

    public bool IsLocalized =>
        State == VpsLocalizationState.Localized;

    public event Action<VpsLocalizationState> StateChanged;

    public abstract void StartLocalization();

    protected void ChangeState(VpsLocalizationState newState)
    {
        if (State == newState)
        {
            return;
        }

        State = newState;

        Debug.Log(
            $"[VPS] State -> {State}",
            this
        );

        StateChanged?.Invoke(State);
    }
}