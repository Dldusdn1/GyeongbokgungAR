using System;
using System.Collections;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

// Gameplay remains in predefined Assembly-CSharp. Reflection avoids an
// invasive production asmdef migration while exercising real components.
public sealed class NavigationPhase7APlayModeTests
{
    private GameObject root;
    private Component navigationManager;
    private Component coordinator;
    private Component headingProvider;

    [UnitySetUp]
    public IEnumerator SetUp()
    {
        root = new GameObject("TEST_ONLY_NavigationPhase7A");
        headingProvider = root.AddComponent(RuntimeType("DeviceHeadingProvider"));
        navigationManager = root.AddComponent(RuntimeType("NavigationManager"));
        coordinator = root.AddComponent(RuntimeType("NavigationModeCoordinator"));
        yield return null;
    }

    [UnityTearDown]
    public IEnumerator TearDown()
    {
        UnityEngine.Object.Destroy(root);
        yield return null;
    }

    [UnityTest]
    public IEnumerator DirectDestination_TransitionsToArrivalReadyOnlyOnce()
    {
        object destination = CreateWaypoint("TEST_DESTINATION", 0d, 0d, 10f);
        SetLocation(0d, 0.001d, 5f);
        SetHeading(270d, 5f);

        Assert.That((bool)Invoke(coordinator, "BeginCompassNavigation", "TEST_DESTINATION", destination), Is.True);
        Assert.That(GetProperty(coordinator, "Mode").ToString(), Is.EqualTo("Navigation"));
        Assert.That(GetProperty(navigationManager, "CurrentWaypoint"), Is.SameAs(destination));

        TickNavigation();
        Assert.That(GetProperty(GetProperty(navigationManager, "CurrentWaypointMetrics"), "IsAvailable"), Is.True);
        Assert.That(GetProperty(GetProperty(navigationManager, "RelativeTargetDirection"), "IsAvailable"), Is.True);

        // Poor accuracy can still calculate metrics but cannot complete arrival.
        SetLocation(0d, 0d, 50f);
        TickNavigation();
        Assert.That(GetProperty(coordinator, "Mode").ToString(), Is.EqualTo("Navigation"));

        SetLocation(0d, 0d, 5f);
        TickNavigation();
        Assert.That(GetProperty(coordinator, "Mode").ToString(), Is.EqualTo("ArrivalReady"));
        Assert.That(GetProperty(coordinator, "ArrivedDestinationPlaceId"), Is.EqualTo("TEST_DESTINATION"));

        TickNavigation();
        Assert.That(GetProperty(coordinator, "Mode").ToString(), Is.EqualTo("ArrivalReady"));
        yield return null;
    }

    [UnityTest]
    public IEnumerator CancelAndRestart_DoNotLeakSessionCompletionState()
    {
        object first = CreateWaypoint("TEST_A", 0d, 0d, 10f);
        object second = CreateWaypoint("TEST_B", 1d, 1d, 10f);
        SetLocation(0d, 0.01d, 5f);

        Assert.That((bool)Invoke(coordinator, "BeginCompassNavigation", "TEST_A", first), Is.True);
        Invoke(coordinator, "CancelNavigation");
        Assert.That(GetProperty(coordinator, "Mode").ToString(), Is.EqualTo("Idle"));
        Assert.That(GetProperty(navigationManager, "IsNavigating"), Is.False);

        Assert.That((bool)Invoke(coordinator, "BeginCompassNavigation", "TEST_B", second), Is.True);
        Assert.That(GetProperty(coordinator, "Mode").ToString(), Is.EqualTo("Navigation"));
        Assert.That(GetProperty(navigationManager, "CurrentWaypoint"), Is.SameAs(second));
        Assert.That(GetProperty(navigationManager, "NavigationCompleted"), Is.False);
        yield return null;
    }

