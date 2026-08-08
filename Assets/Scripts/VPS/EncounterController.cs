using UnityEngine;

public sealed class EncounterController : MonoBehaviour
{
    [Header("현재 전각 Encounter")]
    [SerializeField] private EncounterDefinition encounter;

    [Header("콘텐츠가 생성될 부모")]
    [SerializeField] private Transform contentParent;

    private GameObject spawnedContent;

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

        spawnedContent.transform.localPosition = Vector3.zero;
        spawnedContent.transform.localRotation = Quaternion.identity;

        Debug.Log(
            $"[Encounter] {encounter.DisplayName} 시작 / " +
            $"Type: {encounter.Type}"
        );
    }

    public void ClearEncounter()
    {
        if (spawnedContent == null)
        {
            return;
        }

        Destroy(spawnedContent);
        spawnedContent = null;
    }
}