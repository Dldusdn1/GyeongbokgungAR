using System;
using UnityEngine;

[Serializable]
public sealed class NavigationWaypoint
{
    [SerializeField] private string waypointId;
    [SerializeField] private string displayName;
    [SerializeField] private double latitude;
    [SerializeField] private double longitude;
    [SerializeField] private float arrivalRadiusMeters = 10f;

    public string WaypointId => waypointId;
    public string DisplayName => displayName;
    public double Latitude => latitude;
    public double Longitude => longitude;
    public float ArrivalRadiusMeters => Mathf.Max(1f, arrivalRadiusMeters);
}
