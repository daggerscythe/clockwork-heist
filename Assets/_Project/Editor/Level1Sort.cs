using System.Collections.Generic;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.ProBuilder;

// one time helper that sorts every level 1 object into act then room then kind and drops the (1) from copied names then gets deleted
public static class Level1Sort
{
    private const string UndoName = "Sort Level 1";
    private const float Edge = 0.05f; // m a point may stick out of a room box and still count as inside
    private const float NearOwn = 0.5f; // m a point may be outside its own group's room and still go there without a warning

    // act then the old group it was built in then room then the box it fills as x from to then y from to then z from to
    // smaller boxes come first so they win over the big rooms around them
    private static readonly (string act, string group, string room, float x0, float x1, float y0, float y1, float z0, float z1)[] Rooms =
    {
        ("Act1", "Act1", "D1 Crawlspace", 36.2f, 47f, -0.5f, 1.6f, 12.1f, 13.8f),
        ("Act1", "Act1", "R1 Loading Dock", 0f, 12f, -0.5f, 4.5f, 0f, 12f),
        ("Act1", "Act1", "R2 Collapsed Sorting Room", 12f, 24f, -4.5f, 6.5f, 0f, 12f),
        ("Act1", "Act1", "R3 Staff Corridor", 24f, 32f, -0.5f, 4.5f, 8f, 12f),
        ("Act1", "Act1", "R4 Locker Room", 32f, 40f, -0.5f, 4.5f, 0f, 12f),
        ("Act1", "Act1", "R5 Staff Canteen", 40f, 48f, -0.5f, 4.5f, 0f, 12f),
        ("Act2", "Act2", "D3 Crawlspace", 48.8f, 50.4f, 3.7f, 5.6f, 28f, 32f),
        ("Act2", "Act2", "R6 Post Room", 48f, 64f, -0.5f, 4.5f, 0f, 12f),
        ("Act2", "Act2", "R7 Records Gallery", 48f, 64f, -0.5f, 8.5f, 12f, 28f),
        ("Act2", "Act2", "R8 Cash Cage", 48f, 64f, -0.5f, 3.9f, 28f, 40f),
        ("Act2", "Act2", "R9 Security Vestibule", 48f, 64f, 3.9f, 8.5f, 28f, 44f),
        ("Act2", "Act2", "R10 Guard Room", 48f, 64f, 3.9f, 8.5f, 44f, 56f),
        ("Act3", "North", "D4 Crawlspace", 36f, 48f, 3.7f, 5.6f, 53.8f, 55.4f),
        ("Act3", "North", "R12 Manager's Office", 24f, 36f, 3.9f, 8.5f, 48f, 56f),
        ("Act3", "North", "R13 Archive Loft", 12f, 24f, 3.9f, 8.5f, 48f, 56f),
        ("Act3", "North", "R11 Counting Room", 24f, 40f, -0.5f, 3.9f, 48f, 56f),
        ("Act3", "Lobby", "Grand Lobby", 12f, 48f, -0.5f, 12.5f, 16f, 48f),
        ("Act3", "Construction", "R14 Construction Site", 0f, 12f, -0.5f, 12.5f, 12f, 64.5f),
    };

    // the order rooms show in under their act with each crawlspace after the room it starts from
    private static readonly string[] RoomOrder =
    {
        "R1 Loading Dock", "R2 Collapsed Sorting Room", "R3 Staff Corridor", "R4 Locker Room", "D1 Crawlspace", "R5 Staff Canteen",
        "R6 Post Room", "R7 Records Gallery", "D3 Crawlspace", "R8 Cash Cage", "R9 Security Vestibule", "R10 Guard Room",
        "Grand Lobby", "R11 Counting Room", "R12 Manager's Office", "D4 Crawlspace", "R13 Archive Loft", "R14 Construction Site",
    };

    // the groups the builder and the tutorial setup made which get emptied and removed
    private static readonly HashSet<string> OldGroups = new HashSet<string>
    {
        "Act1", "Act2", "Lobby", "North", "Construction", "Guards", "Patrols", "Hints", "Pickups",
    };

    // scene root objects that are not part of the level and stay where they are
    private static readonly HashSet<string> Keep = new HashSet<string>
    {
        "Player", "HUD", "Systems", "EventSystem", "Directional Light", "TeleportMarker", "ThrowArc", "NavMesh", "Ambience_Lobby", "Tutorial",
    };

    // the kinds inside each room in the order they show
    private static readonly string[] Kinds = { "Floors", "Walls", "Stairs", "Doors", "Lights", "Props", "Pickups", "Guards", "Security", "Triggers" };

    private static readonly string[] FloorWords = { "Floor", "Ceiling", "Ledge", "Balcony", "Gallery", "Deck", "Bridge", "Beam", "Lid" };
    private static readonly string[] WallPrefabs = { "Lobby_Wall", "Gear_Wall", "Belfry_Wall", "Shop_WallHole", "Lobby_Pillar" };

