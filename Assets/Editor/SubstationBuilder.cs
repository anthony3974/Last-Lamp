using System.Collections.Generic;
using System.Linq;
using LastLamp;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// One-off tool: builds the graybox of Substation_01, the fourth level, from Art/Level4/floor_plan_2.svg: the service
/// tunnel, the battery hall, the switchyard with its four bell towers, and the control house, with their doors, stairs,
/// lamps and checkpoints. The giant, the bells, the tower lamps and the levers don't work yet; the bells, ropes and
/// levers are only shapes. Delete once checked.
///
/// Positions are given as on the floor plan, in metres: px east from its left edge, py south from its top edge.
/// The tunnel's entrance ends up at the world's origin and the level runs north, toward +Z.
/// </summary>
public static class SubstationBuilder
{
    const string SceneName = "Substation_01";
    const string ScenePath = "Assets/Scenes/Substation_01.unity";
    const string SceneFolder = "Assets/Scenes/Substation_01";
    const string RowhousePath = "Assets/Scenes/Rowhouse_01.unity";
    const string WarehousePath = "Assets/Scenes/Warehouse_01.unity";

    const float Thick = 0.4f, Slab = 0.2f, DoorTop = 2.6f, RailHeight = 1.1f;
    const float TunnelTop = 4.2f, RoomTop = 4.8f, TallTop = 8.8f, FenceTop = 5f, UpperFloor = 4f;
    const float LampHeight = 3.7f, LowLampHeight = 3.1f;
    const float SillHeight = 0.9f, WindowTop = 2.4f;

    static Material floorMaterial, wallMaterial, steel, roofMetal, wood, iron, glow;
    static int blocker;
    static GameObject lampPrefab, checkpointPrefab;

    // The warehouse's front door, for its sounds.
    static AudioClip creak, shut;
    static GameObject voiceTemplate;

    [MenuItem("Tools/Build Substation")]
    public static void Run()
    {
        if (AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath) != null)
        {
            Debug.LogError($"Build Substation: {ScenePath} already exists, so this has already been run.");
            return;
        }
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

        // A copy of the rowhouse, so the sky, ambient light and NavMesh settings match. Its own objects go,
        // after a crate and the end point are copied from them.
        if (!AssetDatabase.CopyAsset(RowhousePath, ScenePath))
        {
            Debug.LogError("Build Substation: couldn't copy the rowhouse scene.");
            return;
        }
        if (!AssetDatabase.IsValidFolder(SceneFolder)) AssetDatabase.CreateFolder("Assets/Scenes", SceneName);

        Scene scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        LoadAssets();
        Scene warehouse = EditorSceneManager.OpenScene(WarehousePath, OpenSceneMode.Additive);
        CopyDoorSounds(warehouse, scene);
        EditorSceneManager.CloseScene(warehouse, true);
        SceneManager.SetActiveScene(scene);

