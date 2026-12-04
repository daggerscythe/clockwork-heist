using System.Collections.Generic;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.ProBuilder;

// one time helper that builds level 3 with its lights into act room and kind folders and later moves it out and sorts what was added by hand then gets deleted
public static class Level3Builder
{
    private const string SceneName = "Level3";
    private const string GeneratedName = "Generated"; // root folder that holds what the build makes until the level is finished
    private const string BuildName = "Build Level 3";
    private const string FinishName = "Finish Level 3";
    private const float Wall = 0.3f; // m wall thickness
    private const float Slab = 0.2f; // m floor and ceiling thickness
    private const float Trim = 0.15f; // m a slab stops short of a wall line so its top never overlaps a wall top
    private const float WallOut = 0.35f; // m from a wall line to a fixture hung on it
    private const float LanternLift = 0.46f; // m from a surface up to a standing lantern's pivot
    private const float DeskTop = 0.78f; // m height of a desk top
    private const float BellMiddle = 9.9f; // m height of the middle of the bell so a swing from the deck reaches it
    private const float BellGap = 0.3f; // m between the bell and the edge of the bell deck
    private const float BellBeam = 13f; // m height of the underside of the beam the bell hangs from
    private const float Edge = 0.05f; // m an object may stick out of a room box and still count as inside
    private const float NearRoom = 0.5f; // m an object may be outside every room and still go to the nearest without a warning

    // each act and the rooms in it in the order they show
    private static readonly (string act, string room)[] RoomActs =
    {
        ("Act1", "R1 Ringers' Landing"), ("Act1", "R2 Marble Gallery"), ("Act1", "R3 Reliquary"),
        ("Act2", "R4 Bell Atrium"),
        ("Act3", "R5 Vault Antechamber"), ("Act3", "R6 The Vault"), ("Act3", "D1 Vault Vent"),
    };

    // the box each room fills as x from to then y from to then z from to with smaller boxes first so they win
    private static readonly (string room, float x0, float x1, float y0, float y1, float z0, float z1)[] RoomBoxes =
    {
        ("D1 Vault Vent", 25.5f, 26.5f, 3.9f, 5.6f, 21.3f, 22.7f),
        ("R1 Ringers' Landing", 0f, 8f, -0.5f, 4.5f, 0f, 8f),
        ("R6 The Vault", 26f, 36f, -0.5f, 6.5f, 20f, 30f),
        ("R5 Vault Antechamber", 26f, 36f, -0.5f, 6.5f, 8f, 20f),
        ("R3 Reliquary", 0f, 10f, -0.5f, 8.5f, 8f, 24f),
        ("R2 Marble Gallery", 8f, 36f, -0.5f, 6.5f, 0f, 8f),
        ("R4 Bell Atrium", 10f, 26f, -0.5f, 16.5f, 8f, 24f),
    };

    // the kinds inside each room in the order they show
    private static readonly string[] Kinds = { "Floors", "Walls", "Stairs", "Doors", "Lights", "Props", "Pickups", "Guards", "Security", "Triggers" };

    // scene root objects that are not part of the level and stay where they are
    private static readonly HashSet<string> Keep = new HashSet<string>
    {
        "Player", "HUD", "Systems", "EventSystem", "Directional Light", "TeleportMarker", "ThrowArc", "NavMesh", "Ambience_Belfry", GeneratedName,
    };

    private static readonly string[] FloorWords = { "Floor", "Ceiling", "Roof", "Ledge", "Gallery", "Catwalk", "Beam", "Platform", "Lid", "Deck", "Mezzanine" };
    private static readonly string[] WallPrefabs = { "Lobby_Wall", "Gear_Wall", "Belfry_Wall", "Belfry_ClockWindow", "Shop_WallHole" };

    private static readonly Color LampColor = new Color(1f, 0.757f, 0.41f); // warm lamp shared with the other floors

    private static Transform generated; // the root folder of this build
    private static readonly Dictionary<string, Transform> folders = new Dictionary<string, Transform>();
    private static readonly Dictionary<string, Object> cache = new Dictionary<string, Object>();
    private static GameObject carriedRoll; // the roll on the player's shoulder made by hand before the build
    private static Bell bell;
    private static Transform bellPivot, exitTrigger;
    private static ObjectivePickup roll;

    // builds everything again from scratch so it can be run more than once
    [MenuItem("Tools/Clockwork Heist/Build Level 3")]
    private static void Build()
    {
        if (EditorSceneManager.GetActiveScene().name != SceneName)
        {
            EditorUtility.DisplayDialog(BuildName, "Open the Level3 scene first.", "OK");
            return;
        }

        cache.Clear();
        folders.Clear();
        try
        {
            carriedRoll = FindCarriedRoll();

            GameObject old = GameObject.Find("/" + GeneratedName);
            if (old != null) Undo.DestroyObjectImmediate(old);
            GameObject root = new GameObject(GeneratedName);
            Undo.RegisterCreatedObjectUndo(root, BuildName);
            generated = root.transform;

            BuildAct1();
            BuildAtrium();
            BuildBell();
            BuildAct3();
            BuildRelic();
            BuildGuards();
            BuildPickups();
            BuildObjectives();
            SetUpScene();
            foreach (Transform folder in folders.Values) SortChildren(folder);
        }
        catch (System.Exception e)
        {
            EditorUtility.DisplayDialog(BuildName, "The build stopped:\n" + e.Message + "\n\nUndo with Ctrl+Z and send me this message.", "OK");
            return;
        }

        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        EditorUtility.DisplayDialog(BuildName, "Level 3 built. Save the scene and bake the NavMesh next.", "OK");
    }

    // the roll model under the player's viewmodel that the guide has you make first
    private static GameObject FindCarriedRoll()
    {
        PlayerController player = Object.FindAnyObjectByType<PlayerController>();
        if (player == null) throw new System.Exception("There is no Player in the scene.");
        foreach (Transform t in player.GetComponentsInChildren<Transform>(true))
            if (t.name == "CarriedRoll") return t.gameObject;
        throw new System.Exception("Nothing was built. Make CarriedRoll under the Player's ViewmodelScale first (guide Part 3).");
    }

