using System;

[Serializable]
public class PlaceData
{
    public string placeName;

    public double latitude;
    public double longitude;

    public float enterRadius = 30f;

    // Encounter to start at this place
    public EncounterDefinition encounter;
}