        Build(scene);
        Object.DestroyImmediate(voiceTemplate);

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        AddToBuildList();
        AssetDatabase.SaveAssets();
        Debug.Log("Build Substation: finished.");
    }

    static void LoadAssets()
    {
        floorMaterial = Material("Graybox_Floor");
        wallMaterial = Material("Graybox_Wall");
        steel = Material("Warehouse_Rusted_Steel");
        roofMetal = Material("Warehouse_Roof_Metal");
        wood = Material("Door_Wood");
        iron = Material("Door_Iron");
        glow = Material("Lamp_Glow");
        lampPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Lamp.prefab");
        checkpointPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Checkpoint.prefab");
        blocker = LayerMask.NameToLayer("VisionBlocker");
    }

    static Material Material(string name) => AssetDatabase.LoadAssetAtPath<Material>($"Assets/Materials/{name}.mat");
    static GameObject Root(Scene scene, string name) => scene.GetRootGameObjects().First(root => root.name == name);

    static void CopyDoorSounds(Scene warehouse, Scene target)
    {
        GameObject front = Root(warehouse, "Warehouse").transform.Find("Front_Door").gameObject;
        var door = new SerializedObject(front.GetComponent<Door>());
        creak = (AudioClip)door.FindProperty("creak").objectReferenceValue;
        shut = (AudioClip)door.FindProperty("shut").objectReferenceValue;

        voiceTemplate = new GameObject("Voice Template");
        SceneManager.MoveGameObjectToScene(voiceTemplate, target);
        EditorUtility.CopySerialized(front.GetComponent<AudioSource>(), voiceTemplate.AddComponent<AudioSource>());
    }

    static void Build(Scene scene)
    {
        GameObject crateTemplate = Root(scene, "Rowhouse").transform.Find("Ground Floor/Crates/Crate_01").gameObject;
        GameObject endTemplate = Root(scene, "End Point");
        GameObject level = Root(scene, "Level");
        GameObject navSurface = Root(scene, "Nav Surface");
        var old = scene.GetRootGameObjects().Where(root => root != level && root != navSurface && root != voiceTemplate).ToList();

        Transform substation = NewRoot("Substation");
        Box("Ground", substation, P(24f, 36f, -Slab / 2f), new Vector3(48.8f, Slab, 72.8f), floorMaterial);
        BuildTunnel(substation);
        BuildBatteryHall(substation);
        BuildSwitchyard(substation, crateTemplate);
        BuildTower(substation, "Tower_A", false, 33f);
        BuildTower(substation, "Tower_C", true, 33f);
        BuildTallTower(substation, "Tower_B", false, 17f);
        BuildTallTower(substation, "Tower_D", true, 17f);
        BuildControlHouse(substation, crateTemplate);

        BuildLamps();
        Checkpoint first = BuildCheckpoints();
        BuildEndPoint(endTemplate);
        SetUpLevel(level, first);

        foreach (GameObject root in old) Object.DestroyImmediate(root);
        GameObject.Find("End Point (new)").name = "End Point";

        // The doors come after the bake, so the NavMesh runs through the doorways.
        BakeNavMesh(navSurface.GetComponent<NavMeshSurface>());
        BuildDoors();
    }

    // --- Plan coordinates ---

    static Vector3 P(float px, float py, float y = 0f) => new Vector3(px - 24f, y, 72f - py);

    // A box covering this part of the plan, with its top at the given height.
    static GameObject Plate(string name, Transform parent, float px0, float px1, float py0, float py1, float top, float thickness, Material material)
    {
        return Box(name, parent, P((px0 + px1) / 2f, (py0 + py1) / 2f, top - thickness / 2f),
            new Vector3(px1 - px0, thickness, py1 - py0), material, blocker);
    }

    // --- Walls ---

    struct Opening
    {
        public float From, To, Bottom, Top;
        public Opening(float from, float to, float bottom, float top)
        {
            From = from; To = to; Bottom = bottom; Top = top;
        }
    }

    static Opening Doorway(float from, float to) => new Opening(from, to, 0f, DoorTop);

    // A wall running east to west on the plan. It reaches half a wall past each end, to fill the corners.
    static Transform EastWest(string name, Transform parent, float py, float px0, float px1, float bottom, float top, params Opening[] openings)
    {
        var shifted = openings.Select(o => new Opening(o.From - 24f, o.To - 24f, o.Bottom, o.Top)).ToArray();
        return Wall(name, parent, false, 72f - py, px0 - 24f - Thick / 2f, px1 - 24f + Thick / 2f, bottom, top, shifted);
    }

    // A wall running north to south on the plan. It stops half a wall short of each end, inside the corners.
    static Transform NorthSouth(string name, Transform parent, float px, float py0, float py1, float bottom, float top, params Opening[] openings)
    {
        var turned = openings.Select(o => new Opening(72f - o.To, 72f - o.From, o.Bottom, o.Top)).ToArray();
        return Wall(name, parent, true, px - 24f, 72f - py1 + Thick / 2f, 72f - py0 - Thick / 2f, bottom, top, turned);
    }

    // A wall along X (alongZ false) or Z (alongZ true) on the given line, from one end to the other, with gaps.
    static Transform Wall(string name, Transform parent, bool alongZ, float line, float from, float to, float bottom, float top, Opening[] openings)
    {
        Transform wall = Group(name, parent);
        float cursor = from;
        int piece = 1;

        void Piece(float a0, float a1, float y0, float y1)
        {
            if (a1 - a0 <= 0.001f || y1 - y0 <= 0.001f) return;
            float a = (a0 + a1) / 2f;
            float y = (y0 + y1) / 2f;
            Vector3 position = alongZ ? new Vector3(line, y, a) : new Vector3(a, y, line);
            Vector3 size = alongZ ? new Vector3(Thick, y1 - y0, a1 - a0) : new Vector3(a1 - a0, y1 - y0, Thick);
            Box($"Piece_{piece++:00}", wall, position, size, wallMaterial, blocker);
        }

        foreach (var opening in openings.OrderBy(o => o.From))
        {
            Piece(cursor, opening.From, bottom, top);
            Piece(opening.From, opening.To, bottom, opening.Bottom);
            Piece(opening.From, opening.To, opening.Top, top);
            cursor = opening.To;
        }
        Piece(cursor, to, bottom, top);
        return wall;
    }

    // --- Parts of the level ---

    static void BuildTunnel(Transform substation)
    {
        Transform tunnel = Group("Tunnel", substation);
        NorthSouth("Wall_West", tunnel, 21f, 60f, 72f, 0f, TunnelTop);
        NorthSouth("Wall_East", tunnel, 27f, 60f, 72f, 0f, TunnelTop);
        EastWest("Wall_South", tunnel, 72f, 21f, 27f, 0f, TunnelTop, Doorway(22.5f, 25.5f));
        // The way he came in is shut behind him.
        Box("Shut_Door", tunnel, P(24f, 72f, DoorTop / 2f), new Vector3(3f, DoorTop, 0.2f), iron, blocker);
        Plate("Roof", tunnel, 20.8f, 27.2f, 60.2f, 72.2f, TunnelTop + Slab, Slab, roofMetal);
    }

    static void BuildBatteryHall(Transform substation)
    {
        Transform hall = Group("Battery_Hall", substation);
        EastWest("Wall_South", hall, 60f, 14f, 34f, 0f, RoomTop, Doorway(22.5f, 25.5f));
        EastWest("Wall_North", hall, 48f, 14f, 34f, 0f, RoomTop, Doorway(22.5f, 25.5f));
        NorthSouth("Wall_West", hall, 14f, 48f, 60f, 0f, RoomTop);
        NorthSouth("Wall_East", hall, 34f, 48f, 60f, 0f, RoomTop);
        Plate("Roof", hall, 13.8f, 34.2f, 47.8f, 60.2f, RoomTop + Slab, Slab, roofMetal);

        Transform racks = Group("Battery_Racks", hall);
        Plate("Rack_01", racks, 17.5f, 18.7f, 51f, 57f, 2.4f, 2.4f, steel);
        Plate("Rack_02", racks, 29.3f, 30.5f, 51f, 57f, 2.4f, 2.4f, steel);
    }

    static void BuildSwitchyard(Transform substation, GameObject crate)
    {
        Transform yard = Group("Switchyard", substation);
        Transform fence = Group("Outer_Walls", yard);
        foreach (float px in new[] { 0f, 48f })
        {
            string side = px < 24f ? "West" : "East";
            NorthSouth($"{side}_North", fence, px, 10f, 17f, 0f, FenceTop);
            NorthSouth($"{side}_Middle", fence, px, 25f, 33f, 0f, FenceTop);
            NorthSouth($"{side}_South", fence, px, 41f, 48f, 0f, FenceTop);
        }
        // These stop short of the control house's and the battery hall's walls.
        EastWest("North_West", fence, 10f, 0f, 13.6f, 0f, FenceTop);
        EastWest("North_East", fence, 10f, 34.4f, 48f, 0f, FenceTop);
        EastWest("South_West", fence, 48f, 0f, 13.6f, 0f, FenceTop);
        EastWest("South_East", fence, 48f, 34.4f, 48f, 0f, FenceTop);

        Transform transformers = Group("Transformers", yard);
        Transformer(transformers, 1, 21f, 40f, 6f, 2.5f);
        Transformer(transformers, 2, 13f, 26.5f, 4f, 3f);
        Transformer(transformers, 3, 31f, 26.5f, 4f, 3f);
        Transformer(transformers, 4, 12f, 12f, 4f, 3f);
        Transformer(transformers, 5, 32f, 12f, 4f, 3f);

        Transform crates = Group("Crates", yard);
        Crate(crate, crates, 1, 10f, 44f);
        Crate(crate, crates, 2, 38f, 44f);

        // The post for the lamp outside the battery hall, to one side of its pool, with an arm out over it.
        Transform post = Group("Lamp_Post", yard);
        Box("Pole", post, P(26.9f, 45.6f, 1.95f), new Vector3(0.15f, 3.9f, 0.15f), steel);
        Box("Arm", post, P(25.45f, 45.6f, 3.85f), new Vector3(3f, 0.08f, 0.08f), steel, 0, false);
    }

    static void Transformer(Transform parent, int number, float px, float py, float width, float depth)
    {
        Plate($"Transformer_{number:00}", parent, px, px + width, py, py + depth, 3f, 3f, steel);
    }

    // A front tower: one room, low enough to light the giant's foot, with its bell on the roof.
    static void BuildTower(Transform substation, string name, bool east, float py0)
    {
        Transform tower = Group(name, substation);
        float X(float px) => east ? 48f - px : px;
        float py1 = py0 + 8f;

        EastWest("Wall_North", tower, py0, 0f + (east ? 40f : 0f), 8f + (east ? 40f : 0f), 0f, RoomTop, Doorway(Mathf.Min(X(3f), X(5f)), Mathf.Max(X(3f), X(5f))));
        EastWest("Wall_South", tower, py1, 0f + (east ? 40f : 0f), 8f + (east ? 40f : 0f), 0f, RoomTop);
        NorthSouth("Wall_Outer", tower, X(0f), py0, py1, 0f, RoomTop);
        NorthSouth("Wall_Yard", tower, X(8f), py0, py1, 0f, RoomTop,
            new Opening(py0 + 1.5f, py0 + 3.5f, SillHeight, WindowTop), Doorway(py0 + 5f, py0 + 7f));
        WindowBlock(tower, X(8f), py0 + 1.5f, py0 + 3.5f, 0f);
        Plate("Roof", tower, X(4f) - 4.2f, X(4f) + 4.2f, py0 - 0.2f, py1 + 0.2f, RoomTop + Slab, Slab, roofMetal);

        Bell(tower, X(1.8f), py0 + 1.8f, RoomTop + Slab, 0f);
        Lever(tower, X(6.7f), py0 + 2.5f, 0f);
    }

    // A back tower: two floors, so the upper lamp can reach the crawling giant's arm. The stair is against the outer wall.
    static void BuildTallTower(Transform substation, string name, bool east, float py0)
    {
        Transform tower = Group(name, substation);
        float X(float px) => east ? 48f - px : px;
        float left = east ? 40f : 0f, right = left + 8f;
        float py1 = py0 + 8f;

        EastWest("Wall_North", tower, py0, left, right, 0f, TallTop);
        EastWest("Wall_South", tower, py1, left, right, 0f, TallTop, Doorway(Mathf.Min(X(4f), X(6f)), Mathf.Max(X(4f), X(6f))));
        NorthSouth("Wall_Outer", tower, X(0f), py0, py1, 0f, TallTop);
        Transform yardWall = Group("Wall_Yard", tower);
        NorthSouth("Ground", yardWall, X(8f), py0, py1, 0f, UpperFloor, Doorway(py0 + 5f, py0 + 7f));
        NorthSouth("Upper", yardWall, X(8f), py0, py1, UpperFloor, TallTop,
            new Opening(py0 + 1.5f, py0 + 3.5f, UpperFloor + SillHeight, UpperFloor + WindowTop));
        WindowBlock(tower, X(8f), py0 + 1.5f, py0 + 3.5f, UpperFloor);
        Plate("Roof", tower, left - 0.2f, right + 0.2f, py0 - 0.2f, py1 + 0.2f, TallTop + Slab, Slab, roofMetal);

        // The upper floor, open over the stair. It has a landing at the head of the stair and covers the room by its foot.
        const float stairWidth = 1.4f, stairInner = 0.2f, stairEdge = stairInner + stairWidth;
        float head = py0 + 1.4f, foot = py0 + 6.6f;
        Transform floor = Group("Upper_Floor", tower);
        Plate("Main", floor, Mathf.Min(X(stairEdge), X(8f)), Mathf.Max(X(stairEdge), X(8f)), py0, py1, UpperFloor, Slab, floorMaterial);
        Plate("Landing", floor, Mathf.Min(X(0f), X(stairEdge)), Mathf.Max(X(0f), X(stairEdge)), py0, head, UpperFloor, Slab, floorMaterial);
        Plate("By_Foot", floor, Mathf.Min(X(0f), X(stairEdge)), Mathf.Max(X(0f), X(stairEdge)), foot, py1, UpperFloor, Slab, floorMaterial);

        float middle = X(stairInner + stairWidth / 2f);
        Stair("Stair", tower, P(middle, foot), P(middle, head, UpperFloor), stairWidth);
        Rail("Rail_Side", tower, P(X(stairEdge + 0.05f), head, UpperFloor), P(X(stairEdge + 0.05f), foot, UpperFloor));
        Rail("Rail_End", tower, P(X(stairInner), foot + 0.05f, UpperFloor), P(X(stairEdge + 0.05f), foot + 0.05f, UpperFloor));

        // The rope is pulled downstairs; the lever is upstairs, by the window.
        Bell(tower, X(5.8f), py0 + 1.6f, TallTop + Slab, 0f);
        Lever(tower, X(6.7f), py0 + 2.5f, UpperFloor);
    }

    // Stops the player jumping out of a window, without blocking sight or pushing the camera in.
    static void WindowBlock(Transform tower, float px, float py0, float py1, float floor)
    {
        var block = new GameObject("Window_Block") { layer = LayerMask.NameToLayer("Ignore Raycast") };
        block.transform.SetParent(tower, false);
        block.transform.position = P(px, (py0 + py1) / 2f, floor + (SillHeight + WindowTop) / 2f);
        block.AddComponent<BoxCollider>().size = new Vector3(0.1f, WindowTop - SillHeight, py1 - py0);
    }

    // Shapes only, until the bells work: a belfry on the roof and a rope hanging down to the floor below.
    static void Bell(Transform tower, float px, float py, float roof, float floor)
    {
        Transform bell = Group("Bell", tower);
        foreach (float x in new[] { -0.7f, 0.7f })
        foreach (float y in new[] { -0.7f, 0.7f })
            Box("Post", bell, P(px + x, py + y, roof + 0.8f), new Vector3(0.12f, 1.6f, 0.12f), steel, 0, false);
        Box("Cap", bell, P(px, py, roof + 1.7f), new Vector3(1.8f, 0.2f, 1.8f), roofMetal, 0, false);

        var body = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        body.name = "Bell_Body";
        Object.DestroyImmediate(body.GetComponent<Collider>());
        body.transform.SetParent(bell, false);
        body.transform.position = P(px, py, roof + 1.05f);
        body.transform.localScale = new Vector3(0.8f, 0.4f, 0.8f);
        body.GetComponent<MeshRenderer>().sharedMaterial = iron;

        float top = roof - Slab;
        Box("Rope", bell, P(px, py, (floor + 1f + top) / 2f), new Vector3(0.05f, top - floor - 1f, 0.05f), wood, 0, false);
    }

    static void Lever(Transform tower, float px, float py, float floor)
    {
        Transform lever = Group("Lever", tower);
        Box("Stand", lever, P(px, py, floor + 0.45f), new Vector3(0.3f, 0.9f, 0.3f), iron, 0, false);
        Box("Handle", lever, P(px, py, floor + 1.1f), new Vector3(0.06f, 0.5f, 0.06f), glow, 0, false);
    }

    static void BuildControlHouse(Transform substation, GameObject crate)
    {
        Transform house = Group("Control_House", substation);
        EastWest("Wall_South", house, 10f, 14f, 34f, 0f, RoomTop, Doorway(22.5f, 25.5f));
        EastWest("Wall_North", house, 0f, 14f, 34f, 0f, RoomTop);
        NorthSouth("Wall_West", house, 14f, 0f, 10f, 0f, RoomTop);
        NorthSouth("Wall_East", house, 34f, 0f, 10f, 0f, RoomTop);
        Plate("Roof", house, 13.8f, 34.2f, -0.2f, 10.2f, RoomTop + Slab, Slab, roofMetal);

        Transform board = Group("Master_Switch", house);
        Box("Board", board, P(24f, 0.45f, 1.2f), new Vector3(2.4f, 2.4f, 0.3f), steel, blocker);
        Box("Handle", board, P(24f, 0.7f, 1.4f), new Vector3(0.1f, 0.7f, 0.1f), glow, 0, false);

        Transform crates = Group("Crates", house);
        Crate(crate, crates, 1, 16f, 3f);
        Crate(crate, crates, 2, 32f, 3f);
    }

    static void Crate(GameObject template, Transform parent, int number, float px, float py)
    {
        var copy = Object.Instantiate(template, parent);
        copy.name = $"Crate_{number:00}";
        copy.transform.SetPositionAndRotation(P(px, py, template.transform.localScale.y / 2f), Quaternion.identity);
    }

    // Steps with one smooth collider under them, as in the rowhouse, so the player walks up a ramp.
    static void Stair(string name, Transform parent, Vector3 foot, Vector3 top, float width)
    {
        Transform stair = Group(name, parent);
        Vector3 flat = top - foot;
        float rise = flat.y;
        flat.y = 0f;
        float run = flat.magnitude;
        Quaternion facing = Quaternion.LookRotation(flat);
        int count = Mathf.CeilToInt(rise / 0.2f);
        float stepRise = rise / count;
        float stepRun = run / count;

        for (int i = 0; i < count; i++)
        {
            float tread = foot.y + stepRise * i + 0.1f;
            Vector3 along = foot + flat.normalized * (stepRun * (i + 0.5f));
            Box($"Step_{i + 1:00}", stair, new Vector3(along.x, tread - stepRise / 2f, along.z), new Vector3(width, stepRise, stepRun), steel, 0, false, facing);
        }

        const float rampThickness = 0.2f;
        Quaternion slope = Quaternion.LookRotation(top - foot);
        var ramp = new GameObject("Ramp_Collider").transform;
        ramp.SetParent(stair, false);
        ramp.localRotation = slope;
        ramp.localPosition = (foot + top) / 2f - slope * Vector3.up * (rampThickness / 2f);
        ramp.gameObject.AddComponent<BoxCollider>().size = new Vector3(width, rampThickness, Vector3.Distance(foot, top));
    }

    static void Rail(string name, Transform parent, Vector3 from, Vector3 to)
    {
        var rail = new GameObject(name).transform;
        rail.SetParent(parent, false);
        rail.localPosition = from;
        rail.localRotation = Quaternion.LookRotation(to - from, Vector3.up);

        float length = Vector3.Distance(from, to);
        var blocking = rail.gameObject.AddComponent<BoxCollider>();
        blocking.center = new Vector3(0f, RailHeight / 2f, length / 2f);
        blocking.size = new Vector3(0.1f, RailHeight, length);

        foreach (float height in new[] { RailHeight, RailHeight / 2f })
            Box("Bar", rail, new Vector3(0f, height, length / 2f), new Vector3(0.06f, 0.06f, length), steel, 0, false);

        int posts = Mathf.Max(1, Mathf.RoundToInt(length / 1.5f));
        for (int i = 0; i <= posts; i++)
            Box("Post", rail, new Vector3(0f, RailHeight / 2f, length * i / posts), new Vector3(0.05f, RailHeight, 0.05f), steel, 0, false);
    }

    // --- Doors ---

    static void BuildDoors()
    {
        Transform doors = NewRoot("Doors");
        // Between rooms that run north to south on the plan.
        DoubleDoor(doors, "Door_Tunnel", P(24f, 60f), 0f, 3f);
        DoubleDoor(doors, "Door_Yard", P(24f, 48f), 0f, 3f);
        DoubleDoor(doors, "Door_Control", P(24f, 10f), 0f, 3f);
        foreach (bool east in new[] { false, true })
        {
            float X(float px) => east ? 48f - px : px;
            string front = east ? "C" : "A", back = east ? "D" : "B";
            DoubleDoor(doors, $"Door_{front}_Yard", P(X(8f), 39f), 90f, 2f);
            DoubleDoor(doors, $"Door_{front}_Alley", P(X(4f), 33f), 0f, 2f);
            DoubleDoor(doors, $"Door_{back}_Yard", P(X(8f), 23f), 90f, 2f);
            DoubleDoor(doors, $"Door_{back}_Alley", P(X(5f), 25f), 0f, 2f);
        }
    }

    static void DoubleDoor(Transform parent, string name, Vector3 position, float turn, float width)
    {
        var holder = new GameObject(name) { layer = blocker };
        holder.transform.SetParent(parent, false);
        holder.transform.SetPositionAndRotation(position, Quaternion.Euler(0f, turn, 0f));
        // Left out of NavMesh bakes, so a shut door doesn't cut the way through.
        holder.AddComponent<NavMeshModifier>().ignoreFromBuild = true;

        var door = holder.AddComponent<Door>();
        EditorUtility.CopySerialized(voiceTemplate.GetComponent<AudioSource>(), holder.GetComponent<AudioSource>());

        Transform Leaf(string leafName, float side)
        {
            Transform pivot = Group(leafName, holder.transform);
            pivot.gameObject.layer = blocker;
            pivot.localPosition = new Vector3(side * width / 2f, 0f, 0f);
            float leafWidth = width / 2f - 0.01f;
            const float height = DoorTop - 0.05f;
            Box("Panel", pivot, new Vector3(-side * leafWidth / 2f, height / 2f, 0f), new Vector3(leafWidth, height, 0.08f), wood, blocker);
            Box("Handle", pivot, new Vector3(-side * (leafWidth - 0.12f), 1.1f, 0f), new Vector3(0.05f, 0.18f, 0.18f), iron, 0, false);
            return pivot;
        }

        var serialized = new SerializedObject(door);
        serialized.FindProperty("leftLeaf").objectReferenceValue = Leaf("Leaf_Left", -1f);
        serialized.FindProperty("rightLeaf").objectReferenceValue = Leaf("Leaf_Right", 1f);
        serialized.FindProperty("creak").objectReferenceValue = creak;
        serialized.FindProperty("shut").objectReferenceValue = shut;
        serialized.ApplyModifiedPropertiesWithoutUndo();
    }

    // --- Lights, checkpoints, end, level ---

    static void BuildLamps()
    {
        Transform lamps = NewRoot("Light Pools");
        void Hung(string name, float px, float py, float ceiling) => Lamp(name, lamps, P(px, py, LampHeight), ceiling);

        Hung("LightPool_Tunnel_01", 23f, 69f, TunnelTop);
        Hung("LightPool_Tunnel_02", 25f, 63f, TunnelTop);
        Hung("LightPool_Hall_01", 16.8f, 57f, RoomTop);
        Hung("LightPool_Hall_02", 31.2f, 50.8f, RoomTop);
        Lamp("LightPool_Yard", lamps, P(24f, 45.6f, LampHeight), 0f);
        Hung("LightPool_Control", 24f, 7f, RoomTop);
        Hung("LightPool_Tower_A", 3f, 38f, RoomTop);
        Hung("LightPool_Tower_C", 45f, 38f, RoomTop);

        // Under the back towers' upper floors, hung lower, with a wider beam to light the same pool.
        foreach (var (name, px) in new[] { ("LightPool_Tower_B", 3.8f), ("LightPool_Tower_D", 44.2f) })
        {
            GameObject lamp = Lamp(name, lamps, P(px, 22f, LowLampHeight), UpperFloor - Slab);
            var light = lamp.transform.Find("Spot Light").GetComponent<Light>();
            light.spotAngle = 88f;
            PrefabUtility.RecordPrefabInstancePropertyModifications(light);
        }
    }

    // A Lamp prefab hung from the ceiling on a chain (ceiling 0 for one on a post).
    static GameObject Lamp(string name, Transform parent, Vector3 position, float ceiling)
    {
        GameObject lamp = Place(lampPrefab, parent, name, position);
        if (ceiling > position.y)
        {
            float length = ceiling - position.y;
            Box("Chain", lamp.transform, new Vector3(0f, length / 2f, 0f), new Vector3(0.04f, length, 0.04f), steel, 0, false);
        }
        return lamp;
    }

    static Checkpoint BuildCheckpoints()
    {
        Transform checkpoints = NewRoot("Checkpoints");
        Checkpoint At(int number, float px, float py) =>
            Place(checkpointPrefab, checkpoints, $"Checkpoint_{number:00}", P(px, py, 0.05f)).GetComponent<Checkpoint>();

        Checkpoint first = At(1, 24f, 70.5f);
        At(2, 24f, 50f);
        At(3, 3f, 38f);
        At(4, 45f, 38f);
        At(5, 44.2f, 22f);
        At(6, 3.8f, 22f);
        return first;
    }

    static GameObject Place(GameObject prefab, Transform parent, string name, Vector3 position)
    {
        var placed = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
        placed.name = name;
        placed.transform.position = position;
        PrefabUtility.RecordPrefabInstancePropertyModifications(placed);
        PrefabUtility.RecordPrefabInstancePropertyModifications(placed.transform);
        return placed;
    }

    static void BuildEndPoint(GameObject template)
    {
        var end = Object.Instantiate(template);
        end.name = "End Point (new)";
        end.transform.position = P(24f, 2.4f, 0.05f);

        var serialized = new SerializedObject(end.GetComponent<EndPoint>());
        serialized.FindProperty("finishedText").stringValue = "YOU MADE IT\n\nE  Restart";
        serialized.FindProperty("nextLevel").stringValue = "";
        serialized.FindProperty("restartLevel").stringValue = "";
        serialized.ApplyModifiedPropertiesWithoutUndo();
    }

    static void SetUpLevel(GameObject level, Checkpoint first)
    {
        Transform start = level.transform.Find("Player Start");
        start.SetPositionAndRotation(P(24f, 70.5f, 0.05f), Quaternion.identity);

        var serialized = new SerializedObject(level.GetComponent<Level>());
        serialized.FindProperty("firstCheckpoint").objectReferenceValue = first;
        serialized.FindProperty("bounds").boundsValue = new Bounds(new Vector3(0f, 5f, 36f), new Vector3(50f, 12f, 74f));
        serialized.ApplyModifiedPropertiesWithoutUndo();
    }

    static void BakeNavMesh(NavMeshSurface surface)
    {
        surface.collectObjects = CollectObjects.Volume;
        surface.center = new Vector3(0f, 5f, 36f);
        surface.size = new Vector3(50f, 12f, 74f);

        Physics.SyncTransforms();
        surface.navMeshData = null;
        surface.BuildNavMesh();

        string path = $"{SceneFolder}/NavMesh.asset";
        AssetDatabase.DeleteAsset(path);
        AssetDatabase.CreateAsset(surface.navMeshData, path);
        EditorUtility.SetDirty(surface);
    }

    static void AddToBuildList()
    {
        var scenes = EditorBuildSettings.scenes.ToList();
        if (scenes.Any(s => s.path == ScenePath)) return;
        scenes.Add(new EditorBuildSettingsScene(ScenePath, true));
        EditorBuildSettings.scenes = scenes.ToArray();
    }

    // --- Pieces ---

    static Transform NewRoot(string name) => new GameObject(name).transform;

    static Transform Group(string name, Transform parent)
    {
        var group = new GameObject(name).transform;
        group.SetParent(parent, false);
        return group;
    }

    static GameObject Box(string name, Transform parent, Vector3 position, Vector3 size, Material material,
        int layer = 0, bool solid = true, Quaternion? rotation = null)
    {
        var box = GameObject.CreatePrimitive(PrimitiveType.Cube);
        box.name = name;
        box.layer = layer;
        box.transform.SetParent(parent, false);
        box.transform.localPosition = position;
        box.transform.localRotation = rotation ?? Quaternion.identity;
        box.transform.localScale = size;
        box.GetComponent<MeshRenderer>().sharedMaterial = material;
        if (!solid) Object.DestroyImmediate(box.GetComponent<Collider>());
        return box;
    }
}
