using TMPro;
using UnityEngine;

public class DestinationDistanceManager : MonoBehaviour
{
    [Header("Distance Texts")]
    public TMP_Text geunjeongjeonDistanceText;
    public TMP_Text sajeongjeonDistanceText;
    public TMP_Text gyeonghoeruDistanceText;

    [Header("Destination Coordinates")]

    // 임시값 - 실제 좌표로 바꿔야 함
    public double geunjeongjeonLatitude;
    public double geunjeongjeonLongitude;

    public double sajeongjeonLatitude;
    public double sajeongjeonLongitude;

    public double gyeonghoeruLatitude;
    public double gyeonghoeruLongitude;

    private void Update()
    {
        if (Input.location.status != LocationServiceStatus.Running)
            return;

        double currentLatitude = Input.location.lastData.latitude;
        double currentLongitude = Input.location.lastData.longitude;

        UpdateDistanceText(
            geunjeongjeonDistanceText,
            currentLatitude,
            currentLongitude,
            geunjeongjeonLatitude,
            geunjeongjeonLongitude
        );

        UpdateDistanceText(
            sajeongjeonDistanceText,
            currentLatitude,
            currentLongitude,
            sajeongjeonLatitude,
            sajeongjeonLongitude
        );

        UpdateDistanceText(
            gyeonghoeruDistanceText,
            currentLatitude,
            currentLongitude,
            gyeonghoeruLatitude,
            gyeonghoeruLongitude
        );
    }

    private void UpdateDistanceText(
        TMP_Text text,
        double currentLat,
        double currentLon,
        double destinationLat,
        double destinationLon)
    {
        double distance = CalculateDistance(
            currentLat,
            currentLon,
            destinationLat,
            destinationLon
        );

        if (distance < 1000)
        {
            text.text = Mathf.RoundToInt((float)distance) + "m";
        }
        else
        {
            text.text = (distance / 1000.0).ToString("F1") + "km";
        }
    }

    private double CalculateDistance(
        double lat1,
        double lon1,
        double lat2,
        double lon2)
    {
        const double earthRadius = 6371000.0;

        double latitudeDifference = DegreesToRadians(lat2 - lat1);
        double longitudeDifference = DegreesToRadians(lon2 - lon1);

        double a =
            Mathf.Sin((float)(latitudeDifference / 2)) *
            Mathf.Sin((float)(latitudeDifference / 2)) +

            Mathf.Cos((float)DegreesToRadians(lat1)) *
            Mathf.Cos((float)DegreesToRadians(lat2)) *

            Mathf.Sin((float)(longitudeDifference / 2)) *
            Mathf.Sin((float)(longitudeDifference / 2));

        double c = 2 * Mathf.Atan2(
            Mathf.Sqrt((float)a),
            Mathf.Sqrt((float)(1 - a))
        );

        return earthRadius * c;
    }

    private double DegreesToRadians(double degrees)
    {
        return degrees * Mathf.PI / 180.0;
    }
}