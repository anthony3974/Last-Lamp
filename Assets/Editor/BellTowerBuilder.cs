using System.Collections.Generic;
using System.Linq;
using LastLamp;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// One-off tool: makes the bells and lamps of Substation_01's four towers work. It gives each belfry a swinging bell
/// with a rope to pull, makes each lever light a big lamp on the tower's yard side, marks where the giant is to stand
/// under each lamp, and leaves the level one checkpoint, in the battery hall. It changes the scene in place. Delete
/// once checked.
///
/// Positions are given as on the floor plan, in metres: px east from its left edge, py south from its top edge.
/// </summary>
public static class BellTowerBuilder
{
    const string ScenePath = "Assets/Scenes/Substation_01.unity";
    const string BellMeshPath = "Assets/Scenes/Substation_01/Bell.asset";
    const string BronzePath = "Assets/Materials/Bell_Bronze.mat";
    const string HempPath = "Assets/Materials/Rope_Hemp.mat";
    const string GripPath = "Assets/Materials/Rope_Grip.mat";

    struct Tower
    {
        public string Name;
        public bool East, Tall;
        public float RopePx, RopePy, LeverPx, LeverPy, LampPy, Pitch;
    }

    // Px are for a west tower; east ones are mirrored. Each bell has its own note.
    static readonly Tower[] Towers =
    {
        new Tower { Name = "Tower_A", RopePx = 1.8f, RopePy = 34.8f, LeverPx = 6.7f, LeverPy = 35.5f, LampPy = 35.5f, Pitch = 1f },
        new Tower { Name = "Tower_C", East = true, RopePx = 1.8f, RopePy = 34.8f, LeverPx = 6.7f, LeverPy = 35.5f, LampPy = 35.5f, Pitch = 0.89f },
        new Tower { Name = "Tower_B", Tall = true, RopePx = 5.8f, RopePy = 18.6f, LeverPx = 6.7f, LeverPy = 19.5f, LampPy = 19.5f, Pitch = 0.79f },
        new Tower { Name = "Tower_D", East = true, Tall = true, RopePx = 5.8f, RopePy = 18.6f, LeverPx = 6.7f, LeverPy = 19.5f, LampPy = 19.5f, Pitch = 0.67f },
    };

    static Material bronze, hemp, grip, iron, wood, steel, glow;
    static AudioClip toll, clunk;
    static Light lightTemplate;
    static Mesh bellMesh;

    [MenuItem("Tools/Add Bell Towers")]
    public static void Run()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        Scene scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        if (Object.FindObjectsByType<BellRope>(FindObjectsSortMode.None).Length > 0)
        {
            Debug.LogError("Add Bell Towers: the bells are already in, so this has already been run.");
            return;
        }

