using System.Linq;
using LastLamp;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// One-off tool: puts the giant in Substation_01's yard, a Wick 6 times life size, and links it to the four towers.
/// Only tower A's lamp burns it for now. It changes the scene in place. Delete once checked.
/// </summary>
public static class GiantBuilder
{
    const string ScenePath = "Assets/Scenes/Substation_01.unity";
    const float Size = 6f;

    [MenuItem("Tools/Add Giant")]
    public static void Run()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        Scene scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        if (Object.FindFirstObjectByType<Giant>() != null)
        {
            Debug.LogError("Add Giant: the giant is already in, so this has already been run.");
            return;
        }

        Transform substation = scene.GetRootGameObjects().First(root => root.name == "Substation").transform;
        Transform[] holders = new[] { "Tower_A", "Tower_C", "Tower_B", "Tower_D" }.Select(name => substation.Find(name)).ToArray();
        Transform[] spots = holders.Select(tower => tower.Find("Giant Spot")).ToArray();
        float south = spots[0].position.z, north = spots[2].position.z;

        var root = new GameObject("Giant") { layer = 0 };
        // The middle of the yard at the north towers' row: far from the door he comes in by.
        root.transform.SetPositionAndRotation(new Vector3(0f, 0f, north), Quaternion.Euler(0f, 180f, 0f));

        var wickPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Wick.prefab");
        var wick = (GameObject)PrefabUtility.InstantiatePrefab(wickPrefab, root.transform);
        wick.transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
        wick.transform.localScale = Vector3.one * Size;
        PrefabUtility.RecordPrefabInstancePropertyModifications(wick.transform);
        Renderer alert = wick.GetComponentsInChildren<Renderer>(true)
            .First(r => r.sharedMaterials.Any(m => m != null && m.name == "Monster_Alert"));

        var giant = root.AddComponent<Giant>();
        var voice = root.GetComponent<AudioSource>();
        voice.playOnAwake = false;
        voice.spatialBlend = 1f;
        voice.rolloffMode = AudioRolloffMode.Linear;
        voice.minDistance = 8f;
        voice.maxDistance = 80f;

        // Where it wanders: on the spurs, short of the spots, so passing by doesn't put its foot under a lamp.
        Transform patrol = new GameObject("Giant Patrol").transform;
        Vector3[] route =
        {
            new Vector3(-5f, 0f, south), new Vector3(5f, 0f, north), new Vector3(5f, 0f, south), new Vector3(-5f, 0f, north),
        };

        var serialized = new SerializedObject(giant);
        serialized.FindProperty("wick").objectReferenceValue = wick.GetComponent<Animator>();
        serialized.FindProperty("alertLight").objectReferenceValue = alert;
        serialized.FindProperty("heardSound").objectReferenceValue = Clip("Monster_Suspicious");
        serialized.FindProperty("grabSound").objectReferenceValue = Clip("Monster_Spotted");
        serialized.FindProperty("burnSound").objectReferenceValue = Clip("Monster_Spotted");
        serialized.FindProperty("roofs").intValue = 1 << LayerMask.NameToLayer("VisionBlocker");

        SerializedProperty points = serialized.FindProperty("patrol");
        points.arraySize = route.Length;
        for (int i = 0; i < route.Length; i++)
        {
            var point = new GameObject($"Point_{i + 1:00}").transform;
            point.SetParent(patrol, false);
            point.position = route[i];
            points.GetArrayElementAtIndex(i).objectReferenceValue = point;
        }

        SerializedProperty towers = serialized.FindProperty("towers");
        towers.arraySize = holders.Length;
        for (int i = 0; i < holders.Length; i++)
        {
            SerializedProperty tower = towers.GetArrayElementAtIndex(i);
            bool first = holders[i].name == "Tower_A";
            tower.FindPropertyRelative("bell").objectReferenceValue = holders[i].GetComponentInChildren<BellRope>(true);
            tower.FindPropertyRelative("lamp").objectReferenceValue = holders[i].GetComponentInChildren<LampLever>(true);
            tower.FindPropertyRelative("spot").objectReferenceValue = spots[i];
            tower.FindPropertyRelative("burns").boolValue = first;
            tower.FindPropertyRelative("limb").intValue = (int)HumanBodyBones.LeftFoot;
            tower.FindPropertyRelative("burnMark").objectReferenceValue = first ? BurnMark(root.transform, "Burn_Left_Foot") : null;
        }
        serialized.ApplyModifiedPropertiesWithoutUndo();

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Debug.Log("Add Giant: finished.");
    }

    static AudioClip Clip(string name) => AssetDatabase.LoadAssetAtPath<AudioClip>($"Assets/Audio/{name}.wav");

    // An ember glow that sits on a burned limb.
    static GameObject BurnMark(Transform parent, string name)
    {
        var mark = new GameObject(name);
        mark.transform.SetParent(parent, false);
        var light = mark.AddComponent<Light>();
        light.type = LightType.Point;
        light.color = new Color(1f, 0.35f, 0.08f);
        light.range = 7f;
        light.intensity = 40f;
        mark.SetActive(false);
        return mark;
    }
}
