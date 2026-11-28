using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.ProBuilder;

// one time helper that shrinks the grand lobby rebuilds the construction site smaller and moves the exit into the lobby then gets deleted
public static class Level1Remodel
{
    private const float Wall = 0.3f; // m wall thickness
    private const float Near = 0.3f; // m two positions closer than this are the same spot
    private const int DoorSlot = 33; // m x of the front doors the wall clock and the exit hole on the new south wall
    private const float CrawlFloor = 8.02f; // m top of the exit crawlspace floor just above the hole bottom
    private const string Site = "R14 Construction Site"; // the room that gets rebuilt

    private static readonly Vector3 TellerShift = new Vector3(2f, 0f, 24f + 14.5f * 20f / 24f - 34.5f); // m the teller line desks and ropes move as one block

    // construction site objects that move into the new room with their kind folder name and old and new spot
    private static readonly (string kind, string name, Vector3 from, Vector3 to)[] SiteMoves =
    {
        ("Stairs", "S6", new Vector3(6f, 0f, 15.19f), new Vector3(11f, 0f, 27.19f)),
        ("Stairs", "S6 Landing", new Vector3(6f, 3.9f, 20.6f), new Vector3(11f, 3.9f, 32.6f)),
        ("Stairs", "S7", new Vector3(2f, 4f, 45.19f), new Vector3(7.15f, 4f, 37.19f)),
        ("Guards", "G12", new Vector3(8f, 0f, 18f), new Vector3(13f, 0f, 27f)),
        ("Guards", "G12_A", new Vector3(8f, 0f, 18f), new Vector3(13f, 0f, 27f)),
        ("Guards", "G12_B", new Vector3(8f, 0f, 46f), new Vector3(13f, 0f, 46f)),
        ("Guards", "G13", new Vector3(2.5f, 4f, 40f), new Vector3(8.5f, 4f, 26.5f)),
        ("Lights", "Light_Lantern", new Vector3(2.24f, 4.46f, 56.55f), new Vector3(9.5f, 8.46f, 47.3f)),
        ("Lights", "Light_Pendant", new Vector3(8.34f, 12f, 25.55f), new Vector3(12f, 12f, 30f)),
        ("Lights", "Light_CageLamp", new Vector3(0.19f, 9.55f, 25f), new Vector3(6.19f, 9.55f, 30f)),
        ("Lights", "Light_CageLamp", new Vector3(0.19f, 9.55f, 34.5f), new Vector3(6.19f, 9.55f, 41f)),
        ("Lights", "Light_CageLamp", new Vector3(7f, 9.55f, 12.3f), new Vector3(11f, 9.55f, 24.3f)),
        ("Lights", "Light_CageLamp", new Vector3(11.81f, 9.39f, 35.22f), new Vector3(15.81f, 9.39f, 31f)),
        ("Props", "Prop_Crate", new Vector3(10.5f, 0f, 20f), new Vector3(14.6f, 0f, 25f)),
        ("Props", "Prop_Crate", new Vector3(10.5f, 1.01f, 20f), new Vector3(14.6f, 1.01f, 25f)),
        ("Props", "Prop_Crate", new Vector3(2f, 0f, 30f), new Vector3(7.2f, 0f, 30f)),
        ("Props", "Prop_Crate", new Vector3(3f, 0f, 52f), new Vector3(7.2f, 0f, 46f)),
        ("Props", "Prop_Crate", new Vector3(1.04f, 4f, 15.35f), new Vector3(7f, 4f, 25f)),
        ("Props", "Prop_Crate", new Vector3(0.89f, 4f, 57.25f), new Vector3(15f, 8f, 47.2f)),
        ("Props", "Prop_Crate_Small", new Vector3(10.8f, 0f, 40f), new Vector3(15.2f, 0f, 35f)),
        ("Props", "Prop_Crate_Small", new Vector3(1.29f, 4f, 56.11f), new Vector3(14.1f, 8f, 47.3f)),
        ("Props", "Prop_Crate_Stash", new Vector3(10f, 0f, 30f), new Vector3(14.6f, 0f, 44f)),
        ("Props", "Prop_Crate_Stash", new Vector3(0.74f, 4f, 25.05f), new Vector3(6.9f, 4f, 31f)),
        ("Props", "Prop_Crate_Stash", new Vector3(10.85f, 8f, 58.72f), new Vector3(7f, 8f, 47f)),
        ("Pickups", "P15", new Vector3(10f, 0f, 44f), new Vector3(7.2f, 1.01f, 46f)),
        ("Pickups", "P16", new Vector3(11.47f, 8f, 57.74f), new Vector3(15f, 9.01f, 47.2f)),
        ("Pickups", "CoinPile", new Vector3(0.87f, 5f, 15.47f), new Vector3(6.83f, 5f, 25.12f)),
        ("Pickups", "K9", new Vector3(1.18f, 5.1f, 15.02f), new Vector3(7.14f, 5.1f, 24.67f))
    };

