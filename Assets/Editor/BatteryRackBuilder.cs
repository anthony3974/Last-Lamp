using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

/// <summary>
/// One-off tool: turns the battery hall's two steel blocks in Substation_01 into racks of batteries. It makes the
/// battery materials, the Battery and BatteryRack prefabs, and puts a rack where each block stood, with the same solid
/// shape, so what blocks the way and the view is unchanged. Delete once checked.
/// </summary>
public static class BatteryRackBuilder
{
    const string ScenePath = "Assets/Scenes/Substation_01.unity";
    const string BatteryPath = "Assets/Prefabs/Battery.prefab";
    const string RackPath = "Assets/Prefabs/BatteryRack.prefab";

    // A battery is wide across the rack (x) and narrow along it (z). Its posts are near the two x ends.
    const float Width = 1f, Depth = 0.5f, CaseHeight = 0.66f, LidHeight = 0.07f;
    const float PostX = 0.36f, StrapY = CaseHeight + LidHeight + 0.1f;

    // The rack fills the block it replaces: 1.2 across, 2.4 high, 6 long.
    const float RackWidth = 1.2f, RackHeight = 2.4f, RackLength = 6f;
    const int PerShelf = 9;
    const float Spacing = 0.64f;
    static readonly float[] ShelfTops = { 0.2f, 1.3f };

    [MenuItem("Tools/Build Battery Racks")]
    public static void Run()
    {
        if (AssetDatabase.LoadAssetAtPath<GameObject>(RackPath) != null)
        {
            Debug.LogError($"Build Battery Racks: {RackPath} already exists, so this has already been run.");
            return;
        }
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

        GameObject rack = MakeRack(MakeBattery());

        Scene scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        Transform racks = scene.GetRootGameObjects().First(root => root.name == "Substation").transform
            .Find("Battery_Hall/Battery_Racks");
        foreach (string name in new[] { "Rack_01", "Rack_02" })
        {
            GameObject block = racks.Find(name).gameObject;
            var placed = (GameObject)PrefabUtility.InstantiatePrefab(rack, racks);
            placed.name = name;
            Vector3 at = block.transform.localPosition;
            placed.transform.localPosition = new Vector3(at.x, 0f, at.z);
            placed.transform.SetSiblingIndex(block.transform.GetSiblingIndex());
            Object.DestroyImmediate(block);
        }

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets();
        Debug.Log("Build Battery Racks: finished.");
    }

    static GameObject MakeBattery()
    {
        Material body = Make("Battery_Case", new Color(0.13f, 0.19f, 0.17f), 0f, 0.55f);
        Material lid = Make("Battery_Lid", new Color(0.23f, 0.23f, 0.24f), 0f, 0.45f);
        Material label = Make("Battery_Label", new Color(0.75f, 0.52f, 0.08f), 0f, 0.25f);
        Material red = Make("Battery_Red", new Color(0.65f, 0.05f, 0.03f), 0f, 0.5f);
        Material black = Make("Battery_Black", new Color(0.02f, 0.02f, 0.02f), 0f, 0.4f);
        Material lead = Make("Battery_Lead", new Color(0.55f, 0.56f, 0.58f), 0.8f, 0.5f);
        Material white = Make("Battery_White", new Color(0.75f, 0.75f, 0.7f), 0f, 0.25f);

        var battery = new GameObject("Battery");
        Transform root = battery.transform;
        Box("Case", root, new Vector3(0f, CaseHeight / 2f, 0f), new Vector3(Width, CaseHeight, Depth), body);
        Box("Lid", root, new Vector3(0f, CaseHeight + LidHeight / 2f, 0f),
            new Vector3(Width + 0.04f, LidHeight, Depth + 0.04f), lid);

        float top = CaseHeight + LidHeight;
        for (int i = -1; i <= 1; i++)
        {
            Round($"Vent_Cap_{i + 2}", root, new Vector3(i * 0.15f, top + 0.02f, 0f), 0.09f, 0.04f, black);
        }

        // Positive at +x, negative at -x. Both ends carry a label and their sign, to be read from either side of the rack.
        foreach (int side in new[] { 1, -1 })
        {
            bool positive = side > 0;
            string end = positive ? "Positive" : "Negative";
            Round($"{end}_Collar", root, new Vector3(side * PostX, top + 0.025f, 0f), 0.17f, 0.05f, positive ? red : black);
            Round($"{end}_Post", root, new Vector3(side * PostX, top + 0.07f, 0f), 0.08f, 0.1f, lead);

            float face = side * (Width / 2f);
            Detail($"{end}_Label", root, new Vector3(face + side * 0.004f, 0.2f, 0f), new Vector3(0.008f, 0.2f, 0.42f), label);
            // Bare marks, not on a square: a white cross on red reads as first aid.
            Material mark = positive ? red : white;
            Detail($"{end}_Dash", root, new Vector3(face + side * 0.005f, 0.48f, 0f), new Vector3(0.01f, 0.055f, 0.2f), mark);
            if (positive)
            {
                Detail($"{end}_Upright", root, new Vector3(face + 0.005f, 0.48f, 0f), new Vector3(0.01f, 0.2f, 0.055f), mark);
            }
        }

        GameObject prefab = PrefabUtility.SaveAsPrefabAsset(battery, BatteryPath);
        Object.DestroyImmediate(battery);
        return prefab;
    }

