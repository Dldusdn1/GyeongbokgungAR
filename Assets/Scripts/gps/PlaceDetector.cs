using System;
using TMPro;
using UnityEngine;

public class PlaceDetector : MonoBehaviour
{
    [Header("장소 정보")]
    [SerializeField] private PlaceData place;

    [Header("UI")]
    [SerializeField] private TMP_Text resultText;

    public event Action<PlaceData> PlaceEntered;
    public event Action<PlaceData> PlaceExited;

    public bool IsInsidePlace { get; private set; }

    private bool debugPlaceOverride;

    private void Update()
    {
        if (debugPlaceOverride)
        {
            return;
        }

        if (Input.location.status != LocationServiceStatus.Running)
        {
            return;
        }

        if (place == null)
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

        bool isInsideNow = distance <= place.enterRadius;

        UpdateResultText(distance, isInsideNow);

        // 밖 → 안으로 처음 들어왔을 때만 발생
        if (isInsideNow && !IsInsidePlace)
        {
            IsInsidePlace = true;

            Debug.Log(
                $"[PlaceDetector] {place.placeName} 도착",
                this
            );

            PlaceEntered?.Invoke(place);
        }

        // 안 → 밖으로 나갔을 때
        else if (!isInsideNow && IsInsidePlace)
        {
            IsInsidePlace = false;

            Debug.Log(
                $"[PlaceDetector] {place.placeName} 이탈",
                this
            );

            PlaceExited?.Invoke(place);
        }
    }

    private void UpdateResultText(double distance, bool isInside)
    {
        if (resultText == null)
        {
            return;
        }

        if (isInside)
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

    // 에디터에서 GPS 없이 흐름 테스트할 때 사용
    public void DebugEnterPlace()
    {
        if (place == null)
        {
            Debug.LogWarning(
                "[PlaceDetector] PlaceData가 없습니다.",
                this
            );
            return;
        }

        if (IsInsidePlace)
        {
            return;
        }

        IsInsidePlace = true;
        debugPlaceOverride = true;

        Debug.Log(
            $"[PlaceDetector] DEBUG - {place.placeName} 도착",
            this
        );

        PlaceEntered?.Invoke(place);
    }

    public void DebugExitPlace()
    {
        if (!IsInsidePlace || place == null)
        {
            return;
        }

        IsInsidePlace = false;
        debugPlaceOverride = false;

        Debug.Log(
            $"[PlaceDetector] DEBUG - {place.placeName} 이탈",
            this
        );

        PlaceExited?.Invoke(place);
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
