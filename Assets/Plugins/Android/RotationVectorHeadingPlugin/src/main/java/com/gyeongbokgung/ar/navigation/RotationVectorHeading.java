package com.gyeongbokgung.ar.navigation;

import android.app.Activity;
import android.hardware.GeomagneticField;
import android.hardware.Sensor;
import android.hardware.SensorEvent;
import android.hardware.SensorEventListener;
import android.hardware.SensorManager;
import android.os.SystemClock;
import android.view.Display;
import android.view.Surface;

import java.lang.reflect.Field;

/**
 * Unity-facing, process-wide heading cache. Sensor callbacks calculate the
 * current azimuth once at SENSOR_DELAY_GAME; Unity only polls the cached value.
 */
public final class RotationVectorHeading {
    private static final Object LOCK = new Object();

    private static SensorManager sensorManager;
    private static Sensor rotationVectorSensor;
    private static SensorEventListener listener;
    private static boolean registered;
    private static boolean sensorAvailable;
    private static boolean hasHeading;
    private static float magneticHeadingDegrees;
    private static float trueHeadingDegrees;
    private static float declinationDegrees;
    private static int sensorAccuracy = SensorManager.SENSOR_STATUS_UNRELIABLE;
    private static long lastUpdateElapsedRealtimeMilliseconds = -1L;

    private RotationVectorHeading() { }

    public static void start() {
        runOnUiThread(new Runnable() {
            @Override
            public void run() {
                synchronized (LOCK) {
                    if (registered) {
                        return;
                    }

                    Activity activity = getUnityActivity();
                    if (activity == null) {
                        sensorAvailable = false;
                        return;
                    }

                    sensorManager = (SensorManager) activity.getSystemService(Activity.SENSOR_SERVICE);
                    rotationVectorSensor = sensorManager != null
                        ? sensorManager.getDefaultSensor(Sensor.TYPE_ROTATION_VECTOR)
                        : null;
                    sensorAvailable = rotationVectorSensor != null;

                    if (!sensorAvailable) {
                        return;
                    }

                    listener = new HeadingSensorListener();
                    registered = sensorManager.registerListener(
                        listener,
                        rotationVectorSensor,
                        SensorManager.SENSOR_DELAY_GAME);
                    sensorAvailable = registered;
                }
            }
        });
    }

    public static void stop() {
        runOnUiThread(new Runnable() {
            @Override
            public void run() {
                synchronized (LOCK) {
                    if (sensorManager != null && listener != null) {
                        sensorManager.unregisterListener(listener);
                    }

                    registered = false;
                    hasHeading = false;
                    lastUpdateElapsedRealtimeMilliseconds = -1L;
                    listener = null;
                }
            }
        });
    }

    public static void updateDeclination(
        double latitude,
        double longitude,
        float altitudeMeters,
        long timestampMilliseconds) {
        if (!Double.isFinite(latitude) || !Double.isFinite(longitude)) {
            return;
        }

        long time = timestampMilliseconds > 0L
            ? timestampMilliseconds
            : System.currentTimeMillis();
        GeomagneticField field = new GeomagneticField(
            (float) latitude,
            (float) longitude,
            altitudeMeters,
            time);

        synchronized (LOCK) {
            declinationDegrees = field.getDeclination();

            if (hasHeading) {
                trueHeadingDegrees = normalizeDegrees(
                    magneticHeadingDegrees + declinationDegrees);
            }
        }
    }

    public static boolean isSensorAvailable() {
        return sensorAvailable;
    }

    public static boolean hasHeading() {
        return hasHeading;
    }

    public static float getMagneticHeadingDegrees() {
        return magneticHeadingDegrees;
    }

    public static float getDeclinationDegrees() {
        return declinationDegrees;
    }

    public static float getTrueHeadingDegrees() {
        return trueHeadingDegrees;
    }

    public static int getSensorAccuracy() {
        return sensorAccuracy;
    }

    public static long getLastUpdateAgeMilliseconds() {
        long lastUpdate = lastUpdateElapsedRealtimeMilliseconds;
        return lastUpdate < 0L ? -1L : SystemClock.elapsedRealtime() - lastUpdate;
    }

    private static final class HeadingSensorListener implements SensorEventListener {
        private final float[] rotationMatrix = new float[9];
        private final float[] remappedMatrix = new float[9];
        private final float[] orientation = new float[3];

        @Override
        public void onSensorChanged(SensorEvent event) {
            if (event.sensor.getType() != Sensor.TYPE_ROTATION_VECTOR) {
                return;
            }

            SensorManager.getRotationMatrixFromVector(rotationMatrix, event.values);
            int[] axes = axesForCurrentDisplayRotation();
            SensorManager.remapCoordinateSystem(
                rotationMatrix,
                axes[0],
                axes[1],
                remappedMatrix);
            SensorManager.getOrientation(remappedMatrix, orientation);

            float azimuthDegrees = normalizeDegrees(
                (float) Math.toDegrees(orientation[0]));

            synchronized (LOCK) {
                magneticHeadingDegrees = azimuthDegrees;
                trueHeadingDegrees = normalizeDegrees(
                    azimuthDegrees + declinationDegrees);
                sensorAccuracy = event.accuracy;
                lastUpdateElapsedRealtimeMilliseconds = SystemClock.elapsedRealtime();
                hasHeading = true;
            }
        }

        @Override
        public void onAccuracyChanged(Sensor sensor, int accuracy) {
            sensorAccuracy = accuracy;
        }
    }

    private static int[] axesForCurrentDisplayRotation() {
        Activity activity = getUnityActivity();
        int rotation = Surface.ROTATION_0;

        if (activity != null) {
            Display display = activity.getWindowManager().getDefaultDisplay();
            if (display != null) {
                rotation = display.getRotation();
            }
        }

        switch (rotation) {
            case Surface.ROTATION_90:
                return new int[] { SensorManager.AXIS_Y, SensorManager.AXIS_MINUS_X };
            case Surface.ROTATION_180:
                return new int[] { SensorManager.AXIS_MINUS_X, SensorManager.AXIS_MINUS_Y };
            case Surface.ROTATION_270:
                return new int[] { SensorManager.AXIS_MINUS_Y, SensorManager.AXIS_X };
            case Surface.ROTATION_0:
            default:
                return new int[] { SensorManager.AXIS_X, SensorManager.AXIS_Y };
        }
    }

    private static void runOnUiThread(Runnable runnable) {
        Activity activity = getUnityActivity();
        if (activity != null) {
            activity.runOnUiThread(runnable);
        }
    }

    private static Activity getUnityActivity() {
        try {
            Class<?> unityPlayer = Class.forName("com.unity3d.player.UnityPlayer");
            Field currentActivity = unityPlayer.getField("currentActivity");
            return (Activity) currentActivity.get(null);
        } catch (Exception ignored) {
            return null;
        }
    }

    private static float normalizeDegrees(float degrees) {
        float normalized = degrees % 360f;
        return normalized < 0f ? normalized + 360f : normalized;
    }
}