    // construction site lamps the smaller room doesn't need
    private static readonly (string kind, string name, Vector3 at)[] SiteRemovals =
    {
        ("Lights", "Light_Pendant", new Vector3(8.34f, 12f, 42.05f)),
        ("Lights", "Light_CageLamp", new Vector3(0.19f, 9.55f, 16.5f)),
        ("Lights", "Light_CageLamp", new Vector3(0.19f, 9.55f, 44f)),
        ("Lights", "Light_CageLamp", new Vector3(0.24f, 11.42f, 51.52f)),
        ("Lights", "Light_CageLamp", new Vector3(11.62f, 11.49f, 56.04f)),
        ("Lights", "Light_CageLamp", new Vector3(6f, 11.62f, 59.7f))
    };

    // the lobby loses 4 m on its west side and 4 m on its south side while the east and north walls stay
    // the 4 m band along the west wall moves with it and the floor between the bands squeezes in
    private static float MapX(float x)
    {
        if (x <= 16f) return x + 4f;
        if (x >= 44f) return x;
        return 20f + (x - 16f) * 24f / 28f;
    }

    // the same for north and south with the band along the south wall
    private static float MapZ(float z)
    {
        if (z <= 20f) return z + 4f;
        if (z >= 44f) return z;
        return 24f + (z - 20f) * 20f / 24f;
    }

    // a point moved to where it belongs in the smaller lobby
    private static Vector3 Map(Vector3 p)
    {
        return new Vector3(MapX(p.x), p.y, MapZ(p.z));
    }

    // runs the whole remodel once after checking that everything it needs is there
    [MenuItem("Tools/Clockwork Heist/Remodel Level 1")]
    private static void Remodel()
    {
        if (EditorSceneManager.GetActiveScene().name != "Level1")
        {
            EditorUtility.DisplayDialog("Remodel Level 1", "Open the Level1 scene first.", "OK");
            return;
        }

        string problem = Check();
        if (problem != null)
        {
            EditorUtility.DisplayDialog("Remodel Level 1", "Nothing was changed.\n\n" + problem, "OK");
            return;
        }
        if (!EditorUtility.DisplayDialog("Remodel Level 1", "Everything the remodel needs is there. Shrink the lobby, rebuild the construction site and move the exit? Undo can't take this back, so commit first.", "Remodel", "Cancel")) return;

        try
        {
            RemodelLobby();
            RemodelLoft();
            RebuildConstruction();
            BuildExitCrawlspace(Object.FindAnyObjectByType<LevelExit>());
        }
        catch (System.Exception e)
        {
            EditorUtility.DisplayDialog("Remodel Level 1", "The remodel stopped halfway:\n" + e.Message + "\n\nDon't save. Restore Level1.unity from git and send this message.", "OK");
            return;
        }

        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        EditorUtility.DisplayDialog("Remodel Level 1", "Done. Save the scene and bake the NavMesh next.", "OK");
    }