        LoadAssets();
        Transform substation = scene.GetRootGameObjects().First(root => root.name == "Substation").transform;
        foreach (Tower tower in Towers)
        {
            Transform holder = substation.Find(tower.Name);
            BuildBell(holder, tower);
            BuildLamp(holder, tower);
        }
        KeepOnlyHallCheckpoint(scene);

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets();
        Debug.Log("Add Bell Towers: finished.");
    }

    static void LoadAssets()
    {
        iron = Material("Door_Iron");
        wood = Material("Door_Wood");
        steel = Material("Warehouse_Rusted_Steel");
        glow = Material("Lamp_Glow");
        toll = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/Bell_Toll.wav");
        clunk = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/Clank.wav");
        lightTemplate = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Lamp.prefab").GetComponentInChildren<Light>();

        bronze = new Material(Material("Graybox_Wall"));
        bronze.SetColor("_BaseColor", new Color(0.42f, 0.3f, 0.13f));
        bronze.SetFloat("_Metallic", 0.75f);
        bronze.SetFloat("_Smoothness", 0.45f);
        AssetDatabase.CreateAsset(bronze, BronzePath);

        hemp = new Material(Material("Graybox_Wall"));
        hemp.SetColor("_BaseColor", new Color(0.62f, 0.5f, 0.3f));
        AssetDatabase.CreateAsset(hemp, HempPath);

        // The grip glows faintly, so the rope can be found in a dark tower.
        grip = new Material(Material("Graybox_Wall"));
        grip.SetColor("_BaseColor", new Color(0.55f, 0.06f, 0.04f));
        grip.EnableKeyword("_EMISSION");
        grip.SetColor("_EmissionColor", new Color(0.12f, 0.01f, 0.005f));
        grip.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
        AssetDatabase.CreateAsset(grip, GripPath);

        bellMesh = MakeBellMesh();
        AssetDatabase.CreateAsset(bellMesh, BellMeshPath);
    }

    static Material Material(string name) => AssetDatabase.LoadAssetAtPath<Material>($"Assets/Materials/{name}.mat");

    static Vector3 P(float px, float py, float y = 0f) => new Vector3(px - 24f, y, 72f - py);

    // A bell's outline turned about its middle: down the outside from the crown to the lip, then back up the inside.
    static Mesh MakeBellMesh()
    {
        Vector2[] outline =
        {
            new Vector2(0f, 0f), new Vector2(0.15f, -0.02f), new Vector2(0.23f, -0.09f), new Vector2(0.26f, -0.25f),
            new Vector2(0.28f, -0.45f), new Vector2(0.33f, -0.62f), new Vector2(0.41f, -0.76f), new Vector2(0.48f, -0.85f),
            new Vector2(0.47f, -0.9f), new Vector2(0.41f, -0.87f), new Vector2(0.31f, -0.66f), new Vector2(0.23f, -0.4f),
            new Vector2(0.19f, -0.16f), new Vector2(0f, -0.1f),
        };
        const int around = 32;
        var vertices = new List<Vector3>();
        var triangles = new List<int>();
        foreach (Vector2 point in outline)
        {
            for (int i = 0; i <= around; i++)
            {
                float angle = i * 2f * Mathf.PI / around;
                vertices.Add(new Vector3(Mathf.Cos(angle) * point.x, point.y, Mathf.Sin(angle) * point.x));
            }
        }
        for (int ring = 0; ring + 1 < outline.Length; ring++)
        {
            for (int i = 0; i < around; i++)
            {
                int a = ring * (around + 1) + i, b = a + around + 1;
                triangles.AddRange(new[] { a, a + 1, b, a + 1, b + 1, b });
            }
        }
        var mesh = new Mesh { name = "Bell" };
        mesh.SetVertices(vertices);
        mesh.SetTriangles(triangles, 0);
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        return mesh;
    }

    static void BuildBell(Transform holder, Tower tower)
    {
        Transform belfry = holder.Find("Bell");
        Object.DestroyImmediate(belfry.Find("Bell_Body").gameObject);

        float px = tower.East ? 48f - tower.RopePx : tower.RopePx;
        float roof = tower.Tall ? 9f : 5f;
        Vector3 pivotPoint = P(px, tower.RopePy, roof + 1.45f);

        Transform pivot = Child("Swing", belfry, pivotPoint);
        Box("Yoke", pivot, pivotPoint, new Vector3(1.5f, 0.14f, 0.16f), wood);
        var body = Child("Bell_Body", pivot, pivotPoint + Vector3.down * 0.06f).gameObject;
        body.AddComponent<MeshFilter>().sharedMesh = bellMesh;
        body.AddComponent<MeshRenderer>().sharedMaterial = bronze;
        Box("Clapper_Rod", pivot, pivotPoint + Vector3.down * 0.55f, new Vector3(0.04f, 0.75f, 0.04f), iron);
        Box("Clapper", pivot, pivotPoint + Vector3.down * 0.95f, new Vector3(0.14f, 0.14f, 0.14f), iron);

        AudioSource voice = Voice(Child("Voice", belfry, pivotPoint), 6f, 100f);
        voice.pitch = tower.Pitch;

        // A new rope in place of the plain one, with a thick grip at hand height. It runs on above the roof far enough
        // that pulling it never shows its top end.
        Object.DestroyImmediate(belfry.Find("Rope").gameObject);
        float floor = 0f, bottom = floor + 0.95f, top = roof + 0.9f;
        Transform rope = Child("Rope", belfry, P(px, tower.RopePy));
        Box("Line", rope, P(px, tower.RopePy, (bottom + top) / 2f), new Vector3(0.07f, top - bottom, 0.07f), hemp);
        Box("Grip", rope, P(px, tower.RopePy, floor + 1.7f), new Vector3(0.12f, 0.6f, 0.12f), grip);
        Box("Knot", rope, P(px, tower.RopePy, bottom), new Vector3(0.16f, 0.14f, 0.16f), hemp);

        var pull = Child("Pull", belfry, P(px, tower.RopePy)).gameObject.AddComponent<BellRope>();
        Set(pull, "bell", pivot);
        Set(pull, "rope", rope);
        Set(pull, "grip", rope.Find("Grip"));
        Set(pull, "voice", voice);
        Set(pull, "toll", toll);
    }

    // The lamp hangs outside the yard wall, above the window, aimed at where the giant will stand.
    static void BuildLamp(Transform holder, Tower tower)
    {
        float X(float px) => tower.East ? 48f - px : px;
        // The front lamps are aimed low, at a foot; the back ones higher, at a crawling giant's arm.
        float height = tower.Tall ? 6.9f : 3.2f;
        float aimHeight = tower.Tall ? 2.5f : 0.5f;
        // The safe zone is the part of the ground the beam lights: from this far east of the wall's line, this long.
        float zoneStart = tower.Tall ? 12.5f : 11f;
        float zoneLength = tower.Tall ? 6f : 7f;
        const float lampPx = 8.55f, spotPx = 15f;

        Transform lamp = Child("Lamp", holder, P(X(lampPx), tower.LampPy, height));
        Vector3 aim = P(X(spotPx), tower.LampPy, aimHeight) - lamp.position;
        Quaternion facing = Quaternion.LookRotation(aim);

        Box("Bracket", lamp, P(X(8.3f), tower.LampPy, height), new Vector3(0.3f, 0.08f, 0.08f), steel);
        Box("Housing", lamp, lamp.position, new Vector3(0.55f, 0.55f, 0.35f), iron, facing);

        Transform beam = Child("Beam", lamp, lamp.position);
        Box("Lens", beam, lamp.position + facing * Vector3.forward * 0.19f, new Vector3(0.42f, 0.42f, 0.02f), glow, facing);

        // In front of the lens, so the housing doesn't shade its own light.
        Transform spot = Child("Spot Light", beam, lamp.position + facing * Vector3.forward * 0.25f);
        spot.rotation = facing;
        var light = spot.gameObject.AddComponent<Light>();
        EditorUtility.CopySerialized(lightTemplate, light);
        light.type = LightType.Spot;
        light.range = 24f;
        light.spotAngle = 50f;
        light.innerSpotAngle = 32f;
        light.intensity = 170f;
        light.shadows = LightShadows.Soft;

        Transform zone = Child("Safe Zone", beam, P(X(zoneStart), tower.LampPy, height));
        zone.rotation = Quaternion.LookRotation(tower.East ? Vector3.left : Vector3.right);
        var pool = new SerializedObject(zone.gameObject.AddComponent<LampZone>());
        pool.FindProperty("shape").enumValueIndex = (int)LightPoolShape.Wedge;
        pool.FindProperty("length").floatValue = zoneLength;
        pool.FindProperty("nearWidth").floatValue = 3f;
        pool.FindProperty("farWidth").floatValue = 6f;
        pool.FindProperty("reachBelow").floatValue = height + 0.5f;
        pool.ApplyModifiedPropertiesWithoutUndo();
        beam.gameObject.SetActive(false);

        Child("Giant Spot", holder, P(X(spotPx), tower.LampPy));

        // The lever's handle tips from the top of its stand.
        Transform lever = holder.Find("Lever");
        float floor = tower.Tall ? 4f : 0f;
        float leverPx = X(tower.LeverPx);
        Transform handle = Child("Pivot", lever, P(leverPx, tower.LeverPy, floor + 0.9f));
        handle.rotation = Quaternion.LookRotation(tower.East ? Vector3.left : Vector3.right);
        lever.Find("Handle").SetParent(handle, true);

        var use = Child("Switch", lever, P(leverPx, tower.LeverPy, floor)).gameObject.AddComponent<LampLever>();
        Set(use, "beam", beam.gameObject);
        Set(use, "handle", handle);
        Set(use, "voice", Voice(Child("Voice", lever, P(leverPx, tower.LeverPy, floor + 1f)), 2f, 30f));
        Set(use, "clunk", clunk);
    }

    // The one checkpoint left is the battery hall's, and it becomes the level's first: where every catch sends him.
    static void KeepOnlyHallCheckpoint(Scene scene)
    {
        Transform checkpoints = scene.GetRootGameObjects().First(root => root.name == "Checkpoints").transform;
        var hall = checkpoints.Find("Checkpoint_02").GetComponent<Checkpoint>();
        for (int i = checkpoints.childCount - 1; i >= 0; i--)
        {
            GameObject checkpoint = checkpoints.GetChild(i).gameObject;
            if (checkpoint != hall.gameObject) Object.DestroyImmediate(checkpoint);
        }
        hall.name = "Checkpoint_01";
        PrefabUtility.RecordPrefabInstancePropertyModifications(hall.gameObject);

        Level level = scene.GetRootGameObjects().First(root => root.name == "Level").GetComponent<Level>();
        Set(level, "firstCheckpoint", hall);
    }

    static Transform Child(string name, Transform parent, Vector3 position)
    {
        var child = new GameObject(name).transform;
        child.SetParent(parent, false);
        child.position = position;
        return child;
    }

    static void Box(string name, Transform parent, Vector3 position, Vector3 size, Material material, Quaternion? rotation = null)
    {
        var box = GameObject.CreatePrimitive(PrimitiveType.Cube);
        box.name = name;
        Object.DestroyImmediate(box.GetComponent<Collider>());
        box.transform.localScale = size;
        box.transform.SetPositionAndRotation(position, rotation ?? Quaternion.identity);
        box.transform.SetParent(parent, true);
        box.GetComponent<MeshRenderer>().sharedMaterial = material;
    }

    static AudioSource Voice(Transform holder, float fullWithin, float heardWithin)
    {
        var voice = holder.gameObject.AddComponent<AudioSource>();
        voice.playOnAwake = false;
        voice.spatialBlend = 1f;
        voice.rolloffMode = AudioRolloffMode.Linear;
        voice.minDistance = fullWithin;
        voice.maxDistance = heardWithin;
        return voice;
    }

    static void Set(Object target, string property, Object value)
    {
        var serialized = new SerializedObject(target);
        serialized.FindProperty(property).objectReferenceValue = value;
        serialized.ApplyModifiedPropertiesWithoutUndo();
    }
}