    // the south row with the start the marble gallery and the reliquary
    private static void BuildAct1()
    {
        // r1 ringers' landing where the ladder from the black market comes up
        const string r1 = "R1 Ringers' Landing";
        Floor(r1, "R1 Floor", 0, 8, 0, 8, 0, "M_WoodDark", Surface.Wood);
        Ceiling(r1, "R1 Ceiling", 0, 8, 0, 8, 4, "M_WoodDark");
        WallX(r1, "R1 South", 0, 0, 8, 0, 4, "M_Brick");
        WallZ(r1, "R1 West", 0, 0, 8, 0, 4, "M_Brick");
        Block(F(r1, "Props"), "R1 Black Market Hatch", 1.2f, 2.8f, 0, 0.05f, 1.2f, 2.8f, "M_Soot");
        Prop(F(r1, "Props"), "Prop_Crate", 6.8f, 0, 1.2f, 10);
        Prop(F(r1, "Props"), "Prop_Crate_Small", 6.6f, 1.01f, 1.1f, 35);
        Prop(F(r1, "Props"), "Prop_Bench", 3.5f, 0, 0.6f, 0);
        Lamp(r1, "Light_Lantern", 6.8f, 1.01f + LanternLift, 1.6f, 0, 0, 3);
        Lamp(r1, "Light_Lantern", 0.6f, LanternLift, 7.3f, 0, 0, 3);
        Lamp(r1, "Light_Sconce", 4.5f, 2.9f, WallOut, 0, 110, 4);

        // r2 marble gallery with its exhibits down the south wall
        const string r2 = "R2 Marble Gallery";
        Floor(r2, "R2 Floor", 8, 36, 0, 8, 0, "M_MarbleBelfry", Surface.Marble);
        Ceiling(r2, "R2 Ceiling", 8, 36, 0, 8, 6, "M_Plaster");
        WallX(r2, "R2 South", 0, 8, 36, 0, 6, "M_StoneWall");
        WallZ(r2, "R2 West", 8, 0, 8, 0, 6, "M_StoneWall", Gap(5, 7, 0, 2.6f));
        WallZ(r2, "R2 East", 36, 0, 8, 0, 6, "M_StoneWall");
        foreach (float x in new[] { 14f, 21f, 28f })
        {
            Transform plinth = Prop(F(r2, "Props"), "Relic_Plinth", x, 0, 1.2f, 0);
            RestOn(plinth, 0);
            Transform exhibit = Prop(F(r2, "Props"), "Prop_Gear_Small", x, 0, 1.2f, 0);
            RestOn(exhibit, BoundsOf(plinth).max.y);
        }
        Rope(F(r2, "Props"), new Vector3(20, 0, 2.6f), new Vector3(22, 0, 2.6f));
        Prop(F(r2, "Props"), "Prop_Bench", 13, 0, 5.8f, 0);
        Prop(F(r2, "Props"), "Prop_Bench", 25, 0, 5.8f, 0);
        foreach (float x in new[] { 11f, 17.5f, 24.5f, 31f }) Lamp(r2, "Light_Sconce", x, 2.9f, WallOut, 0, 110, 5);
        foreach (float x in new[] { 13f, 22f, 28.5f }) Lamp(r2, "Light_Sconce", x, 2.9f, 8 - WallOut, 180, 110, 5);
        Lamp(r2, "Light_MuseumSpot", 21, 4.6f, 8 - WallOut, 180, 25, 8);

        // r3 reliquary with the mezzanine along its south wall
        const string r3 = "R3 Reliquary";
        Floor(r3, "R3 Floor", 0, 10, 8, 24, 0, "M_MarbleBelfry", Surface.Marble);
        Ceiling(r3, "R3 Ceiling", 0, 10, 8, 24, 8, "M_Plaster");
        WallX(r3, "R3 South", 8, 0, 10, 0, 8, "M_StoneWall", Gap(2, 4, 0, 2.6f));
        WallZ(r3, "R3 West", 0, 8, 24, 0, 8, "M_StoneWall");
        WallX(r3, "R3 North", 24, 0, 10, 0, 8, "M_StoneWall");
        Floor(r3, "R3 Mezzanine", Trim, 10 - Trim, 8 + Trim, 13, 4, "M_WoodDark", Surface.Wood);
        Stairs(r3, "S1", "Kit_Stairs_Wood", 'S', '-', Trim, 13, 4);
        Prop(F(r3, "Props"), "Prop_Desk", 6, 0, 19.5f, 180);
        Prop(F(r3, "Props"), "Prop_Chair", 6, 0, 18.7f, 0);
        Prop(F(r3, "Props"), "Prop_FilingCabinet", 0.6f, 0, 20.4f, 90);
        Prop(F(r3, "Props"), "Prop_FilingCabinet", 0.6f, 0, 21.5f, 90);
        Prop(F(r3, "Props"), "Prop_DepositBoxes", 4.5f, 0, 23.6f, 180);
        Prop(F(r3, "Props"), "Prop_Crate", 7.5f, 4, 8.8f, 5);
        Lamp(r3, "Light_Pendant", 3.5f, 8 - Slab, 18.5f, 0, 100, 9);
        Lamp(r3, "Light_Pendant", 7, 8 - Slab, 18.5f, 0, 100, 9);
        Lamp(r3, "Light_BankersLamp", 6.4f, DeskTop, 19.8f, 180, 150, 3);
        Lamp(r3, "Light_Sconce", WallOut, 2.9f, 17, 90, 110, 5);
        Lamp(r3, "Light_Lantern", 5, 4 + LanternLift, 8.6f, 0, 0, 2.5f);
    }

    // the tall atrium in the middle with its galleries bell deck beams clock face and stairs
    private static void BuildAtrium()
    {
        const string r4 = "R4 Bell Atrium";
        Floor(r4, "R4 Floor", 10, 26, 8, 24, 0, "M_MarbleBelfry", Surface.Marble);
        Ceiling(r4, "R4 Ceiling", 10, 26, 8, 24, 16, "M_StoneWall");
        WallX(r4, "R4 South", 8, 10, 26, 0, 16, "M_StoneWall", Gap(17, 19, 0, 2.6f));
        WallZ(r4, "R4 West", 10, 8, 24, 0, 16, "M_StoneWall", Gap(17, 19, 0, 2.6f), Gap(8.6f, 10.4f, 4, 6.6f));
        WallZ(r4, "R4 East", 26, 8, 24, 0, 16, "M_StoneWall", Gap(10, 12, 0, 2.6f), Gap(14, 16, 4, 5.8f), Gap(21.4f, 22.6f, 4, 5.4f));
        WallX(r4, "R4 North", 24, 10, 26, 0, 16, "M_StoneWall", Gap(15, 21, 8, 16));
        Prop(F(r4, "Walls"), "Belfry_ClockWindow", 18, 8, 24, 180).name = "R4 Clock Face";

        // galleries on three sides at y 4 and the bell deck under the clock face at y 8
        Floor(r4, "R4 West Gallery", 10 + Trim, 13, 8 + Trim, 24 - Trim, 4, "M_Steel", Surface.Metal);
        Floor(r4, "R4 South Gallery", 13, 23, 8 + Trim, 11, 4, "M_Steel", Surface.Metal);
        Floor(r4, "R4 East Gallery", 23, 26 - Trim, 8 + Trim, 24 - Trim, 4, "M_Steel", Surface.Metal);
        Floor(r4, "R4 Bell Deck", 10 + Trim, 26 - Trim, 20.5f, 24 - Trim, 8, "M_WoodDark", Surface.Wood);
        Block(F(r4, "Floors"), "R4 Beam South", 10 + Trim, 26 - Trim, 10.6f, 11, 12.2f, 12.8f, "M_IronDark", Surface.Metal);
        Block(F(r4, "Floors"), "R4 Beam North", 10 + Trim, 26 - Trim, 10.6f, 11, 15.7f, 16.3f, "M_IronDark", Surface.Metal);
        Stairs(r4, "S2", "Kit_Stairs_Wood", 'N', '-', 10 + Trim, 20.5f, 8);
        Stairs(r4, "S3", "Kit_Stairs_Iron", 'S', '+', 23, 11, 4);

        // the exit is the clock face itself
        exitTrigger = Prop(F(r4, "Triggers"), "LevelExit", 18, 9.3f, 23.1f, 0);
        exitTrigger.localScale = new Vector3(5, 2.6f, 1.4f);
        exitTrigger.name = "R4 Clock Face Exit";

        Prop(F(r4, "Security"), "Alarm", 10.3f, 0, 14.5f, 90).name = "A1 Alarm";

        // lower row under the galleries then the upper row then the deck lanterns and the spot on the bell
        foreach (float z in new[] { 13f, 21f }) Lamp(r4, "Light_Sconce", 10 + WallOut, 2.9f, z, 90, 110, 5);
        foreach (float z in new[] { 14f, 21f }) Lamp(r4, "Light_Sconce", 26 - WallOut, 2.9f, z, -90, 110, 5);
        foreach (float x in new[] { 13f, 23f }) Lamp(r4, "Light_Sconce", x, 2.9f, 8 + WallOut, 0, 110, 5);
        foreach (float x in new[] { 13f, 23f }) Lamp(r4, "Light_Sconce", x, 2.9f, 24 - WallOut, 180, 110, 5);
        Lamp(r4, "Light_Sconce", 10 + WallOut, 6.9f, 15, 90, 78, 5.4f);
        Lamp(r4, "Light_Sconce", 26 - WallOut, 6.9f, 18, -90, 78, 5.4f);
        foreach (float x in new[] { 15f, 21f }) Lamp(r4, "Light_Sconce", x, 6.9f, 8 + WallOut, 0, 78, 5.4f);
        Lamp(r4, "Light_Pendant", 14, 10.4f, 12.5f, 0, 50, 12);
        Lamp(r4, "Light_Pendant", 22, 10.4f, 12.5f, 0, 50, 12);
        Lamp(r4, "Light_Lantern", 12, 8 + LanternLift, 23.4f, 0, 0, 3);
        Lamp(r4, "Light_Lantern", 21, 8 + LanternLift, 23.4f, 0, 0, 3);
        Lamp(r4, "Light_MuseumSpot", 18, 7.2f, 8 + WallOut, 0, 20, 14);
    }

