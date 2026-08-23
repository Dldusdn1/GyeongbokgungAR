using UnityEngine;

public enum EncounterType
{
    Puzzle,
    Anomaly
}

/// <summary>
/// Explicitly selects how encounter content is placed. Existing serialized
/// assets deserialize to CameraRelative because it is the zero value.
/// </summary>
public enum EncounterPlacementMode
{
    CameraRelative = 0,
    GeospatialFixed = 1
}

/// <summary>
/// Defines the geospatial surface used to create an encounter's fixed anchor.
/// Terrain and rooftop anchors are resolved asynchronously by ARCore.
/// </summary>
public enum GeospatialAnchorType
{
    Terrain,
    Wgs84,
    Rooftop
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
    [SerializeField] private Vector3 scaleMultiplier = Vector3.one;

    [Header("Geospatial Fixed Placement")]
    [SerializeField] private EncounterPlacementMode placementMode = EncounterPlacementMode.CameraRelative;
    [SerializeField] private GeospatialAnchorType geospatialAnchorType = GeospatialAnchorType.Terrain;
    [SerializeField] private double latitude;
    [SerializeField] private double longitude;
    [Tooltip("Used only by WGS84 anchors. This is altitude above the WGS84 ellipsoid in meters.")]
    [SerializeField] private double altitude;
    [Tooltip("Used by Terrain/Rooftop anchors. This is meters above the resolved surface.")]
    [SerializeField] private double altitudeAboveSurface;
    [Tooltip("Euler rotation in the east-up-north anchor coordinate frame.")]
    [SerializeField] private Vector3 eunRotationEuler;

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
    public Vector3 ScaleMultiplier => scaleMultiplier;

    public EncounterPlacementMode PlacementMode => placementMode;
    public GeospatialAnchorType GeospatialAnchorType => geospatialAnchorType;
    public double Latitude => latitude;
    public double Longitude => longitude;
    public double Altitude => altitude;
    public double AltitudeAboveSurface => altitudeAboveSurface;
    public Quaternion EunRotation => Quaternion.Euler(eunRotationEuler);

    public bool HasValidScaleMultiplier =>
        IsFinite(scaleMultiplier.x) && IsFinite(scaleMultiplier.y) && IsFinite(scaleMultiplier.z) &&
        scaleMultiplier.x > 0f && scaleMultiplier.y > 0f && scaleMultiplier.z > 0f;

    public bool TryValidateGeospatialPlacement(out string reason)
    {
        if (!IsFinite(latitude) || latitude < -90d || latitude > 90d)
        {
            reason = "Latitude must be finite and within -90 to 90 degrees.";
            return false;
        }

        if (!IsFinite(longitude) || longitude < -180d || longitude > 180d)
        {
            reason = "Longitude must be finite and within -180 to 180 degrees.";
            return false;
        }

        if (latitude == 0d && longitude == 0d)
        {
            reason = "Latitude/longitude (0, 0) is treated as unset placement data.";
            return false;
        }

        double requiredAltitude = geospatialAnchorType == GeospatialAnchorType.Wgs84
            ? altitude
            : altitudeAboveSurface;
        if (!IsFinite(requiredAltitude))
        {
            reason = geospatialAnchorType == GeospatialAnchorType.Wgs84
                ? "WGS84 altitude must be finite."
                : "Altitude above terrain/rooftop must be finite.";
            return false;
        }

        if (!IsFinite(eunRotationEuler.x) ||
            !IsFinite(eunRotationEuler.y) ||
            !IsFinite(eunRotationEuler.z))
        {
            reason = "Geospatial EUN rotation must be finite.";
            return false;
        }

        reason = null;
        return true;
    }

    private static bool IsFinite(double value) =>
        !double.IsNaN(value) && !double.IsInfinity(value);

    private static bool IsFinite(float value) =>
        !float.IsNaN(value) && !float.IsInfinity(value);

    public int ProgressReward => progressReward;
    public string ClueText => clueText;

    /// <summary>
    /// Creates an unsaved development-only copy for repeatable local puzzle
    /// validation. The source asset is never modified.
    /// </summary>
    public EncounterDefinition CreateDevelopmentCameraRelativeCopy()
    {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        EncounterDefinition copy = Instantiate(this);
        copy.name = $"{name} (DEV Runtime Copy)";
        copy.placementMode = EncounterPlacementMode.CameraRelative;
        return copy;
#else
        Debug.LogError(
            "[Encounter] Development camera-relative copies are unavailable in release builds.",
            this);
        return null;
#endif
    }
}