    // finds every object the remodel needs before it changes anything and says what is missing or already changed
    private static string Check()
    {
        if (GameObject.Find("/Act3/D5 Service Crawlspace") != null
            || GameObject.Find("/Act3/Grand Lobby/Walls/South Upper West") != null
            || GameObject.Find("/Act3/R13 Archive Loft/Walls/R13 West") != null)
            return "Level 1 was already remodeled, fully or partly. Restore Level1.unity from git first.";

        LevelExit exit = Object.FindAnyObjectByType<LevelExit>();
        if (exit == null) return "There is no LevelExit in the scene.";
        if (new SerializedObject(exit).FindProperty("key") == null) return "Give LevelExit its key field first (guide Part 2e).";

        try
        {
            Transform walls = Folder("Grand Lobby", "Walls");
            if (!Same(Named(walls, "West Upper").GetComponent<MeshRenderer>().bounds.center.x, 12f))
                return "The lobby walls were already moved. Restore Level1.unity from git first.";
            CheckRow(Row(walls, true, 16f, -1f), "the south wall row", 18);
            CheckRow(Row(walls, false, 12f, 0f), "the west wall row", 16);
            CheckRow(Row(walls, false, 12f, 4f), "the upper west wall row", 16);
            Find(walls, "Lobby_Wall_Door", 15f, 4f, 48f);
            Named(walls, "South Upper");
            Named(walls, "Boards");
            foreach (string kind in new[] { "Floors", "Stairs", "Lights", "Props", "Security", "Pickups", "Doors", "Guards" }) Folder("Grand Lobby", kind);

            Find(Folder("R13 Archive Loft", "Walls"), "Shop_WallHole", 12f, 4f, 53f);
            Named(Folder("R13 Archive Loft", "Walls"), "R13 North");
            Named(Folder("R13 Archive Loft", "Props"), "Prop_Crate_Stash");

            foreach (var move in SiteMoves) Find(Folder(Site, move.kind), move.name, move.from.x, move.from.y, move.from.z);
            foreach (var removal in SiteRemovals) Find(Folder(Site, removal.kind), removal.name, removal.at.x, removal.at.y, removal.at.z);
            Transform siteFloors = Folder(Site, "Floors");
            Transform siteWalls = Folder(Site, "Walls");
            Kind(Named(siteFloors, "Floor Dark"));
            Named(siteFloors, "Deck A");
            Named(siteFloors, "Ceiling");
            Named(siteWalls, "West");
            Named(siteWalls, "Post");
            Folder(Site, "Doors");

            Kind(Named(Folder("D4 Crawlspace", "Floors"), "D4 Floor"));
            Named(Folder("R12 Manager's Office", "Pickups"), "Keycard");
            Load("Guard");
            Load("CoinPile");
            Load("Pickup_SleepDart");
            Load("Pickup_Decoy");
        }
        catch (System.Exception e)
        {
            return e.Message;
        }
        return null;
    }

