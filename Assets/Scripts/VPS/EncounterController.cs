using System;
using UnityEngine;

public sealed class EncounterController : MonoBehaviour
{
    [Header("현재 전각 Encounter")]
    [SerializeField] private EncounterDefinition encounter;

    [Header("콘텐츠가 생성될 부모")]
    [SerializeField] private Transform contentParent;

    private GameObject spawnedContent;
    private EncounterLifecycle currentLifecycle;

    public event Action<EncounterDefinition> EncounterCompleted;
    public event Action<EncounterDefinition> EncounterFailed;
    public event Action<EncounterDefinition> EncounterWrongAnswer;

    public EncounterDefinition CurrentEncounter => encounter;

    public void SetEncounter(EncounterDefinition definition)
    {
        encounter = definition;
    }

    public void StartEncounter()
    {
        if (encounter == null)
        {
            Debug.LogError(
                "[Encounter] EncounterDefinition이 연결되지 않았습니다.",
                this
            );
            return;
        }

        if (encounter.ContentPrefab == null)
        {
            Debug.LogError(
                "[Encounter] Content Prefab이 연결되지 않았습니다.",
                this
            );
            return;
        }

        if (contentParent == null)
        {
            Debug.LogError(
                "[Encounter] Content Parent가 연결되지 않았습니다.",
                this
            );
            return;
        }

        ClearEncounter();

        spawnedContent = Instantiate(
            encounter.ContentPrefab,
            contentParent
        );

        spawnedContent.transform.localPosition = encounter.PositionOffset;
        spawnedContent.transform.localRotation = Quaternion.Euler(encounter.RotationOffset);
        
        currentLifecycle =
            spawnedContent.GetComponentInChildren<EncounterLifecycle>(true);

        if (currentLifecycle == null)
        {
            Debug.LogError(
                $"[Encounter] {encounter.DisplayName} Prefab에 " +
                "EncounterLifecycle이 없습니다.",
                spawnedContent
            );

            return;
        }

        SubscribeLifecycle();

        Debug.Log(
            $"[Encounter] {encounter.DisplayName} 시작 / " +
            $"Type: {encounter.Type}"
        );

        currentLifecycle.Begin();
    }

    private void SubscribeLifecycle()
    {
        currentLifecycle.Completed += HandleCompleted;
        currentLifecycle.Failed += HandleFailed;
        currentLifecycle.WrongAnswer += HandleWrongAnswer;
    }

    private void UnsubscribeLifecycle()
    {
        if (currentLifecycle == null)
        {
            return;
        }

        currentLifecycle.Completed -= HandleCompleted;
        currentLifecycle.Failed -= HandleFailed;
        currentLifecycle.WrongAnswer -= HandleWrongAnswer;
    }

    private void HandleCompleted()
    {
        Debug.Log(
            $"[Encounter] {encounter.DisplayName} 완료 신호 수신"
        );

        EncounterCompleted?.Invoke(encounter);
    }

    private void HandleFailed()
    {
        Debug.Log(
            $"[Encounter] {encounter.DisplayName} 실패 신호 수신"
        );

        EncounterFailed?.Invoke(encounter);
    }

    private void HandleWrongAnswer()
    {
        Debug.Log(
            $"[Encounter] {encounter.DisplayName} 오답 신호 수신"
        );

        EncounterWrongAnswer?.Invoke(encounter);
    }

    public void ClearEncounter()
    {
        UnsubscribeLifecycle();

        currentLifecycle = null;

        if (spawnedContent == null)
        {
            return;
        }

        Destroy(spawnedContent);
        spawnedContent = null;
    }

    // 개발 테스트용
    public void DebugCompleteCurrentEncounter()
    {
        if (currentLifecycle == null)
        {
            Debug.LogWarning(
                "[Encounter] 실행 중인 Encounter가 없습니다.",
                this
            );
            return;
        }

        currentLifecycle.Complete();
    }

    public void DebugWrongAnswer()
    {
        currentLifecycle?.ReportWrongAnswer();
    }

    public void DebugFail()
    {
        currentLifecycle?.Fail();
    }

    private void OnDestroy()
    {
        UnsubscribeLifecycle();
    }
}