    // the great bell hanging off the edge of the deck from its beam with the spot guards come to look at
    private static void BuildBell()
    {
        const string r4 = "R4 Bell Atrium";
        Transform props = F(r4, "Props");

        // measure the bell first so it can hang just past the deck edge at the height a swing reaches
        Transform model = Prop(props, "Prop_Bell", 0, 0, 0, 0);
        Bounds b = BoundsOf(model);
        float z = 20.5f - BellGap - b.extents.z;
        if (b.extents.y > BellBeam - BellMiddle - 0.2f) throw new System.Exception("Prop_Bell is taller than expected. Send me its size.");

        bellPivot = Empty(props, "Great Bell", new Vector3(18, BellBeam, z));
        model.SetParent(bellPivot, true);
        model.position += new Vector3(18, BellMiddle, z) - b.center;
        Block(bellPivot, "Great Bell Hanger", 17.94f, 18.06f, BellMiddle + b.extents.y, BellBeam, z - 0.06f, z + 0.06f, "M_IronDark");
        Block(props, "R4 Bell Beam", 10 + Trim, 26 - Trim, BellBeam, BellBeam + 0.4f, z - 0.2f, z + 0.2f, "M_IronDark");

        Transform noisePoint = Empty(props, "Bell Noise Point", new Vector3(20, 0, 17.5f));
        bell = bellPivot.gameObject.AddComponent<Bell>();
        SetObject(bell, "noisePoint", noisePoint);
        SetObject(bell, "tollSound", Load<AudioClip>("AMB_BellToll_01"));
    }

    // the antechamber the vault and the vent between the vault and the atrium
    private static void BuildAct3()
    {
        // r5 vault antechamber with the round vault door in its north wall
        const string r5 = "R5 Vault Antechamber";
        Floor(r5, "R5 Floor", 26, 36, 8, 20, 0, "M_MarbleBelfry", Surface.Marble);
        Ceiling(r5, "R5 Ceiling", 26, 36, 8, 20, 6, "M_Plaster");
        WallX(r5, "R5 South", 8, 26, 36, 0, 6, "M_StoneWall", Gap(33.6f, 35.6f, 0, 2.6f));
        WallZ(r5, "R5 East", 36, 8, 20, 0, 6, "M_StoneWall");
        Transform vault = Prop(F(r5, "Doors"), "Vault_Door", 31, 0, 20, 180);
        vault.name = "DR1 Vault Door";
        RestOn(vault, 0);
        Bounds frame = BoundsOf(vault);
        WallX(r5, "R5 North", 20, 26, 36, 0, 6, "M_StoneWall", Gap(frame.min.x, frame.max.x, 0, frame.max.y));
        SetUpVaultDoor(vault);

        Prop(F(r5, "Props"), "Prop_Desk", 34, 0, 9.4f, 0);
        Prop(F(r5, "Props"), "Prop_Chair", 34, 0, 10.2f, 180);
        Prop(F(r5, "Props"), "Prop_FilingCabinet", 35.6f, 0, 12, -90);
        Prop(F(r5, "Props"), "Prop_FilingCabinet", 35.6f, 0, 13.1f, -90);
        Prop(F(r5, "Props"), "Prop_Bench", 26.6f, 0, 9, 90);
        Lamp(r5, "Light_Sconce", 28.4f, 2.9f, 20 - WallOut, 180, 110, 5);
        Lamp(r5, "Light_Sconce", 33.6f, 2.9f, 20 - WallOut, 180, 110, 5);
        Lamp(r5, "Light_Pendant", 32.5f, 6 - Slab, 13, 0, 70, 7);
        Lamp(r5, "Light_BankersLamp", 34.4f, DeskTop, 9.1f, 0, 150, 3);

        // r6 the vault dark but for the spots on the case with the vent ledge high on its west wall
        const string r6 = "R6 The Vault";
        Floor(r6, "R6 Floor", 26, 36, 20, 30, 0, "M_MarbleBelfry", Surface.Marble);
        Ceiling(r6, "R6 Ceiling", 26, 36, 20, 30, 6, "M_Steel");
        WallX(r6, "R6 North", 30, 26, 36, 0, 6, "M_StoneWall");
        WallZ(r6, "R6 East", 36, 20, 30, 0, 6, "M_StoneWall");
        WallZ(r6, "R6 West", 26, 24, 30, 0, 6, "M_StoneWall");
        Block(F(r6, "Floors"), "R6 Vent Ledge", 26 + Wall / 2, 27.4f, 4 - Slab, 4, 21, 23, "M_MarbleBelfry");
        Prop(F(r6, "Props"), "Prop_DepositBoxes", 35.6f, 0, 25, -90);
        Prop(F(r6, "Props"), "Prop_DepositBoxes", 26.4f, 0, 27, 90);
        Lamp(r6, "Light_MuseumSpot", 29, 4.6f, 30 - WallOut, 180, 30, 7);
        Lamp(r6, "Light_MuseumSpot", 33, 4.6f, 30 - WallOut, 180, 30, 7);

        // d1 the vent grate that only opens from the vault side
        const string d1 = "D1 Vault Vent";
        Transform grate = Empty(F(d1, "Doors"), "D1 Vent Grate", new Vector3(26, 4.7f, 22));
        Transform hinge = Empty(grate, "D1 Vent Grate Hinge", new Vector3(26.2f, 4, 21.42f));
        Block(hinge, "D1 Vent Grate Bars", 26.17f, 26.23f, 4, 5.4f, 21.42f, 22.58f, "M_Grate");
        Transform latch = Empty(grate, "D1 Latch Side", new Vector3(27, 4.5f, 22));
        Door door = grate.gameObject.AddComponent<Door>();
        SetObjects(door, "leaves", hinge);
        SetObject(door, "latchSide", latch);
        SetString(door, "otherSideText", "Bolted from the other side");
    }