    // the lobby walls floors and everything in it
    private static void RemodelLobby()
    {
        // walls and kit rows
        Transform walls = Folder("Grand Lobby", "Walls");
        List<Transform> southRow = Row(walls, true, 16f, -1f);
        List<Transform> westGround = Row(walls, false, 12f, 0f);
        List<Transform> westUpper = Row(walls, false, 12f, 4f);
        Transform loftDoor = Find(walls, "Lobby_Wall_Door", 15f, 4f, 48f);
        Transform southUpper = Named(walls, "South Upper");
        foreach (Transform t in Children(walls))
        {
            Vector3 p = t.position;
            if (t == loftDoor || t == southUpper || southRow.Contains(t) || westGround.Contains(t) || westUpper.Contains(t)) continue;

            // kit pieces on the north wall west of the new corner go and so does the slot the loft door moves into
            if (IsKit(t))
            {
                if (Same(p.z, 48f) && (p.x < 16f || (Same(p.x, 17f) && Same(p.y, 4f)))) Object.DestroyImmediate(t.gameObject);
            }
            else if (t.name == "Lobby_Pillar") t.position = Same(p.x, 16f) && Same(p.z, 44.66f) ? new Vector3(19.55f, p.y, p.z) : Map(p);
            else if (t.name == "Boards") t.position += new Vector3(4f, 0f, 4f);
            else if (t.GetComponent<ProBuilderMesh>() != null) Reshape(t, Map);
        }

        // the loft door moves one slot east so it still opens onto the north gallery
        loftDoor.position = new Vector3(17f, 4f, 48f);

        // kit rows on their new lines with the doorway and the hole on their own slots
        Reslot(southRow, "Lobby_Wall_Door", DoorSlot, true, 20f, 17, 47);
        Reslot(westGround, "Lobby_Wall_Door", 27, false, 16f, 21, 47);
        Reslot(westUpper, "Shop_WallHole", 37, false, 16f, 21, 47);

        // plain damask above the south kit row with a 2 m gap high up for the exit hole
        Material damask = southUpper.GetComponent<MeshRenderer>().sharedMaterial;
        Object.DestroyImmediate(southUpper.gameObject);
        Block(walls, "South Upper", 16f, 48f, 4f, 8f, 20f - Wall / 2, 20f + Wall / 2, damask);
        Block(walls, "South Upper West", 16f, DoorSlot - 1f, 8f, 12f, 20f - Wall / 2, 20f + Wall / 2, damask);
        Block(walls, "South Upper East", DoorSlot + 1f, 48f, 8f, 12f, 20f - Wall / 2, 20f + Wall / 2, damask);

        // floors galleries and the ceiling stretch to the new walls
        // the beams only get shorter and keep their width so the player can still land on them
        foreach (Transform t in Children(Folder("Grand Lobby", "Floors")))
        {
            if (!t.name.StartsWith("Beam"))
            {
                Reshape(t, Map);
                continue;
            }
            float middle = t.GetComponent<MeshRenderer>().bounds.center.z;
            float shift = MapZ(middle) - middle;
            Reshape(t, p => new Vector3(MapX(p.x), p.y, p.z + shift));
        }

        // the east stairs stay against the east gallery and move with the south band
        // the west stairs move with the west gallery and the landing beside it squeezes like the gallery
        foreach (Transform t in Children(Folder("Grand Lobby", "Stairs")))
        {
            if (t.name.StartsWith("S3")) t.position += new Vector3(0f, 0f, 4f);
            else if (t.name == "S4") t.position += new Vector3(4f, 0f, MapZ(36f) - 36f);
            else if (t.name == "S4 Landing") Reshape(t, p => new Vector3(p.x + 4f, p.y, MapZ(p.z)));
        }

        // lamps on the north wall stay by its doors and windows and the desk lamps go with the desks
        foreach (Transform t in Children(Folder("Grand Lobby", "Lights")))
        {
            if (t.position.z > 47.5f) continue;
            t.position = t.name == "Light_BankersLamp" ? t.position + TellerShift : Map(t.position);
        }

        foreach (Transform t in Children(Folder("Grand Lobby", "Props")))
        {
            if (IsTellerLine(t.name)) t.position += TellerShift;
            else if (t.name == "Prop_WallClock") t.position = new Vector3(DoorSlot, t.position.y, MapZ(t.position.z));
            else t.position = Map(t.position);
        }

        // the camera stays on the north wall and the alarm moves with the west wall
        foreach (Transform t in Children(Folder("Grand Lobby", "Security")))
            if (t.name != "C2") t.position = Map(t.position);

        foreach (Transform t in Children(Folder("Grand Lobby", "Pickups"))) t.position = Map(t.position);

        // the front doors go with their doorway and the counting room and office doors stay
        foreach (Transform t in Children(Folder("Grand Lobby", "Doors")))
            if (t.name == "Door_Double") t.position = new Vector3(DoorSlot, t.position.y, 20f);

        // g8 guards the counting room door and g9 turns at the office door so both stay
        foreach (Transform t in Children(Folder("Grand Lobby", "Guards")))
            if (t.name != "G8" && t.name != "G9_B") t.position = Map(t.position);
    }