    [UnityTest]
    public IEnumerator HeadingUnavailable_HidesOnlyTheDirectionIndicator()
    {
        object destination = CreateWaypoint("TEST_HEADING", 0d, 0d, 10f);
        SetLocation(0d, 0.001d, 5f);
        Assert.That((bool)Invoke(coordinator, "BeginCompassNavigation", "TEST_HEADING", destination), Is.True);
        TickNavigation();

        GameObject directionIndicator = new("TEST_ONLY_DirectionIndicator");
        Component hud = root.AddComponent(RuntimeType("NavigationHudPresenter"));
        SetPrivateField(hud, "navigationManager", navigationManager);
        SetPrivateField(hud, "coordinator", coordinator);
        SetPrivateField(hud, "directionIndicator", directionIndicator);

        Invoke(hud, "Refresh");
        Assert.That(directionIndicator.activeSelf, Is.False);
        Assert.That(GetProperty(navigationManager, "IsNavigating"), Is.True);

        UnityEngine.Object.Destroy(directionIndicator);
        yield return null;
    }

    [UnityTest]
    public IEnumerator CompassPresenter_AppliesNeedleArtworkCorrectionWithoutRotatingTargetOrbit()
    {
        object destination = CreateWaypoint("TEST_ARROW", 0d, 0d, 10f);
        SetLocation(0d, 0.001d, 5f); // Target bearing is west (270°).
        SetHeading(180d, 5f); // Target is 90° to the right.
        Assert.That((bool)Invoke(coordinator, "BeginCompassNavigation", "TEST_ARROW", destination), Is.True);
        TickNavigation();

        GameObject needleObject = new("TEST_ONLY_Needle", typeof(RectTransform));
        GameObject diamondOrbitObject = new("TEST_ONLY_DiamondOrbit", typeof(RectTransform));
        Component presenter = root.AddComponent(RuntimeType("NavigationArrowPresenter"));
        SetPrivateField(presenter, "navigationManager", navigationManager);
        SetPrivateField(presenter, "compassNeedle", needleObject.GetComponent<RectTransform>());
        SetPrivateField(presenter, "targetDiamondOrbit", diamondOrbitObject.GetComponent<RectTransform>());
        Invoke(presenter, "RefreshPresentation");

        Assert.That(needleObject.activeSelf, Is.True);
        Assert.That(Mathf.DeltaAngle(needleObject.transform.localEulerAngles.z, 276.7f), Is.EqualTo(0f).Within(0.1f));
        Assert.That(Mathf.DeltaAngle(diamondOrbitObject.transform.localEulerAngles.z, 270f), Is.EqualTo(0f).Within(0.1f));
        UnityEngine.Object.Destroy(needleObject);
        UnityEngine.Object.Destroy(diamondOrbitObject);
        yield return null;
    }

    [UnityTest]
    public IEnumerator TestOnlyHarness_CapturesRuntimeDestinationAndUsesProductionArrival()
    {
        Component harness = root.AddComponent(RuntimeType("NavigationDeviceTestHarness"));

        Invoke(harness, "SaveCurrentPositionAsTestDestination");
        Assert.That(GetProperty(harness, "HasSavedTestDestination"), Is.False);

        SetLocation(10d, 10d, 5f);
        Invoke(harness, "SaveCurrentPositionAsTestDestination");
        Assert.That(GetProperty(harness, "HasSavedTestDestination"), Is.True);

        SetLocation(10d, 10.001d, 5f);
        SetHeading(270d, 5f);
        Invoke(harness, "StartNavigationToSavedTestDestination");
        Assert.That(GetProperty(coordinator, "Mode").ToString(), Is.EqualTo("Navigation"));

        SetLocation(10d, 10d, 50f);
        TickNavigation();
        Assert.That(GetProperty(coordinator, "Mode").ToString(), Is.EqualTo("Navigation"));

        SetLocation(10d, 10d, 5f);
        TickNavigation();
        Assert.That(GetProperty(coordinator, "Mode").ToString(), Is.EqualTo("ArrivalReady"));

        Invoke(harness, "CancelNavigation");
        Assert.That(GetProperty(coordinator, "Mode").ToString(), Is.EqualTo("Idle"));
        Assert.That(GetProperty(harness, "HasSavedTestDestination"), Is.True);
        yield return null;
    }