    static GameObject MakeRack(GameObject battery)
    {
        var steel = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/Warehouse_Rusted_Steel.mat");
        var copper = Make("Battery_Copper", new Color(0.72f, 0.38f, 0.2f), 0.85f, 0.55f);
        int blocker = LayerMask.NameToLayer("VisionBlocker");

        var rack = new GameObject("BatteryRack") { layer = blocker };
        var solid = rack.AddComponent<BoxCollider>();
        solid.center = new Vector3(0f, RackHeight / 2f, 0f);
        solid.size = new Vector3(RackWidth, RackHeight, RackLength);

        Transform frame = Group("Frame", rack.transform);
        foreach (float x in new[] { -1f, 1f })
        {
            float post = x * (RackWidth / 2f - 0.03f);
            foreach (float z in new[] { -1f, 0f, 1f })
            {
                Box("Upright", frame, new Vector3(post, RackHeight / 2f, z * (RackLength / 2f - 0.03f)),
                    new Vector3(0.06f, RackHeight, 0.06f), steel);
            }
            Box("Top_Rail", frame, new Vector3(post, RackHeight - 0.03f, 0f), new Vector3(0.06f, 0.06f, RackLength), steel);
        }
        foreach (float shelf in ShelfTops)
        {
            Box("Shelf", frame, new Vector3(0f, shelf - 0.04f, 0f), new Vector3(RackWidth, 0.08f, RackLength), steel);
        }

        // Every other battery is turned round, so each strap joins one's positive post to the next one's negative.
        float first = -Spacing * (PerShelf - 1) / 2f;
        for (int shelf = 0; shelf < ShelfTops.Length; shelf++)
        {
            Transform row = Group($"Row_{shelf + 1}", rack.transform);
            for (int i = 0; i < PerShelf; i++)
            {
                var cell = (GameObject)PrefabUtility.InstantiatePrefab(battery, row);
                cell.name = $"Battery_{i + 1:00}";
                cell.transform.localPosition = new Vector3(0f, ShelfTops[shelf], first + i * Spacing);
                cell.transform.localRotation = Quaternion.Euler(0f, i % 2 == 0 ? 0f : 180f, 0f);
                if (i == PerShelf - 1) continue;

                float side = i % 2 == 0 ? PostX : -PostX;
                Box($"Strap_{i + 1:00}", row,
                    new Vector3(side, ShelfTops[shelf] + StrapY, first + (i + 0.5f) * Spacing),
                    new Vector3(0.07f, 0.035f, Spacing + 0.07f), copper);
            }
        }

        foreach (Transform part in rack.GetComponentsInChildren<Transform>())
        {
            GameObjectUtility.SetStaticEditorFlags(part.gameObject, StaticEditorFlags.BatchingStatic);
        }

        GameObject prefab = PrefabUtility.SaveAsPrefabAsset(rack, RackPath);
        Object.DestroyImmediate(rack);
        return prefab;
    }

    static Material Make(string name, Color colour, float metallic, float smoothness)
    {
        var material = new Material(Shader.Find("Universal Render Pipeline/Lit")) { name = name };
        material.SetColor("_BaseColor", colour);
        material.SetFloat("_Metallic", metallic);
        material.SetFloat("_Smoothness", smoothness);
        AssetDatabase.CreateAsset(material, $"Assets/Materials/{name}.mat");
        return material;
    }

    static Transform Group(string name, Transform parent)
    {
        var group = new GameObject(name).transform;
        group.SetParent(parent, false);
        return group;
    }

    // A box to look at only: the rack's one collider does the blocking.
    static GameObject Box(string name, Transform parent, Vector3 position, Vector3 size, Material material) =>
        Shape(PrimitiveType.Cube, name, parent, position, size, material);

    // A flat mark on a battery, too thin to cast a shadow worth drawing.
    static void Detail(string name, Transform parent, Vector3 position, Vector3 size, Material material) =>
        Box(name, parent, position, size, material).GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;

    // Unity's cylinder is 1 across and 2 high.
    static void Round(string name, Transform parent, Vector3 position, float across, float height, Material material) =>
        Shape(PrimitiveType.Cylinder, name, parent, position, new Vector3(across, height / 2f, across), material)
            .GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;

    static GameObject Shape(PrimitiveType type, string name, Transform parent, Vector3 position, Vector3 scale, Material material)
    {
        GameObject shape = GameObject.CreatePrimitive(type);
        shape.name = name;
        Object.DestroyImmediate(shape.GetComponent<Collider>());
        shape.transform.SetParent(parent, false);
        shape.transform.localPosition = position;
        shape.transform.localScale = scale;
        shape.GetComponent<MeshRenderer>().sharedMaterial = material;
        return shape;
    }
}
