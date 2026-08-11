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
    [Header("Site")]
    [SerializeField] private string siteId;
    [SerializeField] private string displayName;

    [Header("Encounter")]
    [SerializeField] private EncounterType encounterType;
    [SerializeField] private GameObject contentPrefab;

    [Header("Placement")]
    [SerializeField] private Vector3 positionOffset = Vector3.zero;
    [SerializeField] private Vector3 rotationOffset = Vector3.zero;

    [Header("Reward")]
    [SerializeField] private int progressReward = 10;

    [TextArea]
    [SerializeField] private string clueText;

    public string SiteId => siteId;
    public string DisplayName => displayName;

    public EncounterType Type => encounterType;
    public GameObject ContentPrefab => contentPrefab;

    public Vector3 PositionOffset => positionOffset;
    public Vector3 RotationOffset => rotationOffset;

    public int ProgressReward => progressReward;
    public string ClueText => clueText;
}