    // sorts everything and reports what it did
    [MenuItem("Tools/Clockwork Heist/Sort Level 1")]
    private static void Sort()
    {
        if (EditorSceneManager.GetActiveScene().name != "Level1")
        {
            EditorUtility.DisplayDialog(UndoName, "Open the Level1 scene first.", "OK");
            return;
        }
        Undo.SetCurrentGroupName(UndoName);

        // every patrol point and the guard who walks it so points end up next to their guard
        Dictionary<Transform, EnemyAI> pointOwner = new Dictionary<Transform, EnemyAI>();
        foreach (EnemyAI guard in Object.FindObjectsByType<EnemyAI>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            SerializedProperty list = new SerializedObject(guard).FindProperty("patrolPoints");
            for (int i = 0; i < list.arraySize; i++)
                if (list.GetArrayElementAtIndex(i).objectReferenceValue is Transform point) pointOwner[point] = guard;
        }

        // gather the old groups' children and the loose objects at the root
        List<(GameObject go, string oldGroup)> items = new List<(GameObject, string)>();
        List<GameObject> oldGroups = new List<GameObject>();
        foreach (GameObject root in EditorSceneManager.GetActiveScene().GetRootGameObjects())
        {
            if (Keep.Contains(root.name)) continue;
            if (OldGroups.Contains(root.name))
            {
                oldGroups.Add(root);
                foreach (Transform child in root.transform) items.Add((child.gameObject, root.name));
            }
            else items.Add((root, null));
        }

        // the old groups get out of the way of the new acts with the same names
        foreach (GameObject group in oldGroups) Undo.RecordObject(group, UndoName);
        foreach (GameObject group in oldGroups) group.name = "Old " + group.name;

        // guards first so their patrol points can follow them
        items.Sort((a, b) => (b.go.GetComponent<EnemyAI>() != null).CompareTo(a.go.GetComponent<EnemyAI>() != null));
        Dictionary<EnemyAI, Transform> guardRoom = new Dictionary<EnemyAI, Transform>();
        Dictionary<string, Transform> folders = new Dictionary<string, Transform>();
        List<string> guessed = new List<string>();
        int renamed = 0;

        foreach ((GameObject go, string oldGroup) in items)
        {
            string kind;
            int roomIndex;
            if (pointOwner.TryGetValue(go.transform, out EnemyAI owner) && guardRoom.ContainsKey(owner))
            {
                kind = "Guards";
                roomIndex = RoomIndexOf(guardRoom[owner]);
            }
            else
            {
                kind = KindOf(go, pointOwner.ContainsKey(go.transform));
                roomIndex = FindRoom(go, oldGroup, out bool guess);
                if (guess) guessed.Add(go.name);
            }

            Transform folder = Folder(folders, roomIndex, kind);
            Undo.SetTransformParent(go.transform, folder, UndoName);
            EnemyAI ai = go.GetComponent<EnemyAI>();
            if (ai != null) guardRoom[ai] = folder.parent;

            // a copy keeps the name of the original without the (1)
            string clean = Regex.Replace(go.name, @" \(\d+\)$", "");
            if (clean != go.name)
            {
                Undo.RecordObject(go, UndoName);
                go.name = clean;
                renamed++;
            }
        }

        // tidy order inside every kind folder and drop the old groups once empty
        foreach (Transform folder in folders.Values) SortChildren(folder);
        int leftovers = 0;
        foreach (GameObject group in oldGroups)
        {
            if (group.transform.childCount == 0) Undo.DestroyObjectImmediate(group);
            else leftovers++;
        }

        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        string report = "Sorted " + items.Count + " objects and removed the (1) from " + renamed + " names.";
        if (guessed.Count > 0) report += "\n\nOutside every room, put in the nearest one (check these):\n" + string.Join("\n", guessed);
        if (leftovers > 0) report += "\n\n" + leftovers + " old groups still hold something and were kept.";
        EditorUtility.DisplayDialog(UndoName, report + "\n\nSave the scene.", "OK");
    }

    // which kind of thing an object is from its parts and its name
    private static string KindOf(GameObject go, bool isPatrolPoint)
    {
        if (go.GetComponent<EnemyAI>() != null || isPatrolPoint) return "Guards";
        if (go.GetComponentInChildren<SecurityCamera>(true) != null || go.GetComponentInChildren<Alarm>(true) != null) return "Security";
        if (go.GetComponentInChildren<Light>(true) != null) return "Lights";
        if (go.GetComponent<GadgetPickup>() != null || go.GetComponent<Loot>() != null || go.GetComponent<ObjectivePickup>() != null) return "Pickups";
        if (go.GetComponent<HintTrigger>() != null || go.GetComponent<Checkpoint>() != null || go.GetComponent<LevelExit>() != null) return "Triggers";

        string prefab = PrefabName(go);
        if (go.GetComponentInChildren<Door>(true) != null || prefab.StartsWith("Door_")) return "Doors";
        if (prefab.StartsWith("Kit_Stairs") || Regex.IsMatch(go.name, @"^S\d+( |$)")) return "Stairs";
        foreach (string wall in WallPrefabs) if (prefab.StartsWith(wall)) return "Walls";

        // blocks are floors or walls by their name
        if (go.GetComponent<ProBuilderMesh>() != null)
        {
            foreach (string word in FloorWords) if (go.name.Contains(word)) return "Floors";
            return "Walls";
        }
        return "Props";
    }