    [Test]
    public void TargetBackedSession_PreservesMultiWaypointProgression()
    {
        object first = CreateWaypoint("TEST_0", 0d, 0d, 10f);
        object second = CreateWaypoint("TEST_1", 0d, 1d, 10f);
        object third = CreateWaypoint("TEST_2", 0d, 2d, 10f);
        ScriptableObject route = ScriptableObject.CreateInstance(RuntimeType("NavigationRouteDefinition"));
        IList serializedWaypoints = (IList)Activator.CreateInstance(
            typeof(System.Collections.Generic.List<>).MakeGenericType(
                RuntimeType("NavigationWaypoint")));
        serializedWaypoints.Add(first);
        serializedWaypoints.Add(second);
        serializedWaypoints.Add(third);
        SetPrivateField(route, "destinationPlaceId", "TEST_DESTINATION");
        SetPrivateField(route, "waypoints", serializedWaypoints);
        object target = Invoke(route, "ToNavigationTarget");
        object session = Activator.CreateInstance(RuntimeType("NavigationSession"));

        Invoke(session, "Begin", target, null);
        Assert.That(GetProperty(session, "CurrentWaypoint"), Is.SameAs(first));
        Assert.That(Invoke(session, "AdvanceCurrentWaypoint").ToString(), Is.EqualTo("Advanced"));
        Assert.That(GetProperty(session, "CurrentWaypoint"), Is.SameAs(second));
        Assert.That(Invoke(session, "AdvanceCurrentWaypoint").ToString(), Is.EqualTo("Advanced"));
        Assert.That(GetProperty(session, "CurrentWaypoint"), Is.SameAs(third));
        Assert.That(Invoke(session, "AdvanceCurrentWaypoint").ToString(), Is.EqualTo("DestinationReached"));
        Assert.That(GetProperty(session, "IsCompleted"), Is.True);
        UnityEngine.Object.DestroyImmediate(route);
    }

    private object CreateWaypoint(string id, double latitude, double longitude, float radius) =>
        Activator.CreateInstance(RuntimeType("NavigationWaypoint"), id, "TEST ONLY " + id, latitude, longitude, radius);

    private void SetLocation(double latitude, double longitude, float accuracy)
    {
        object location = Activator.CreateInstance(RuntimeType("GpsLocationSample"), latitude, longitude, accuracy, Time.realtimeSinceStartupAsDouble);
        SetPrivateField(navigationManager, "editorTestLocation", location);
    }

    private void SetHeading(double trueHeading, float accuracy)
    {
        object heading = Activator.CreateInstance(RuntimeType("HeadingSample"), trueHeading, accuracy, Time.realtimeSinceStartupAsDouble);
        SetPrivateField(headingProvider, "<CurrentHeading>k__BackingField", heading);
        SetPrivateField(navigationManager, "headingProvider", headingProvider);
    }

    private void TickNavigation() =>
        navigationManager.SendMessage("Update", SendMessageOptions.DontRequireReceiver);

    private static Type RuntimeType(string name)
    {
        foreach (Assembly assembly in AppDomain.CurrentDomain.GetAssemblies())
        {
            Type type = assembly.GetType(name);
            if (type != null) return type;
        }
        throw new AssertionException($"Runtime type '{name}' was not found.");
    }

    private static object Invoke(object target, string methodName, params object[] arguments)
    {
        foreach (MethodInfo method in target.GetType().GetMethods(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic))
        {
            if (method.Name != methodName || method.GetParameters().Length != arguments.Length) continue;
            try { return method.Invoke(target, arguments); }
            catch (ArgumentException) { }
        }
        throw new AssertionException($"Method '{methodName}' was not found.");
    }

    private static object GetProperty(object target, string propertyName)
    {
        PropertyInfo property = target.GetType().GetProperty(propertyName, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
        Assert.That(property, Is.Not.Null, $"Missing property '{propertyName}'.");
        return property.GetValue(target);
    }

    private static void SetPrivateField(object target, string fieldName, object value)
    {
        FieldInfo field = target.GetType().GetField(fieldName, BindingFlags.Instance | BindingFlags.NonPublic);
        Assert.That(field, Is.Not.Null, $"Missing test field '{fieldName}'.");
        field.SetValue(target, value);
    }
}
