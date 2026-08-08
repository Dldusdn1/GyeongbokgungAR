using TMPro;
using UnityEngine;

public class PlaceDetector : MonoBehaviour
{
    [Header("장소 정보")]
    [SerializeField] private PlaceData place;

    [Header("UI")]
    [SerializeField] private TMP_Text resultText;

    private void Update()
    {
        if (Input.location.status != LocationServiceStatus.Running)
        {
            return;
        }

        LocationInfo current = Input.location.lastData;

        double distance = CalculateDistanceMeters(
            current.latitude,
            current.longitude,
            place.latitude,
            place.longitude
        );

        if (distance <= place.enterRadius)
        {
            resultText.text =
                $"Current Place: {place.placeName}\n" +
                $"Distance: {distance:F1} m";
        }
        else
        {
            resultText.text =
                $"Distance to Place: {distance:F1} m";
        }
    }

    private static double CalculateDistanceMeters(
        double latitude1,
        double longitude1,
        double latitude2,
        double longitude2)
    {
        const double earthRadius = 6371000d;

        double lat1Rad = latitude1 * Mathf.Deg2Rad;
        double lat2Rad = latitude2 * Mathf.Deg2Rad;

        double latitudeDelta =
            (latitude2 - latitude1) * Mathf.Deg2Rad;

        double longitudeDelta =
            (longitude2 - longitude1) * Mathf.Deg2Rad;

        double a =
            System.Math.Sin(latitudeDelta / 2) *
            System.Math.Sin(latitudeDelta / 2) +
            System.Math.Cos(lat1Rad) *
            System.Math.Cos(lat2Rad) *
            System.Math.Sin(longitudeDelta / 2) *
            System.Math.Sin(longitudeDelta / 2);

        double c = 2 * System.Math.Atan2(
            System.Math.Sqrt(a),
            System.Math.Sqrt(1 - a)
        );

        return earthRadius * c;
    }
}