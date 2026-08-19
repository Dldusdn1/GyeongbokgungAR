using System;
using UnityEngine;

public sealed class EncounterLifecycle : MonoBehaviour
{
    public event Action Completed;
    public event Action Failed;
    public event Action WrongAnswer;

    public bool IsRunning { get; private set; }
    public bool IsFinished { get; private set; }

    public void Begin()
    {
        if (IsRunning || IsFinished)
        {
            return;
        }

        IsRunning = true;

        Debug.Log(
            $"[EncounterLifecycle] {gameObject.name} 시작",
            this
        );
    }

    public void Complete()
    {
        if (!IsRunning || IsFinished)
        {
            return;
        }

        IsRunning = false;
        IsFinished = true;

        Debug.Log(
            $"[EncounterLifecycle] {gameObject.name} 완료",
            this
        );

        Completed?.Invoke();
    }

    public void Fail()
    {
        if (!IsRunning || IsFinished)
        {
            return;
        }

        IsRunning = false;
        IsFinished = true;

        Debug.Log(
            $"[EncounterLifecycle] {gameObject.name} 실패",
            this
        );

        Failed?.Invoke();
    }

    public void ReportWrongAnswer()
    {
        if (!IsRunning || IsFinished)
        {
            return;
        }

        Debug.Log(
            $"[EncounterLifecycle] {gameObject.name} 오답",
            this
        );

        WrongAnswer?.Invoke();
    }
}