    // the prefab an object was placed from or empty for a plain object
    private static string PrefabName(GameObject go)
    {
        GameObject source = PrefabUtility.GetCorrespondingObjectFromSource(go);
        return source != null ? source.name : "";
    }

    // the room from the name like R7 or D1 first then from where the object is
    private static int FindRoom(GameObject go, string oldGroup, out bool guess)
    {
        guess = false;
        Match code = Regex.Match(go.name, @"^(R\d+|D\d) ");
        if (code.Success)
        {
            for (int i = 0; i < Rooms.Length; i++)
                if (Rooms[i].room.StartsWith(code.Groups[1].Value + " ")) return i;
        }

        // on a boundary the room from the object's old group wins
        Vector3 spot = SpotOf(go);
        int first = -1;
        for (int i = 0; i < Rooms.Length; i++)
        {
            if (DistanceTo(i, spot) > Edge) continue;
            if (Rooms[i].group == oldGroup) return i;
            if (first < 0) first = i;
        }
        if (first >= 0) return first;

        // just outside its own group's rooms like a wall half a wall thick past the line
        int nearest = 0;
        float best = float.MaxValue;
        for (int i = 0; i < Rooms.Length; i++)
        {
            float distance = DistanceTo(i, spot) - (Rooms[i].group == oldGroup ? NearOwn : 0f);
            if (distance < best)
            {
                best = distance;
                nearest = i;
            }
        }
        guess = DistanceTo(nearest, spot) > NearOwn;
        return nearest;
    }

    // the point that stands for an object which is the bulb for a lamp and the middle of what it shows for the rest
    private static Vector3 SpotOf(GameObject go)
    {
        Light light = go.GetComponentInChildren<Light>(true);
        if (light != null) return light.transform.position;

        Renderer[] renderers = go.GetComponentsInChildren<Renderer>(true);
        if (renderers.Length > 0)
        {
            Bounds bounds = renderers[0].bounds;
            foreach (Renderer r in renderers) bounds.Encapsulate(r.bounds);
            return bounds.center;
        }
        Collider box = go.GetComponent<Collider>();
        return box != null ? box.bounds.center : go.transform.position;
    }

    // how far a point is outside a room box
    private static float DistanceTo(int i, Vector3 p)
    {
        var r = Rooms[i];
        Vector3 closest = new Vector3(Mathf.Clamp(p.x, r.x0, r.x1), Mathf.Clamp(p.y, r.y0, r.y1), Mathf.Clamp(p.z, r.z0, r.z1));
        return Vector3.Distance(p, closest);
    }

    // the room number of a room object made by this script
    private static int RoomIndexOf(Transform room)
    {
        for (int i = 0; i < Rooms.Length; i++) if (Rooms[i].room == room.name) return i;
        return 0;
    }

    // the act then room then kind folder for an object made the first time it is needed
    private static Transform Folder(Dictionary<string, Transform> folders, int roomIndex, string kind)
    {
        string act = Rooms[roomIndex].act;
        string room = Rooms[roomIndex].room;
        Transform actFolder = Child(folders, act, null, act);
        Transform roomFolder = Child(folders, act + "/" + room, actFolder, room);
        return Child(folders, act + "/" + room + "/" + kind, roomFolder, kind);
    }

    // an empty folder at the origin under a parent or at the scene root
    private static Transform Child(Dictionary<string, Transform> folders, string key, Transform parent, string name)
    {
        if (folders.TryGetValue(key, out Transform found)) return found;
        GameObject folder = new GameObject(name);
        Undo.RegisterCreatedObjectUndo(folder, UndoName);
        if (parent != null) folder.transform.SetParent(parent, false);
        folders[key] = folder.transform;

        // rooms and kinds take their place in the list right away
        if (parent == null) return folder.transform;
        SortChildren(parent);
        return folder.transform;
    }

    // puts children in order so rooms and kinds follow their lists and names read 1 2 10 not 1 10 2
    private static void SortChildren(Transform parent)
    {
        List<Transform> children = new List<Transform>();
        foreach (Transform child in parent) children.Add(child);
        children.Sort((a, b) => Order(a).CompareTo(Order(b)) != 0 ? Order(a).CompareTo(Order(b)) : NaturalKey(a.name).CompareTo(NaturalKey(b.name)));
        for (int i = 0; i < children.Count; i++) children[i].SetSiblingIndex(i);
    }

    // where a room or kind folder goes in its list and everything else comes after by name
    private static int Order(Transform t)
    {
        int kind = System.Array.IndexOf(Kinds, t.name);
        if (kind >= 0) return kind;
        int room = System.Array.IndexOf(RoomOrder, t.name);
        if (room >= 0) return room;
        return 1000;
    }

    // a name with its numbers padded so 2 comes before 10
    private static string NaturalKey(string name)
    {
        return Regex.Replace(name, @"\d+", m => m.Value.PadLeft(4, '0'));
    }
}
