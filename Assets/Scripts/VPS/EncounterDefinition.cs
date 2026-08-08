using UnityEngine;

public enum EncounterType
{
    Puzzle,
    Anomaly
}

[CreateAssetMenu(
    fileName = "EncounterDefinition",
    menuName = "AR Contest/Encounter Definition")]
public sealed class EncounterDefinition : ScriptableObject
{
    [Header("전각 정보")]
    [SerializeField] private string siteId;
    [SerializeField] private string displayName;

    [Header("Encounter")]
    [SerializeField] private EncounterType encounterType;
    [SerializeField] private GameObject contentPrefab;

    [Header("보상")]
    [SerializeField] private int progressReward = 10;
    [TextArea]
    [SerializeField] private string clueText;

    public string SiteId => siteId;
    public string DisplayName => displayName;
    public EncounterType Type => encounterType;
    public GameObject ContentPrefab => contentPrefab;
    public int ProgressReward => progressReward;
    public string ClueText => clueText;
}