using System;
using UnityEngine;

// Android-only bridge. The Java plugin keeps sensor callbacks off the Unity
// frame loop; this class only reads its latest cached values once per frame.
public static class AndroidRotationVectorHeadingBridge
{
    private const string JavaClassName =
        "com.gyeongbokgung.ar.navigation.RotationVectorHeading";

#if UNITY_ANDROID && !UNITY_EDITOR
    private static AndroidJavaClass plugin;
    private static bool initializationAttempted;
    private static bool unavailableLogged;
#endif

    public static void Start()
    {
#if UNITY_ANDROID && !UNITY_EDITOR
        if (!TryGetPlugin(out AndroidJavaClass javaPlugin))
        {
            return;
        }

        javaPlugin.CallStatic("start");
#endif
    }

    public static void Stop()
    {
#if UNITY_ANDROID && !UNITY_EDITOR
        if (plugin != null)
        {
            plugin.CallStatic("stop");
        }
#endif
    }

    public static void UpdateDeclination(GpsLocationSample location)
    {
#if UNITY_ANDROID && !UNITY_EDITOR
        if (!location.IsValid || !TryGetPlugin(out AndroidJavaClass javaPlugin))
        {
            return;
        }

        // Unity location timestamps are Unix seconds; GeomagneticField takes
        // Unix milliseconds. This is called only for a newly received sample.
        long timestampMilliseconds = (long)Math.Max(0d, location.Timestamp * 1000d);
        javaPlugin.CallStatic(
            "updateDeclination",
            location.Latitude,
            location.Longitude,
            location.Altitude,
            timestampMilliseconds);
#endif
    }

    public static NativeRotationVectorHeadingSample ReadLatest()
    {
#if UNITY_ANDROID && !UNITY_EDITOR
        if (!TryGetPlugin(out AndroidJavaClass javaPlugin))
        {
            return default;
        }

        bool sensorAvailable = javaPlugin.CallStatic<bool>("isSensorAvailable");
        bool hasHeading = javaPlugin.CallStatic<bool>("hasHeading");

        return new NativeRotationVectorHeadingSample(
            sensorAvailable,
            hasHeading,
            javaPlugin.CallStatic<float>("getMagneticHeadingDegrees"),
            javaPlugin.CallStatic<float>("getDeclinationDegrees"),
            javaPlugin.CallStatic<float>("getTrueHeadingDegrees"),
            javaPlugin.CallStatic<int>("getSensorAccuracy"),
            javaPlugin.CallStatic<long>("getLastUpdateAgeMilliseconds"));
#else
        return default;
#endif
    }

#if UNITY_ANDROID && !UNITY_EDITOR
    private static bool TryGetPlugin(out AndroidJavaClass javaPlugin)
    {
        javaPlugin = plugin;

        if (javaPlugin != null)
        {
            return true;
        }

        if (initializationAttempted)
        {
            return false;
        }

        initializationAttempted = true;

        try
        {
            plugin = new AndroidJavaClass(JavaClassName);
            javaPlugin = plugin;
            return true;
        }
        catch (Exception exception)
        {
            if (!unavailableLogged)
            {
                unavailableLogged = true;
                Debug.LogWarning(
                    "[HEADING] Native rotation vector plugin unavailable; " +
                    "using Unity compass fallback. " + exception.Message);
            }

            return false;
        }
    }
#endif
}
