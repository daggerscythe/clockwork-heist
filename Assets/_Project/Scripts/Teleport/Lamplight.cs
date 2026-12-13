using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

// tells if a point or a surface is inside a lamp's light the same way the toon shader and the purple tint show it
public static class Lamplight
{
    private const float FixtureClearance = 0.5f; // m around the bulb where a hit is the lamp's own fixture and not a wall
    private const float SurfaceLift = 0.05f; // m off a surface where its light is checked so the check never starts inside it

    private static Light[] lamps; // every spot and point light in the loaded floors
    private static int blockMask; // walls floors and props that stop light

    // finds the lamps again whenever a floor loads or unloads
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Init()
    {
        lamps = null;
        SceneManager.sceneLoaded += (scene, mode) => lamps = null;
        SceneManager.sceneUnloaded += scene => lamps = null;
    }

    // true when a lamp reaches the point within its range and cone with no wall in between
    public static bool IsLit(Vector3 point)
    {
        if (lamps == null) FindLamps();
        foreach (Light lamp in lamps)
        {
            if (Reaches(lamp, point)) return true;
        }
        return false;
    }

    // true when a lamp lights a floor or wall at this point the way the toon shader draws it so a face turned away from a lamp stays dark
    public static bool LightsSurface(Vector3 point, Vector3 normal)
    {
        if (lamps == null) FindLamps();
        Vector3 lifted = point + normal * SurfaceLift;
        foreach (Light lamp in lamps)
        {
            if (lamp == null || Vector3.Dot(normal, lamp.transform.position - lifted) <= 0f) continue;
            if (Reaches(lamp, lifted)) return true;
        }
        return false;
    }

    // true when this lamp is on and reaches the point within its range and cone with no wall in between
    private static bool Reaches(Light lamp, Vector3 point)
    {
        if (lamp == null || !lamp.isActiveAndEnabled || lamp.intensity <= 0f) return false;

        Vector3 toPoint = point - lamp.transform.position;
        float distance = toPoint.magnitude;
        if (distance > lamp.range) return false;
        if (lamp.type == LightType.Spot && Vector3.Angle(lamp.transform.forward, toPoint) > lamp.spotAngle / 2f) return false;

        // a wall between the point and the bulb keeps the point dark
        if (distance <= FixtureClearance) return true;
        return !Physics.Raycast(point, -toPoint / distance, distance - FixtureClearance, blockMask, QueryTriggerInteraction.Ignore);
    }

    // collects every spot and point light since the moon never counts
    private static void FindLamps()
    {
        blockMask = ~LayerMask.GetMask("Player", "Enemy", "ShadowVolume", "Interactable", "Ignore Raycast", "Glass");
        List<Light> found = new List<Light>();
        foreach (Light light in Object.FindObjectsByType<Light>(FindObjectsSortMode.None))
            if (light.type == LightType.Spot || light.type == LightType.Point) found.Add(light);
        lamps = found.ToArray();
    }
}