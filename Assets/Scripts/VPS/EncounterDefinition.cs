using Google.XR.ARCoreExtensions;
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

    [Header("Local AR bypass")]
    [SerializeField] private bool localFloorPlacement;
    [SerializeField] private bool localViewpointPlacement;
    [SerializeField] private float localViewpointDistance = 2f;
    [SerializeField] private Vector3 localScaleMultiplier = Vector3.one;
    public bool LocalFloorPlacement => localFloorPlacement;
    public bool LocalViewpointPlacement => localViewpointPlacement;
    public float LocalViewpointDistance => localViewpointDistance;
    public bool HasLocalFallbackPlacement => localFloorPlacement || localViewpointPlacement;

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
        return CreateCameraRelativeCopy($"{name} (DEV Runtime Copy)");
#else
        Debug.LogError(
            "[Encounter] Development camera-relative copies are unavailable in release builds.",
            this);
        return null;
#endif
    }

    /// <summary>
    /// Creates an unsaved HOME Terrain development copy using the device's
    /// current ARCore geospatial pose. The source asset is never modified.
    /// </summary>
    public EncounterDefinition CreateDevelopmentHomeTerrainCopy(GeospatialPose pose)
    {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        EncounterDefinition copy = Instantiate(this);
        copy.name = $"{name} (HOME Terrain Runtime Copy)";
        copy.placementMode = EncounterPlacementMode.GeospatialFixed;
        copy.geospatialAnchorType = GeospatialAnchorType.Terrain;
        copy.latitude = pose.Latitude;
        copy.longitude = pose.Longitude;
        copy.altitudeAboveSurface = 0d;
        copy.eunRotationEuler = pose.EunRotation.eulerAngles;
        return copy;
#else
        Debug.LogError(
            "[Encounter] HOME Terrain development copies are unavailable in release builds.",
            this);
        return null;
#endif
    }

    public EncounterDefinition CreateDevelopmentFieldSeedWgs84Copy(
        double seedLatitude,
        double seedLongitude,
        double liveAltitude,
        Quaternion seedEunRotation)
    {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        EncounterDefinition copy = Instantiate(this);
        copy.name = $"{name} (FIELD Seed WGS84 Runtime Copy)";
        copy.placementMode = EncounterPlacementMode.GeospatialFixed;
        copy.geospatialAnchorType = GeospatialAnchorType.Wgs84;
        copy.latitude = seedLatitude;
        copy.longitude = seedLongitude;
        copy.altitude = liveAltitude;
        copy.altitudeAboveSurface = 0d;
        copy.eunRotationEuler = seedEunRotation.eulerAngles;
        copy.positionOffset = Vector3.zero;
        copy.rotationOffset = Vector3.zero;
        copy.scaleMultiplier = Vector3.one;
        return copy;
#else
        return null;
#endif
    }

    /// <summary>
    /// Creates an unsaved runtime copy for the release-safe Local AR fallback.
    /// The source asset and its geospatial placement data are never modified.
    /// </summary>
    public EncounterDefinition CreateLocalFallbackCopy()
    {
        if (!HasLocalFallbackPlacement)
        {
            Debug.LogError($"[Encounter] Local AR fallback is not configured for '{siteId}'.", this);
            return null;
        }

        return CreateCameraRelativeCopy($"{name} (Local AR Fallback Runtime Copy)");
    }

    private EncounterDefinition CreateCameraRelativeCopy(string runtimeName)
    {
        EncounterDefinition copy = Instantiate(this);
        copy.name = runtimeName;
        copy.placementMode = EncounterPlacementMode.CameraRelative;
        if (HasLocalFallbackPlacement)
        {
            copy.scaleMultiplier = localScaleMultiplier;
            copy.positionOffset = Vector3.zero;
        }
        return copy;
    }

    /// <summary>
    /// Creates an unsaved development-only Terrain copy at a fixed field seed.
    /// The content origin is placed directly on the resolved ground surface.
    /// </summary>
    public EncounterDefinition CreateDevelopmentFieldSeedTerrainCopy(
        double seedLatitude,
        double seedLongitude,
        Quaternion seedEunRotation,
        Vector3 runtimeScaleMultiplier)
    {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        EncounterDefinition copy = Instantiate(this);
        copy.name = $"{name} (FIELD Seed Terrain Runtime Copy)";
        copy.placementMode = EncounterPlacementMode.GeospatialFixed;
        copy.geospatialAnchorType = GeospatialAnchorType.Terrain;
        copy.latitude = seedLatitude;
        copy.longitude = seedLongitude;
        copy.altitude = 0d;
        copy.altitudeAboveSurface = 0d;
        copy.eunRotationEuler = seedEunRotation.eulerAngles;
        copy.positionOffset = Vector3.zero;
        copy.rotationOffset = Vector3.zero;
        copy.scaleMultiplier = runtimeScaleMultiplier;
        return copy;
#else
        return null;
#endif
    }
}