    // finds the moving parts of the vault door gives every part a collider and adds the time lock
    private static void SetUpVaultDoor(Transform vault)
    {
        Transform leaf = null, wheel = null;
        foreach (Transform t in vault.GetComponentsInChildren<Transform>(true))
        {
            if (t == vault) continue;
            if (wheel == null && t.name.Contains("Wheel")) wheel = t;
            else if (leaf == null && t.name.Contains("Door")) leaf = t;
        }
        if (leaf == null || wheel == null) throw new System.Exception("Vault_Door has no Door and Wheel children. Send me its Hierarchy.");

        // the wheel turns with the door so it must sit under it
        if (!wheel.IsChildOf(leaf))
        {
            PrefabUtility.UnpackPrefabInstance(vault.gameObject, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            wheel.SetParent(leaf, true);
        }
        foreach (MeshFilter mesh in vault.GetComponentsInChildren<MeshFilter>(true))
            if (mesh.GetComponent<Collider>() == null) mesh.gameObject.AddComponent<MeshCollider>();

        VaultDoor timeLock = vault.gameObject.AddComponent<VaultDoor>();
        SetObject(timeLock, "bell", bell);
        SetObject(timeLock, "door", leaf);
        SetObject(timeLock, "wheel", wheel);
        SetObject(timeLock, "wheelSound", Load<AudioClip>("SFX_Vault_Wheel"));
        SetObject(timeLock, "openSound", Load<AudioClip>("SFX_Vault_Open"));
    }

    // the dais plinth cradle roll and case stacked by their real sizes with the ring of ropes around them
    private static void BuildRelic()
    {
        const string r6 = "R6 The Vault";
        Transform props = F(r6, "Props");
        Vector3 middle = new Vector3(31, 0, 25);

        Transform dais = Prop(props, "Relic_Dais", middle.x, 0, middle.z, 180);
        RestOn(dais, 0);
        Transform plinth = Prop(props, "Relic_Plinth", middle.x, 0, middle.z, 180);
        RestOn(plinth, BoundsOf(dais).max.y);
        float top = BoundsOf(plinth).max.y;
        Transform cradle = Prop(props, "Relic_Cradle", middle.x, top, middle.z, 180);
        Transform glassCase = Prop(props, "Relic_Case", middle.x, top, middle.z, 180);
        Bounds caseBounds = BoundsOf(glassCase);

        // the roll is the objective and its box is a little bigger than the case so e finds it first
        Transform rollObject = Empty(F(r6, "Pickups"), "Giant Roll", caseBounds.center);
        rollObject.gameObject.layer = LayerMask.NameToLayer("Interactable");
        BoxCollider box = rollObject.gameObject.AddComponent<BoxCollider>();
        box.size = caseBounds.size + Vector3.one * 0.08f;
        Transform model = Prop(rollObject, "Relic_GiantRoll", middle.x, cradle.position.y + 0.06f, middle.z, 180);
        foreach (Collider c in model.GetComponentsInChildren<Collider>()) Object.DestroyImmediate(c);
        roll = rollObject.gameObject.AddComponent<ObjectivePickup>();

        // the glass goes with the roll so the case stands open once it is taken
        Transform glass = null;
        foreach (Renderer r in glassCase.GetComponentsInChildren<Renderer>(true)) if (r.name.EndsWith("_Glass")) glass = r.transform;
        if (glass != null)
        {
            PrefabUtility.UnpackPrefabInstance(glassCase.gameObject, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            glass.SetParent(rollObject, true);
        }

        // eight posts two metres apart around the dais with a rope between each pair
        Bounds d = BoundsOf(dais);
        float half = Mathf.Max(2f, Mathf.Ceil(Mathf.Max(d.extents.x, d.extents.z) + 0.6f));
        List<Vector3> posts = new List<Vector3>();
        for (float a = -half; a < half; a += 2f) posts.Add(new Vector3(middle.x + a, 0, middle.z - half));
        for (float a = -half; a < half; a += 2f) posts.Add(new Vector3(middle.x + half, 0, middle.z + a));
        for (float a = half; a > -half; a -= 2f) posts.Add(new Vector3(middle.x + a, 0, middle.z + half));
        for (float a = half; a > -half; a -= 2f) posts.Add(new Vector3(middle.x - half, 0, middle.z + a));
        for (int i = 0; i < posts.Count; i++)
        {
            // the post in front of the case is left out so there is a way in
            Vector3 next = posts[(i + 1) % posts.Count];
            bool gap = Mathf.Approximately(posts[i].z, middle.z - half) && Mathf.Approximately(next.z, middle.z - half) && Mathf.Abs((posts[i].x + next.x) / 2 - middle.x) < 1.1f;
            if (!gap) Rope(props, posts[i], next);
        }
    }

    // a post at each end and a velvet rope hung between their tops
    private static void Rope(Transform parent, Vector3 a, Vector3 b)
    {
        Transform postA = Post(parent, a);
        Post(parent, b);

        // the rope turns so its long side runs from post to post and its middle sits between them under the post tops
        Transform rope = Prop(parent, "Prop_VelvetRope", 0, 0, 0, 0);
        Bounds r = BoundsOf(rope);
        Vector3 along = b - a;
        float yaw = r.size.x >= r.size.z ? -Mathf.Atan2(along.z, along.x) * Mathf.Rad2Deg : Mathf.Atan2(along.x, along.z) * Mathf.Rad2Deg;
        rope.rotation = Quaternion.Euler(0, yaw, 0);
        r = BoundsOf(rope);
        Vector3 wanted = new Vector3((a.x + b.x) / 2, BoundsOf(postA).max.y - 0.08f - r.extents.y, (a.z + b.z) / 2);
        rope.position += wanted - r.center;
    }

    // one brass stanchion on the floor unless one already stands there
    private static Transform Post(Transform parent, Vector3 spot)
    {
        foreach (Transform t in parent)
            if (t.name == "Prop_Stanchion" && Vector3.Distance(t.position, spot) < 0.05f) return t;
        Transform post = Prop(parent, "Prop_Stanchion", spot.x, 0, spot.z, 0);
        RestOn(post, spot.y);
        return post;
    }

    // every guard with his patrol points
    private static void BuildGuards()
    {
        Guard("R2 Marble Gallery", "G1", "Guard", 10.5f, 0, 4.2f, 90, 3, new Vector3(10.5f, 0, 4.2f), new Vector3(31, 0, 4.2f));
        Guard("R2 Marble Gallery", "G2", "Guard", 32.2f, 0, 7.2f, 180);
        Guard("R3 Reliquary", "G3", "Guard", 2.5f, 0, 22.8f, 90, 3, new Vector3(2.5f, 0, 22.8f), new Vector3(8.8f, 0, 22.8f), new Vector3(8.8f, 0, 15.5f));
        Guard("R3 Reliquary", "G4", "Guard", 1.2f, 4, 9.6f, 90, 4, new Vector3(1.2f, 4, 9.6f), new Vector3(8.8f, 4, 9.6f));
        Guard("R4 Bell Atrium", "W1", "Whistleblower", 12.5f, 0, 10.5f, 90, 2, new Vector3(12.5f, 0, 10.5f), new Vector3(20, 0, 10.5f), new Vector3(20, 0, 21.5f), new Vector3(12.5f, 0, 21.5f));
        Guard("R4 Bell Atrium", "G5", "Guard", 24.5f, 0, 19, -90);
        Guard("R4 Bell Atrium", "G6", "Guard", 14, 4, 9.5f, 90, 3, new Vector3(14, 4, 9.5f), new Vector3(24.4f, 4, 9.5f), new Vector3(24.4f, 4, 21.2f));
        Guard("R4 Bell Atrium", "G7", "Guard", 13, 8, 22.6f, 90, 4, new Vector3(13, 8, 22.6f), new Vector3(24.5f, 8, 22.6f));
        Guard("R5 Vault Antechamber", "G8", "Guard", 28.6f, 0, 18, 180);
        Guard("R5 Vault Antechamber", "G9", "Guard", 33.4f, 0, 18, 180);
    }

    // gadget pickups coin piles body stashes and cameras
    private static void BuildPickups()
    {
        Pickup("R3 Reliquary", "K1", "Pickup_SleepDart", 3, 5.6f, DeskTop, 19.6f);
        Pickup("R2 Marble Gallery", "K2", "Pickup_Decoy", 2, 9, 0, 0.8f);
        Pickup("R4 Bell Atrium", "K3", "Pickup_StickyTeleport", 1, 10.8f, 4, 23.2f);
        Pickup("R3 Reliquary", "K4", "Pickup_HackKit", 1, 5.5f, 4, 12.4f);

        Coins("R1 Ringers' Landing", "P1", 5, 7.2f, 0, 7.2f);
        Coins("R2 Marble Gallery", "P2", 10, 9, 0, 7.2f);
        Coins("R2 Marble Gallery", "P3", 10, 25, 0, 6.8f);
        Coins("R3 Reliquary", "P4", 15, 0.8f, 4, 8.8f);
        Coins("R3 Reliquary", "P5", 10, 1, 0, 23.2f);
        Coins("R4 Bell Atrium", "P6", 10, 12.4f, 4, 21.2f);
        Coins("R4 Bell Atrium", "P7", 15, 24, 11, 12.5f);
        Coins("R4 Bell Atrium", "P8", 10, 25.2f, 8, 21);
        Coins("R5 Vault Antechamber", "P9", 10, 33.6f, DeskTop, 9.4f);
        Coins("R6 The Vault", "P10", 15, 35.3f, 0, 29.3f);
        Coins("R6 The Vault", "P11", 15, 27, 0, 29.3f);
        Coins("R4 Bell Atrium", "P12", 10, 25, 4, 8.8f);

        Prop(F("R1 Ringers' Landing", "Props"), "Prop_Wardrobe_Stash", 0.6f, 0, 5, 90).name = "B1";
        Prop(F("R2 Marble Gallery", "Props"), "Prop_Crate_Stash", 35, 0, 0.8f, 0).name = "B2";
        Prop(F("R3 Reliquary", "Props"), "Prop_Wardrobe_Stash", 9.4f, 0, 11, -90).name = "B3";
        Prop(F("R3 Reliquary", "Props"), "Prop_Wardrobe_Stash", 9.4f, 0, 12.6f, -90).name = "B4";
        Prop(F("R4 Bell Atrium", "Props"), "Prop_Crate_Stash", 12.2f, 4, 23.2f, 0).name = "B5";
        Prop(F("R4 Bell Atrium", "Props"), "Prop_Crate_Stash", 24.8f, 4, 23.2f, -90).name = "B6";
        Prop(F("R4 Bell Atrium", "Props"), "Prop_Crate_Stash", 25, 8, 23.2f, -90).name = "B7";
        Prop(F("R5 Vault Antechamber", "Props"), "Prop_Wardrobe_Stash", 35.5f, 0, 16.8f, -90).name = "B8";

        // the gallery camera watches the east half of the hall and the antechamber one the room in front of the vault
        Transform hall = F("R2 Marble Gallery", "Props");
        List<Transform> hallWatched = new List<Transform>();
        foreach (Transform t in hall) if (t.position.x > 20 && (t.name == "Prop_Bench" || t.name == "Relic_Plinth" || t.name == "B2")) hallWatched.Add(t);
        SecurityCam("R2 Marble Gallery", "C1", 36 - WallOut, 4.3f, 4, -90, hallWatched.ToArray());

        Transform room = F("R5 Vault Antechamber", "Props");
        List<Transform> roomWatched = new List<Transform>();
        foreach (Transform t in room) if (t.name == "Prop_Desk" || t.name == "Prop_Chair" || t.name == "Prop_Bench" || t.name == "Prop_FilingCabinet") roomWatched.Add(t);
        SecurityCam("R5 Vault Antechamber", "C2", 36 - WallOut, 4.3f, 20 - WallOut, -135, roomWatched.ToArray());
    }

    // the roll the locked vault pan the exit the checkpoint in the vault and the start note
    private static void BuildObjectives()
    {
        // the roll goes on the shoulder with its own sounds and a pan up to the clock face
        SetString(roll, "displayName", "Giant Roll");
        SetObject(roll, "carriedModel", carriedRoll);
        SetObject(roll, "pickupSound", Load<AudioClip>("SFX_Case_Open"));
        SetObject(roll, "stingSound", Load<AudioClip>("MUS_Sting_GiantRoll"));
        CameraPan clockPan = Pan("R6 The Vault", "Pan Clock Face", exitTrigger, 0.5f, 4,
            new Vector3(31, 1.7f, 23), new Vector3(31, 1.8f, 19), new Vector3(27.5f, 1.8f, 11), new Vector3(24.5f, 2, 11), new Vector3(21, 5, 12), new Vector3(18, 9, 16));
        SetString(roll, "takenHint", "The Giant Roll is yours. It's heavy: while you carry it you can't run, fight or lift bodies. Climb out through the clock face at the top of the atrium.");
        SetObject(roll, "pan", clockPan);

        // the first e on the locked vault door shows the bell
        CameraPan bellPan = Pan("R5 Vault Antechamber", "Pan Bell", bellPivot, BellMiddle - BellBeam, 3,
            new Vector3(31, 1.7f, 16), new Vector3(27.5f, 1.8f, 11), new Vector3(24.5f, 2, 11), new Vector3(21, 5, 13), new Vector3(19.5f, 7.5f, 15));
        VaultDoor timeLock = Object.FindAnyObjectByType<VaultDoor>();
        SetObject(timeLock, "lockedPan", bellPan);
        SetString(timeLock, "lockedNote", "The vault is on a time lock. It opens for a short while each time the great bell tolls.");

        // the clock face lets the player out once the roll is taken
        LevelExit levelExit = exitTrigger.GetComponent<LevelExit>();
        SetObject(levelExit, "key", roll);
        SetString(levelExit, "lockedText", "Not without the Giant Roll.");
        SetString(levelExit, "nextScene", "MainMenu");
        SetString(levelExit, "floorAfterShop", "");
        SetBool(levelExit, "toNextFloor", false);
        SetBool(levelExit, "endsRun", true);
        SetBool(levelExit, "needsE", true);
        SetString(levelExit, "prompt", "Climb out through the clock face");
        SetString(levelExit, "clearedText", "You escaped with the Giant Roll!");
        SetFloat(levelExit, "loadDelay", 3);
        SetObject(levelExit, "clearedSound", Load<AudioClip>("SFX_Door_Open"));
        SetObject(levelExit, "rideSound", null);

        // a checkpoint just inside the vault so a death on the way out starts at the roll
        Transform checkpoint = Empty(F("R6 The Vault", "Triggers"), "Checkpoint Vault", new Vector3(31, 1.3f, 21.2f));
        checkpoint.gameObject.layer = LayerMask.NameToLayer("Ignore Raycast");
        BoxCollider area = checkpoint.gameObject.AddComponent<BoxCollider>();
        area.isTrigger = true;
        area.size = new Vector3(4, 2.6f, 1);
        Transform spawn = Empty(checkpoint, "SpawnPoint", new Vector3(31, 0, 21.6f));
        SetObject(checkpoint.gameObject.AddComponent<Checkpoint>(), "spawnPoint", spawn);

        // the start note flies through the gallery into the atrium and ends on the bell
        CameraPan startPan = Pan("R1 Ringers' Landing", "Pan Start", bellPivot, BellMiddle - BellBeam, 4,
            new Vector3(4, 1.7f, 3.5f), new Vector3(7, 1.7f, 6), new Vector3(9.5f, 1.8f, 6), new Vector3(16, 2.2f, 5.5f), new Vector3(18, 1.8f, 7), new Vector3(18, 2.5f, 9.5f), new Vector3(18, 6, 13));
        Transform start = Prop(F("R1 Ringers' Landing", "Triggers"), "HintTrigger", 3.5f, 1, 3.5f, 0);
        start.name = "H1 Objective";
        start.localScale = new Vector3(3, 2, 3);
        HintTrigger startHint = start.GetComponent<HintTrigger>();
        SetString(startHint, "hint", "Floor 3, the Belfry Vault. The Giant Roll waits in the vault, and its time lock only opens while the great bell tolls. The clock strikes the bell every minute, but anything that hits it rings it too, and the guards come to see why.");
        SetObject(startHint, "pan", startPan);
        SetBool(startHint, "objective", true);
    }

    // the player start the objective line the moon through the clock face and the floor's ambience
    private static void SetUpScene()
    {
        PlayerController player = Object.FindAnyObjectByType<PlayerController>();
        Undo.RecordObject(player.transform, BuildName);
        player.transform.SetPositionAndRotation(new Vector3(3.5f, 0, 3.2f), Quaternion.Euler(0, 45, 0));

        LevelObjective objective = Object.FindAnyObjectByType<LevelObjective>();
        if (objective != null)
        {
            SetObject(objective, "objective", roll);
            SetString(objective, "beforeText", "Open the time-locked vault and take the Giant Roll.");
            SetString(objective, "afterText", "Carry the Giant Roll up to the clock face and climb out.");
        }

        GameObject moon = GameObject.Find("/Directional Light");
        if (moon != null)
        {
            Undo.RecordObject(moon.transform, BuildName);
            moon.transform.rotation = Quaternion.Euler(40, 180, 0);
        }

        // the bell is real on this floor so the ambience creaks instead of tolling at random
        if (GameObject.Find("/Ambience_Belfry") == null)
        {
            GameObject ambience = (GameObject)PrefabUtility.InstantiatePrefab(Load<GameObject>("Ambience_Belfry"));
            Undo.RegisterCreatedObjectUndo(ambience, BuildName);
            SetObjects(ambience.GetComponentInChildren<AmbiencePlayer>(), "oneShots", Load<AudioClip>("AMB_GearsCreak_01"));
        }
    }

    // moves everything out of generated into acts at the root then sorts everything added by hand into its room and kind
    [MenuItem("Tools/Clockwork Heist/Finish Level 3")]
    private static void Finish()
    {
        if (EditorSceneManager.GetActiveScene().name != SceneName)
        {
            EditorUtility.DisplayDialog(FinishName, "Open the Level3 scene first.", "OK");
            return;
        }
        if (!EditorUtility.DisplayDialog(FinishName, "Move the built level out of Generated and sort everything you added into its act, room and kind? After this, Build Level 3 can no longer replace the level.", "Finish", "Cancel")) return;
        Undo.SetCurrentGroupName(FinishName);
        folders.Clear();

        // every patrol point and the guard who walks it so points end up next to their guard
        Dictionary<Transform, EnemyAI> pointOwner = new Dictionary<Transform, EnemyAI>();
        foreach (EnemyAI guard in Object.FindObjectsByType<EnemyAI>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            SerializedProperty list = new SerializedObject(guard).FindProperty("patrolPoints");
            for (int i = 0; i < list.arraySize; i++)
                if (list.GetArrayElementAtIndex(i).objectReferenceValue is Transform point) pointOwner[point] = guard;
        }

        // the built level moves to the root and merges with acts that are already there
        GameObject built = GameObject.Find("/" + GeneratedName);
        if (built != null)
        {
            List<Transform> acts = new List<Transform>();
            foreach (Transform act in built.transform) acts.Add(act);
            foreach (Transform act in acts) MergeInto(act, RootFolder(act.name));
            Undo.DestroyObjectImmediate(built);
        }

        // loose things at the root and anything sitting in an act or room instead of a kind folder
        List<GameObject> loose = new List<GameObject>();
        HashSet<string> actNames = new HashSet<string>();
        foreach (var pair in RoomActs) actNames.Add(pair.act);
        foreach (GameObject root in EditorSceneManager.GetActiveScene().GetRootGameObjects())
        {
            if (Keep.Contains(root.name)) continue;
            if (!actNames.Contains(root.name) || !IsFolder(root.transform))
            {
                loose.Add(root);
                continue;
            }
            foreach (Transform room in root.transform)
            {
                if (ActOf(room.name) == null || !IsFolder(room))
                {
                    loose.Add(room.gameObject);
                    continue;
                }
                foreach (Transform inside in room)
                    if (System.Array.IndexOf(Kinds, inside.name) < 0 || !IsFolder(inside)) loose.Add(inside.gameObject);
            }
        }

        // guards first so their patrol points can follow them
        loose.Sort((a, b) => (b.GetComponent<EnemyAI>() != null).CompareTo(a.GetComponent<EnemyAI>() != null));
        Dictionary<EnemyAI, string> guardRoom = new Dictionary<EnemyAI, string>();
        List<string> guessed = new List<string>();
        int renamed = 0;
        foreach (GameObject go in loose)
        {
            string room;
            string kind;
            if (pointOwner.TryGetValue(go.transform, out EnemyAI owner) && guardRoom.ContainsKey(owner))
            {
                room = guardRoom[owner];
                kind = "Guards";
            }
            else
            {
                room = FindRoom(go, out bool guess);
                kind = KindOf(go, pointOwner.ContainsKey(go.transform));
                if (guess) guessed.Add(go.name);
            }

            Undo.SetTransformParent(go.transform, FinishFolder(room, kind), FinishName);
            EnemyAI ai = go.GetComponent<EnemyAI>();
            if (ai != null) guardRoom[ai] = room;

            // a copy keeps the name of the original without the (1)
            string clean = Regex.Replace(go.name, @" \(\d+\)$", "");
            if (clean == go.name) continue;
            Undo.RecordObject(go, FinishName);
            go.name = clean;
            renamed++;
        }

        // tidy order in every act room and kind folder
        foreach (string act in actNames)
        {
            GameObject actRoot = GameObject.Find("/" + act);
            if (actRoot == null) continue;
            SortChildren(actRoot.transform);
            foreach (Transform room in actRoot.transform)
            {
                SortChildren(room);
                foreach (Transform kind in room) SortChildren(kind);
            }
        }

        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        string report = "Sorted " + loose.Count + " added objects and removed the (1) from " + renamed + " names.";
        if (guessed.Count > 0) report += "\n\nOutside every room, put in the nearest one (check these):\n" + string.Join("\n", guessed);
        EditorUtility.DisplayDialog(FinishName, report + "\n\nSave the scene, then delete the Editor folder with this script.", "OK");
    }

    // moves every child of a folder into another folder and merges folders with the same name
    private static void MergeInto(Transform source, Transform target)
    {
        List<Transform> children = new List<Transform>();
        foreach (Transform child in source) children.Add(child);
        foreach (Transform child in children)
        {
            Transform same = target.Find(child.name);
            if (same != null && IsFolder(child) && IsFolder(same)) MergeInto(child, same);
            else Undo.SetTransformParent(child, target, FinishName);
        }
        if (source.childCount == 0) Undo.DestroyObjectImmediate(source.gameObject);
    }

    // true for an empty object that only groups others
    private static bool IsFolder(Transform t)
    {
        return t.GetComponents<Component>().Length == 1;
    }

    // a folder at the scene root found or made
    private static Transform RootFolder(string name)
    {
        GameObject found = GameObject.Find("/" + name);
        if (found != null) return found.transform;
        GameObject folder = new GameObject(name);
        Undo.RegisterCreatedObjectUndo(folder, FinishName);
        return folder.transform;
    }

    // the act then room then kind folder at the root for a finished object
    private static Transform FinishFolder(string room, string kind)
    {
        Transform act = RootFolder(ActOf(room));
        return Child(Child(act, room, FinishName), kind, FinishName);
    }

    // which kind of thing an object is from its parts and its name
    private static string KindOf(GameObject go, bool isPatrolPoint)
    {
        if (go.GetComponent<EnemyAI>() != null || isPatrolPoint) return "Guards";
        if (go.GetComponentInChildren<SecurityCamera>(true) != null || go.GetComponentInChildren<Alarm>(true) != null) return "Security";
        if (go.GetComponentInChildren<Light>(true) != null) return "Lights";
        if (go.GetComponent<GadgetPickup>() != null || go.GetComponent<HealthPickup>() != null || go.GetComponent<Loot>() != null || go.GetComponent<ObjectivePickup>() != null) return "Pickups";
        if (go.GetComponent<HintTrigger>() != null || go.GetComponent<Checkpoint>() != null || go.GetComponent<LevelExit>() != null || go.GetComponent<CameraPan>() != null) return "Triggers";

        string prefab = PrefabName(go);
        if (go.GetComponentInChildren<Door>(true) != null || go.GetComponent<VaultDoor>() != null || prefab.StartsWith("Door_")) return "Doors";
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

    // the room from a code at the start of the name like R4 or D1 or else from where the object is
    private static string FindRoom(GameObject go, out bool guess)
    {
        guess = false;
        Match code = Regex.Match(go.name, @"^(R\d+|D\d) ");
        if (code.Success)
            foreach (var pair in RoomActs)
                if (pair.room.StartsWith(code.Groups[1].Value + " ")) return pair.room;

        Vector3 spot = SpotOf(go);
        string nearest = RoomBoxes[0].room;
        float best = float.MaxValue;
        foreach (var box in RoomBoxes)
        {
            Vector3 closest = new Vector3(Mathf.Clamp(spot.x, box.x0, box.x1), Mathf.Clamp(spot.y, box.y0, box.y1), Mathf.Clamp(spot.z, box.z0, box.z1));
            float distance = Vector3.Distance(spot, closest);
            if (distance <= Edge) return box.room;
            if (distance < best)
            {
                best = distance;
                nearest = box.room;
            }
        }
        guess = best > NearRoom;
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

    // the act a room belongs to or null for a name that is no room
    private static string ActOf(string room)
    {
        foreach (var pair in RoomActs) if (pair.room == room) return pair.act;
        return null;
    }

    // the act then room then kind folder inside generated for a built object
    private static Transform F(string room, string kind)
    {
        string act = ActOf(room);
        if (act == null) throw new System.Exception("No room called " + room);
        Transform actFolder = Child(generated, act, BuildName);
        Transform roomFolder = Child(actFolder, room, BuildName);
        Transform kindFolder = Child(roomFolder, kind, BuildName);
        folders[act] = actFolder;
        folders[act + "/" + room] = roomFolder;
        return kindFolder;
    }

    // an empty folder at the origin under a parent found or made
    private static Transform Child(Transform parent, string name, string undoName)
    {
        Transform found = parent.Find(name);
        if (found != null) return found;
        GameObject folder = new GameObject(name);
        Undo.RegisterCreatedObjectUndo(folder, undoName);
        folder.transform.SetParent(parent, false);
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
        for (int i = 0; i < RoomActs.Length; i++) if (RoomActs[i].room == t.name) return i;
        return 1000;
    }

    // a name with its numbers padded so 2 comes before 10
    private static string NaturalKey(string name)
    {
        return Regex.Replace(name, @"\d+", m => m.Value.PadLeft(4, '0'));
    }

    // an empty object at a point
    private static Transform Empty(Transform parent, string name, Vector3 position)
    {
        Transform t = new GameObject(name).transform;
        t.SetParent(parent, false);
        t.position = position;
        return t;
    }

    // a probuilder box between two corners with its material and footstep sound
    private static Transform Block(Transform parent, string name, float x0, float x1, float y0, float y1, float z0, float z1, string material, Surface? surface = null)
    {
        Vector3 size = new Vector3(Mathf.Abs(x1 - x0), Mathf.Abs(y1 - y0), Mathf.Abs(z1 - z0));
        ProBuilderMesh mesh = ShapeGenerator.GenerateCube(PivotLocation.Center, size);
        GameObject go = mesh.gameObject;
        go.name = name;
        go.transform.SetParent(parent, false);
        go.transform.position = new Vector3((x0 + x1) / 2, (y0 + y1) / 2, (z0 + z1) / 2);
        go.GetComponent<MeshRenderer>().sharedMaterial = Load<Material>(material);
        if (go.GetComponent<MeshCollider>() == null) go.AddComponent<MeshCollider>();
        if (surface.HasValue && surface.Value != Surface.Marble)
        {
            SerializedObject so = new SerializedObject(go.AddComponent<FloorSurface>());
            so.FindProperty("kind").enumValueIndex = (int)surface.Value;
            so.ApplyModifiedPropertiesWithoutUndo();
        }
        return go.transform;
    }

    // a floor slab with its top at the given height
    private static void Floor(string room, string name, float x0, float x1, float z0, float z1, float top, string material, Surface surface)
    {
        Block(F(room, "Floors"), name, x0, x1, top - Slab, top, z0, z1, material, surface);
    }

    // a ceiling slab with its underside at the given height
    private static void Ceiling(string room, string name, float x0, float x1, float z0, float z1, float bottom, string material)
    {
        Block(F(room, "Floors"), name, x0, x1, bottom, bottom + Slab, z0, z1, material);
    }

    // a hole in a wall run from a to b along the wall and from bottom to top
    private static Vector4 Gap(float a, float b, float bottom, float top)
    {
        return new Vector4(a, b, bottom, top);
    }

    // a wall along x at a fixed z cut around its holes
    private static void WallX(string room, string name, float z, float x0, float x1, float y0, float y1, string material, params Vector4[] gaps)
    {
        foreach (Vector4 piece in WallPieces(x0, x1, y0, y1, gaps))
            Block(F(room, "Walls"), name, piece.x, piece.y, piece.z, piece.w, z - Wall / 2, z + Wall / 2, material);
    }

    // a wall along z at a fixed x cut around its holes
    private static void WallZ(string room, string name, float x, float z0, float z1, float y0, float y1, string material, params Vector4[] gaps)
    {
        foreach (Vector4 piece in WallPieces(z0, z1, y0, y1, gaps))
            Block(F(room, "Walls"), name, x - Wall / 2, x + Wall / 2, piece.z, piece.w, piece.x, piece.y, material);
    }

    // splits a wall at every hole edge and keeps what no hole covers in each part even with holes stacked above each other
    private static List<Vector4> WallPieces(float a0, float a1, float y0, float y1, Vector4[] gaps)
    {
        List<float> cuts = new List<float> { a0, a1 };
        foreach (Vector4 g in gaps)
        {
            cuts.Add(Mathf.Clamp(g.x, a0, a1));
            cuts.Add(Mathf.Clamp(g.y, a0, a1));
        }
        cuts.Sort();

        List<Vector4> pieces = new List<Vector4>();
        for (int i = 0; i < cuts.Count - 1; i++)
        {
            float from = cuts[i];
            float to = cuts[i + 1];
            if (to - from < 0.001f) continue;
            float middle = (from + to) / 2;

            // the holes over this part from the bottom up
            List<Vector2> holes = new List<Vector2>();
            foreach (Vector4 g in gaps) if (g.x < middle && middle < g.y) holes.Add(new Vector2(g.z, g.w));
            holes.Sort((p, q) => p.x.CompareTo(q.x));

            float bottom = y0;
            foreach (Vector2 hole in holes)
            {
                if (hole.x > bottom) pieces.Add(new Vector4(from, to, bottom, hole.x));
                bottom = Mathf.Max(bottom, hole.y);
            }
            if (y1 > bottom) pieces.Add(new Vector4(from, to, bottom, y1));
        }
        return pieces;
    }

    // a prefab or model placed by name at a point with a turn around y
    private static Transform Prop(Transform parent, string prefab, float x, float y, float z, float yaw)
    {
        GameObject go = (GameObject)PrefabUtility.InstantiatePrefab(Load<GameObject>(prefab), parent);
        go.transform.SetPositionAndRotation(new Vector3(x, y, z), Quaternion.Euler(0, yaw, 0));
        return go.transform;
    }

    // a light fixture with its own lamp light given a cone angle and a reach where point lights only take the reach
    private static Transform Lamp(string room, string prefab, float x, float y, float z, float yaw, float angle, float range)
    {
        Transform fixture = Prop(F(room, "Lights"), prefab, x, y, z, yaw);
        Light light = fixture.GetComponentInChildren<Light>();
        if (light == null) throw new System.Exception(prefab + " has no Lamp Light child");
        SerializedObject so = new SerializedObject(light);
        so.FindProperty("m_Range").floatValue = range;
        so.FindProperty("m_Color").colorValue = LampColor;
        if (light.type == LightType.Spot)
        {
            so.FindProperty("m_SpotAngle").floatValue = angle;
            so.FindProperty("m_InnerSpotAngle").floatValue = angle * 0.8f;
        }
        so.ApplyModifiedPropertiesWithoutUndo();
        return fixture;
    }

    // a kit staircase turned to climb the given way with its top step level with the floor it leads to
    // side lines its side up with a line at across using minus for its low side plus for its high side or c for its middle
    private static void Stairs(string room, string name, string prefab, char climb, char side, float across, float topEdge, float topY)
    {
        Transform stairs = Prop(F(room, "Stairs"), prefab, 0, 0, 0, 0);
        stairs.name = name;
        Collider[] colliders = stairs.GetComponentsInChildren<Collider>();

        // the model climbs toward whichever end of its z axis has the higher step
        Physics.SyncTransforms();
        Bounds b = BoundsOf(stairs);
        bool climbsPlusZ = StepHeight(colliders, b.center.x, b.max.z - 0.5f) > StepHeight(colliders, b.center.x, b.min.z + 0.5f);
        float yaw = climb == 'N' ? 0 : climb == 'E' ? 90 : climb == 'S' ? 180 : -90;
        if (!climbsPlusZ) yaw += 180;
        stairs.rotation = Quaternion.Euler(0, yaw, 0);
        Physics.SyncTransforms();

        bool alongZ = climb == 'N' || climb == 'S';
        float sign = climb == 'N' || climb == 'E' ? 1 : -1;
        b = BoundsOf(stairs);
        float outerEnd = alongZ ? (sign > 0 ? b.max.z : b.min.z) : (sign > 0 ? b.max.x : b.min.x);
        float crossMin = alongZ ? b.min.x : b.min.z;
        float crossMax = alongZ ? b.max.x : b.max.z;
        float crossMiddle = (crossMin + crossMax) / 2;

        // walk in from the top end down the middle so the railings never count
        float topEnd = float.NaN, tread = float.MinValue;
        for (float d = 0; d < 1.5f; d += 0.02f)
        {
            float along = outerEnd - sign * d;
            float height = alongZ ? StepHeight(colliders, crossMiddle, along) : StepHeight(colliders, along, crossMiddle);
            if (height == float.MinValue) continue;
            if (float.IsNaN(topEnd)) topEnd = along;
            tread = Mathf.Max(tread, height);
        }
        if (float.IsNaN(topEnd)) throw new System.Exception("Can't find the steps of " + name + ". Its prefab needs a collider");

        float crossShift = side == '-' ? across - crossMin : side == '+' ? across - crossMax : across - crossMiddle;
        float alongShift = topEdge - topEnd;
        stairs.position += new Vector3(alongZ ? crossShift : alongShift, topY - tread, alongZ ? alongShift : crossShift);
    }

    // the top of the stairs straight below a point or the lowest float where there is none
    private static float StepHeight(Collider[] colliders, float x, float z)
    {
        float height = float.MinValue;
        Ray ray = new Ray(new Vector3(x, 1000, z), Vector3.down);
        foreach (Collider c in colliders)
            if (c.Raycast(ray, out RaycastHit hit, 2000)) height = Mathf.Max(height, hit.point.y);
        return height;
    }

    // moves an object up or down so its lowest point rests on a surface
    private static void RestOn(Transform t, float surfaceY)
    {
        t.position += Vector3.up * (surfaceY - BoundsOf(t).min.y);
    }

    // the box around every renderer under an object
    private static Bounds BoundsOf(Transform t)
    {
        Renderer[] renderers = t.GetComponentsInChildren<Renderer>();
        Bounds b = renderers[0].bounds;
        foreach (Renderer r in renderers) b.Encapsulate(r.bounds);
        return b;
    }

    // a security camera watching the props the hack can change
    private static void SecurityCam(string room, string name, float x, float y, float z, float yaw, params Transform[] props)
    {
        Transform camera = Prop(F(room, "Security"), "SecurityCamera", x, y, z, yaw);
        camera.name = name;
        SetObjects(camera.GetComponent<SecurityCamera>(), "props", props);
    }

    // a guard that stands still facing a way or walks a loop of points kept beside him
    private static Transform Guard(string room, string name, string prefab, float x, float y, float z, float yaw, float wait = 2, params Vector3[] points)
    {
        Transform folder = F(room, "Guards");
        Transform guard = Prop(folder, prefab, x, y, z, yaw);
        guard.name = name;
        if (points.Length == 0) return guard;

        Transform[] patrol = new Transform[points.Length];
        for (int i = 0; i < points.Length; i++) patrol[i] = Empty(folder, name + "_" + (char)('A' + i), points[i]);
        EnemyAI ai = guard.GetComponent<EnemyAI>();
        SetObjects(ai, "patrolPoints", patrol);
        SetFloat(ai, "waitAtPoint", wait);
        return guard;
    }

    // a gadget pickup with how many it gives
    private static void Pickup(string room, string name, string prefab, int amount, float x, float y, float z)
    {
        Transform pickup = Prop(F(room, "Pickups"), prefab, x, y, z, 0);
        pickup.name = name;
        RestOn(pickup, y);
        SetInt(pickup.GetComponent<GadgetPickup>(), "amount", amount);
    }

    // a coin pile with its own value
    private static void Coins(string room, string name, int coins, float x, float y, float z)
    {
        Transform pile = Prop(F(room, "Pickups"), "CoinPile", x, y, z, 0);
        pile.name = name;
        RestOn(pile, y);
        SetInt(pile.GetComponent<Loot>(), "coins", coins);
    }

    // a camera pan whose children are the points it flies through
    private static CameraPan Pan(string room, string name, Transform target, float lookHeight, float moveTime, params Vector3[] points)
    {
        Transform pan = Empty(F(room, "Triggers"), name, points[points.Length - 1]);
        for (int i = 0; i < points.Length; i++) Empty(pan, "Point " + (i + 1), points[i]);
        CameraPan camera = pan.gameObject.AddComponent<CameraPan>();
        SetObject(camera, "target", target);
        SetFloat(camera, "lookHeight", lookHeight);
        SetFloat(camera, "moveTime", moveTime);
        return camera;
    }

    // finds a prefab model material or sound by its exact file name anywhere in the project
    private static T Load<T>(string name) where T : Object
    {
        if (cache.TryGetValue(name, out Object found)) return (T)found;
        string[] filters = typeof(T) == typeof(Material) ? new[] { "t:Material" }
            : typeof(T) == typeof(AudioClip) ? new[] { "t:AudioClip" }
            : new[] { "t:Prefab", "t:Model" };
        foreach (string filter in filters)
        {
            foreach (string guid in AssetDatabase.FindAssets(name + " " + filter))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                if (System.IO.Path.GetFileNameWithoutExtension(path) != name) continue;
                T asset = AssetDatabase.LoadAssetAtPath<T>(path);
                if (asset == null) continue;
                cache[name] = asset;
                return asset;
            }
        }
        throw new System.Exception("Can't find " + name);
    }

    // sets a whole number field on a component
    private static void SetInt(Object target, string field, int value)
    {
        SerializedObject so = new SerializedObject(target);
        Property(so, field).intValue = value;
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    // sets a number field on a component
    private static void SetFloat(Object target, string field, float value)
    {
        SerializedObject so = new SerializedObject(target);
        Property(so, field).floatValue = value;
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    // sets a tick box on a component
    private static void SetBool(Object target, string field, bool value)
    {
        SerializedObject so = new SerializedObject(target);
        Property(so, field).boolValue = value;
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    // sets a text field on a component
    private static void SetString(Object target, string field, string value)
    {
        SerializedObject so = new SerializedObject(target);
        Property(so, field).stringValue = value;
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    // sets a reference field on a component
    private static void SetObject(Object target, string field, Object value)
    {
        SerializedObject so = new SerializedObject(target);
        Property(so, field).objectReferenceValue = value;
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    // sets a list field on a component to the given references
    private static void SetObjects(Object target, string field, params Object[] values)
    {
        SerializedObject so = new SerializedObject(target);
        SerializedProperty list = Property(so, field);
        list.arraySize = values.Length;
        for (int i = 0; i < values.Length; i++) list.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    // a saved field by name with a clear message when a script is missing it
    private static SerializedProperty Property(SerializedObject so, string field)
    {
        SerializedProperty property = so.FindProperty(field);
        if (property == null) throw new System.Exception(so.targetObject.GetType().Name + " has no field " + field + ". Do the guide's code steps first.");
        return property;
    }
}