    // the loft loses its hole to the old construction site and its crate moves clear of the new door
    private static void RemodelLoft()
    {
        Transform walls = Folder("R13 Archive Loft", "Walls");
        Material plaster = Named(walls, "R13 North").GetComponent<MeshRenderer>().sharedMaterial;
        Object.DestroyImmediate(Find(walls, "Shop_WallHole", 12f, 4f, 53f).gameObject);
        Block(walls, "R13 West", 12f - Wall / 2, 12f + Wall / 2, 4f, 8f, 48f, 56f, plaster);

        Transform crate = Named(Folder("R13 Archive Loft", "Props"), "Prop_Crate_Stash");
        crate.position = new Vector3(20.4f, crate.position.y, crate.position.z);
    }

    // a smaller construction site west of the lobby from x 6 to 16 and z 24 to 48 kept for loot and a few guards
    private static void RebuildConstruction()
    {
        Transform floors = Folder(Site, "Floors");
        Transform walls = Folder(Site, "Walls");

        // the old site's materials and footstep sound carry over to the new blocks
        Transform oldGround = Named(floors, "Floor Dark");
        Material walnut = oldGround.GetComponent<MeshRenderer>().sharedMaterial;
        Material deckWood = Named(floors, "Deck A").GetComponent<MeshRenderer>().sharedMaterial;
        Material plaster = Named(floors, "Ceiling").GetComponent<MeshRenderer>().sharedMaterial;
        Material brick = Named(walls, "West").GetComponent<MeshRenderer>().sharedMaterial;
        Material postWood = Named(walls, "Post").GetComponent<MeshRenderer>().sharedMaterial;
        int wood = Kind(oldGround);

        // stairs guards lamps crates and loot move into the new room and the extra lamps go
        foreach (var move in SiteMoves) Find(Folder(Site, move.kind), move.name, move.from.x, move.from.y, move.from.z).position = move.to;
        foreach (var removal in SiteRemovals) Object.DestroyImmediate(Find(Folder(Site, removal.kind), removal.name, removal.at.x, removal.at.y, removal.at.z).gameObject);

        // g13 now walks deck a and g15 watches deck b
        Transform guards = Folder(Site, "Guards");
        Transform g13 = Named(guards, "G13");
        g13.rotation = Quaternion.identity;
        Patrol(g13, guards, 3f, new Vector3(8.5f, 4f, 26.5f), new Vector3(8.5f, 4f, 33.5f));
        Transform g15 = Spawn(guards, "Guard", "G15", 13.5f, 8f, 45.5f);
        g15.rotation = Quaternion.Euler(0f, -90f, 0f);

        // more loot so the room pays for the detour
        Transform pickups = Folder(Site, "Pickups");
        Coins(pickups, "P17", 15, 14.6f, 2.02f, 25f);
        Coins(pickups, "P18", 15, 9.4f, 4f, 46.5f);
        Coins(pickups, "P19", 10, 12f, 8f, 47.3f);
        Gadget(pickups, "K10", "Pickup_SleepDart", 3, 10.5f, 8f, 43.5f);
        Gadget(pickups, "K11", "Pickup_Decoy", 2, 14.2f, 0f, 36.6f);

        // the old shell the exit door and the shaft go
        foreach (Transform t in Children(floors)) Object.DestroyImmediate(t.gameObject);
        foreach (Transform t in Children(walls)) Object.DestroyImmediate(t.gameObject);
        Object.DestroyImmediate(Folder(Site, "Doors").gameObject);

        // the new shell with the lobby's west wall as its east wall
        SetKind(Block(floors, "Floor", 6f, 16f, -0.2f, 0f, 24f, 48f, walnut), wood);
        Block(floors, "Ceiling", 6f, 16f, 12f, 12.2f, 24f, 48f, plaster);
        Block(walls, "West", 6f - Wall / 2, 6f + Wall / 2, 0f, 12f, 24f, 48f, brick);
        Block(walls, "South", 6f, 16f, 0f, 12f, 24f - Wall / 2, 24f + Wall / 2, brick);
        Block(walls, "North", 6f, 16f, 0f, 12f, 48f - Wall / 2, 48f + Wall / 2, brick);

        // deck a along the west wall the bridge from the west gallery hole and deck b at the north end
        SetKind(Block(floors, "Deck A", 6.15f, 10f, 3.8f, 4f, 24.15f, 47.85f, deckWood), wood);
        SetKind(Block(floors, "Bridge", 10f, 15.85f, 3.8f, 4f, 36f, 38f, deckWood), wood);
        SetKind(Block(floors, "Deck B", 6.15f, 15.85f, 7.8f, 8f, 42f, 47.85f, deckWood), wood);
        foreach (float z in new[] { 26f, 30.5f, 35f, 40f, 45f }) Block(walls, "Post", 9.8f, 10f, 0f, 3.8f, z, z + 0.2f, postWood);
    }

