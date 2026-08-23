using System.Globalization;
using TMPro;
using UnityEngine;

/// <summary>
/// Presentation-only view for the standalone FieldDebug scene. Sensor lifecycle
/// remains owned by LocationServiceInitializer and DeviceHeadingProvider.
/// </summary>
public sealed class FieldDebugLiveDataPresenter : MonoBehaviour
{
    [SerializeField] private LocationServiceInitializer locationService;
    [SerializeField] private DeviceHeadingProvider headingProvider;
    [SerializeField] private TMP_Text gpsText;
    [SerializeField] private TMP_Text directionText;

    private void Awake()
    {
        locationService ??= FindFirstObjectByType<LocationServiceInitializer>();
        headingProvider ??= FindFirstObjectByType<DeviceHeadingProvider>();
    }

    private void Update()
    {
        PresentGps();
        PresentDirection();
    }

    private void PresentGps()
    {
        if (gpsText == null)
        {
            return;
        }

        GpsLocationSample location = locationService != null
            ? locationService.CurrentLocation
            : default;

        if (!location.IsValid)
        {
            gpsText.text = "[GPS]\n" +
                           "Latitude: -\n" +
                           "Longitude: -\n" +
                           "Altitude: -\n" +
                           "Horizontal Accuracy: -\n" +
                           "GPS Timestamp: -\n" +
                           "Status: GPS WAITING";
            return;
        }

        gpsText.text = "[GPS]\n" +
                       $"Latitude: {location.Latitude:F6}\n" +
                       $"Longitude: {location.Longitude:F6}\n" +
                       $"Altitude: {location.Altitude:F1} m\n" +
                       $"Horizontal Accuracy: {location.HorizontalAccuracy:F1} m\n" +
                       $"GPS Timestamp: {location.Timestamp:F3}\n" +
                       $"Status: {locationService.Readiness}";
    }

    private void PresentDirection()
    {
        if (directionText == null)
        {
            return;
        }

        HeadingSample heading = headingProvider != null
            ? headingProvider.CurrentHeading
            : default;
        NativeRotationVectorHeadingSample nativeHeading = headingProvider != null
            ? headingProvider.NativeHeading
            : default;

        bool hasNativeHeading = nativeHeading.HasHeading;
        directionText.text = "[DIRECTION]\n" +
                             $"Native Magnetic Heading: {FormatDegrees(nativeHeading.MagneticHeadingDegrees, hasNativeHeading)}\n" +
                             $"Declination: {FormatDegrees(nativeHeading.DeclinationDegrees, hasNativeHeading)}\n" +
                             $"Native True Heading: {FormatDegrees(nativeHeading.TrueHeadingDegrees, hasNativeHeading)}\n" +
                             $"Final Heading: {FormatDegrees(heading.HeadingDegrees, heading.IsValid)}\n" +
                             $"Heading Source: {(heading.IsValid ? heading.Source.ToString() : "-")}\n" +
                             $"Heading Readiness: {(headingProvider != null ? headingProvider.Readiness.ToString() : "NotStarted")}\n" +
                             $"Native Sensor Last Update Age: {FormatAge(nativeHeading, hasNativeHeading)}\n" +
                             $"Status: {(heading.IsValid ? "HEADING READY" : "HEADING WAITING")}";
    }

    private static string FormatDegrees(double value, bool isAvailable)
    {
        return isAvailable && !double.IsNaN(value) && !double.IsInfinity(value)
            ? value.ToString("F1", CultureInfo.InvariantCulture) + "°"
            : "-";
    }

    private static string FormatAge(NativeRotationVectorHeadingSample sample, bool hasHeading)
    {
        return hasHeading && sample.LastUpdateAgeMilliseconds >= 0
            ? sample.LastUpdateAgeMilliseconds.ToString(CultureInfo.InvariantCulture) + " ms"
            : "-";
    }
}