    // a crawlspace behind the gap in the south wall that holds the level exit
    private static void BuildExitCrawlspace(LevelExit exit)
    {
        GameObject root = new GameObject("D5 Service Crawlspace");
        root.transform.SetParent(GameObject.Find("/Act3").transform, false);
        Transform floors = NewFolder(root.transform, "Floors");
        Transform walls = NewFolder(root.transform, "Walls");
        Transform triggers = NewFolder(root.transform, "Triggers");

        // iron like duct d4 with its metal footsteps
        Transform d4Floor = Named(Folder("D4 Crawlspace", "Floors"), "D4 Floor");
        Material iron = d4Floor.GetComponent<MeshRenderer>().sharedMaterial;
        float x0 = DoorSlot - 0.6f, x1 = DoorSlot + 0.6f, back = 13.9f, front = 20f - Wall / 2, lid = CrawlFloor + 1.4f;
        SetKind(Block(floors, "D5 Floor", x0, x1, CrawlFloor - 0.2f, CrawlFloor, back, front, iron), Kind(d4Floor));
        Block(floors, "D5 Lid", x0 - 0.1f, x1 + 0.1f, lid, lid + 0.1f, back, front, iron);
        Block(walls, "D5 West Side", x0 - 0.1f, x0, CrawlFloor, lid, back, front, iron);
        Block(walls, "D5 East Side", x1, x1 + 0.1f, CrawlFloor, lid, back, front, iron);
        Block(walls, "D5 End", x0 - 0.1f, x1 + 0.1f, CrawlFloor, lid, back - 0.1f, back, iron);

        // the exit sits at the far end and stays shut until the keycard is taken
        // its old folder in the construction site is left empty and goes
        Transform oldFolder = exit.transform.parent;
        exit.transform.SetParent(triggers, true);
        if (oldFolder != null && oldFolder.childCount == 0) Object.DestroyImmediate(oldFolder.gameObject);
        exit.transform.SetPositionAndRotation(new Vector3(DoorSlot, CrawlFloor + 0.7f, 15f), Quaternion.identity);
        exit.transform.localScale = new Vector3(1.2f, 1.4f, 1.6f);
        SerializedObject so = new SerializedObject(exit);
        so.FindProperty("key").objectReferenceValue = Named(Folder("R12 Manager's Office", "Pickups"), "Keycard").GetComponent<ObjectivePickup>();
        so.FindProperty("lockedText").stringValue = "Locked. The manager's keycard opens the service hatch.";
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    // a kind folder under a room in act 3
    private static Transform Folder(string room, string kind)
    {
        GameObject folder = GameObject.Find("/Act3/" + room + "/" + kind);
        if (folder == null) throw new System.Exception("Can't find Act3/" + room + "/" + kind + ".");
        return folder.transform;
    }

    // a new empty kind folder under a room
    private static Transform NewFolder(Transform room, string name)
    {
        Transform folder = new GameObject(name).transform;
        folder.SetParent(room, false);
        return folder;
    }

    // a copy of the child list so children can be moved or deleted while going through it
    private static List<Transform> Children(Transform parent)
    {
        List<Transform> list = new List<Transform>();
        foreach (Transform t in parent) list.Add(t);
        return list;
    }

    // true when two numbers are the same spot
    private static bool Same(float a, float b)
    {
        return Mathf.Abs(a - b) < Near;
    }

    // true for the 2 m lobby kit wall pieces and the wall hole
    private static bool IsKit(Transform t)
    {
        return t.name.StartsWith("Lobby_Wall") || t.name == "Shop_WallHole";
    }

    // true for the counters desks chairs and ropes of the teller line
    private static bool IsTellerLine(string name)
    {
        return name == "Prop_TellerCounter" || name == "Prop_Desk" || name == "Prop_Chair" || name == "Prop_Stanchion" || name == "Prop_VelvetRope";
    }

    // the kit pieces on one wall line along x at a z or along z at an x and at a height or any height when below 0
    private static List<Transform> Row(Transform walls, bool alongX, float line, float height)
    {
        List<Transform> row = new List<Transform>();
        foreach (Transform t in walls)
        {
            if (!IsKit(t)) continue;
            bool onLine = Same(alongX ? t.position.z : t.position.x, line);
            if (onLine && (height < 0f || Same(t.position.y, height))) row.Add(t);
        }
        return row;
    }

    // a kit row must have its pieces and exactly one special piece or the scene isn't the one the remodel was made for
    private static void CheckRow(List<Transform> row, string what, int pieces)
    {
        int special = row.FindAll(t => t.name != "Lobby_Wall").Count;
        if (row.Count != pieces || special != 1)
            throw new System.Exception(what + " has " + row.Count + " pieces with " + special + " doors or holes, expected " + pieces + " with 1.");
    }

    // the child with this name
    private static Transform Named(Transform folder, string name)
    {
        Transform t = folder.Find(name);
        if (t == null) throw new System.Exception("Can't find " + name + " in " + folder.name + ".");
        return t;
    }

    // the child with this name standing at this spot
    private static Transform Find(Transform folder, string name, float x, float y, float z)
    {
        Vector3 spot = new Vector3(x, y, z);
        foreach (Transform t in folder)
            if (t.name == name && Vector3.Distance(t.position, spot) < Near) return t;
        throw new System.Exception("Can't find " + name + " at " + spot + " in " + folder.name + ".");
    }

    // the footstep sound of a floor block
    private static int Kind(Transform floor)
    {
        FloorSurface surface = floor.GetComponent<FloorSurface>();
        if (surface == null) throw new System.Exception(floor.name + " has no Floor Surface.");
        return new SerializedObject(surface).FindProperty("kind").enumValueIndex;
    }

    // gives a new floor block a footstep sound
    private static void SetKind(Transform floor, int kind)
    {
        SerializedObject so = new SerializedObject(floor.gameObject.AddComponent<FloorSurface>());
        so.FindProperty("kind").enumValueIndex = kind;
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    // moves every corner of a probuilder block and rebuilds its mesh texture and collider
    private static void Reshape(Transform t, System.Func<Vector3, Vector3> map)
    {
        ProBuilderMesh mesh = t.GetComponent<ProBuilderMesh>();
        List<Vector3> positions = new List<Vector3>(mesh.positions);
        for (int i = 0; i < positions.Count; i++) positions[i] = t.InverseTransformPoint(map(t.TransformPoint(positions[i])));
        mesh.positions = positions;
        mesh.ToMesh();
        mesh.Refresh();
        MeshCollider collider = t.GetComponent<MeshCollider>();
        if (collider != null)
        {
            collider.sharedMesh = null;
            collider.sharedMesh = t.GetComponent<MeshFilter>().sharedMesh;
        }
        EditorUtility.SetDirty(mesh);
    }

    // puts a row of 2 m kit walls on new slots with its one special piece on its own slot and deletes the plain pieces left over
    private static void Reslot(List<Transform> row, string special, int specialSlot, bool alongX, float line, int first, int last)
    {
        Transform odd = row.Find(t => t.name == special);
        List<Transform> plain = row.FindAll(t => t.name != special);
        plain.Sort((a, b) => (alongX ? a.position.x : a.position.z).CompareTo(alongX ? b.position.x : b.position.z));

        int next = 0;
        for (int slot = first; slot <= last; slot += 2)
        {
            Transform piece = slot == specialSlot ? odd : plain[next++];
            float y = piece.position.y;
            piece.position = alongX ? new Vector3(slot, y, line) : new Vector3(line, y, slot);
        }
        for (int i = next; i < plain.Count; i++) Object.DestroyImmediate(plain[i].gameObject);
    }

    // a probuilder box between two corners with a material
    private static Transform Block(Transform parent, string name, float x0, float x1, float y0, float y1, float z0, float z1, Material material)
    {
        Vector3 size = new Vector3(Mathf.Abs(x1 - x0), Mathf.Abs(y1 - y0), Mathf.Abs(z1 - z0));
        ProBuilderMesh mesh = ShapeGenerator.GenerateCube(PivotLocation.Center, size);
        GameObject go = mesh.gameObject;
        go.name = name;
        go.transform.SetParent(parent, false);
        go.transform.position = new Vector3((x0 + x1) / 2, (y0 + y1) / 2, (z0 + z1) / 2);
        go.GetComponent<MeshRenderer>().sharedMaterial = material;
        if (go.GetComponent<MeshCollider>() == null) go.AddComponent<MeshCollider>();
        return go.transform;
    }

    // a prefab placed by name in a folder
    private static Transform Spawn(Transform parent, string prefab, string name, float x, float y, float z)
    {
        GameObject go = (GameObject)PrefabUtility.InstantiatePrefab(Load(prefab), parent);
        go.name = name;
        go.transform.position = new Vector3(x, y, z);
        return go.transform;
    }

    // a coin pile with its own value resting on a surface
    private static void Coins(Transform parent, string name, int coins, float x, float y, float z)
    {
        Transform pile = Spawn(parent, "CoinPile", name, x, y, z);
        RestOn(pile, y);
        SetInt(pile.GetComponent<Loot>(), "coins", coins);
    }

    // a gadget pickup with how many it gives resting on a surface
    private static void Gadget(Transform parent, string name, string prefab, int amount, float x, float y, float z)
    {
        Transform pickup = Spawn(parent, prefab, name, x, y, z);
        RestOn(pickup, y);
        SetInt(pickup.GetComponent<GadgetPickup>(), "amount", amount);
    }

    // gives a standing guard a walk between points kept next to him in his folder
    private static void Patrol(Transform guard, Transform folder, float wait, params Vector3[] points)
    {
        SerializedObject so = new SerializedObject(guard.GetComponent<EnemyAI>());
        SerializedProperty list = so.FindProperty("patrolPoints");
        list.arraySize = points.Length;
        for (int i = 0; i < points.Length; i++)
        {
            Transform point = new GameObject(guard.name + "_" + (char)('A' + i)).transform;
            point.SetParent(folder, false);
            point.position = points[i];
            list.GetArrayElementAtIndex(i).objectReferenceValue = point;
        }
        so.FindProperty("waitAtPoint").floatValue = wait;
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    // moves an object up or down so its lowest point rests on a surface
    private static void RestOn(Transform t, float surfaceY)
    {
        Renderer[] renderers = t.GetComponentsInChildren<Renderer>();
        Bounds b = renderers[0].bounds;
        foreach (Renderer r in renderers) b.Encapsulate(r.bounds);
        t.position += Vector3.up * (surfaceY - b.min.y);
    }

    // sets a whole number field on a component
    private static void SetInt(Object target, string field, int value)
    {
        SerializedObject so = new SerializedObject(target);
        so.FindProperty(field).intValue = value;
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    // finds a prefab by its exact file name anywhere in the project
    private static GameObject Load(string name)
    {
        foreach (string guid in AssetDatabase.FindAssets(name + " t:Prefab"))
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            if (System.IO.Path.GetFileName(path) == name + ".prefab") return AssetDatabase.LoadAssetAtPath<GameObject>(path);
        }
        throw new System.Exception("Can't find the prefab " + name + ".");
    }
}
