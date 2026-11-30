using System.Collections.Generic;
using System.Linq;
using LastLamp;
using UnityEditor;
using UnityEngine;

/// <summary>
/// One-off tool: measures the underside of the Wick's feet on its model and writes it to Wick.prefab, for
/// <see cref="WickAnimator"/> to keep them on the floor with. Safe to run again, as after the model is rebuilt.
/// Delete once checked.
/// </summary>
public static class WickSoleBuilder
{
    const string PrefabPath = "Assets/Prefabs/Wick.prefab";

    // The ways, in the Wick's space, to look for the outermost points of its sole: every mix of down or level, with
    // forward or back and left or right. The claws curve every way, so it takes this many to find all their tips.
    static IEnumerable<Vector3> Ways()
    {
        foreach (float y in new[] { -1f, -0.4f, 0f })
        foreach (float x in new[] { -1f, -0.4f, 0f, 0.4f, 1f })
        foreach (float z in new[] { -1f, -0.4f, 0f, 0.4f, 1f })
        {
            if (x != 0f || y != 0f || z != 0f) yield return new Vector3(x, y, z);
        }
    }

    [MenuItem("Tools/Measure Wick Soles")]
    public static void Run()
    {
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
        var copy = Object.Instantiate(prefab);
        try
        {
            copy.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            var serialized = new SerializedObject(prefab.GetComponent<WickAnimator>());
            foreach (string side in new[] { "Left", "Right" }) Measure(copy, side, serialized.FindProperty(side.ToLower() + "Sole"));
            serialized.FindProperty("ground").intValue = LayerMask.GetMask("Default", "VisionBlocker");
            serialized.ApplyModifiedPropertiesWithoutUndo();
            PrefabUtility.SavePrefabAsset(prefab);
        }
        finally
        {
            Object.DestroyImmediate(copy);
        }
        Debug.Log("Measure Wick Soles: done.");
    }

    // The prefab stands in its T-pose, feet flat.
    static void Measure(GameObject wick, string side, SerializedProperty sole)
    {
        Transform[] all = wick.GetComponentsInChildren<Transform>();
        Transform foot = all.Single(t => t.name == $"mixamorig:{side}Foot");
        Transform toes = all.Single(t => t.name == $"mixamorig:{side}ToeBase");
        var onFoot = new List<Vector3>();
        var onToes = new List<Vector3>();

        foreach (var skin in wick.GetComponentsInChildren<SkinnedMeshRenderer>())
        {
            Mesh mesh = skin.sharedMesh;
            Vector3[] vertices = mesh.vertices;
            BoneWeight[] weights = mesh.boneWeights;
            Matrix4x4[] binds = mesh.bindposes;
            for (int i = 0; i < weights.Length; i++)
            {
                int index = weights[i].boneIndex0;
                Transform bone = skin.bones[index];
                if (bone != foot && !bone.IsChildOf(toes)) continue;

                Vector3 world = bone.TransformPoint(binds[index].MultiplyPoint3x4(vertices[i]));
                (bone == foot ? onFoot : onToes).Add(world);
            }
        }

        float height = foot.position.y - onFoot.Concat(onToes).Min(point => point.y);
        sole.FindPropertyRelative("ankleHeight").floatValue = height;
        Write(sole.FindPropertyRelative("foot"), foot, onFoot);
        Write(sole.FindPropertyRelative("toes"), toes, onToes);
        Debug.Log($"Measure Wick Soles: {side} ankle {height:0.000} m above the sole, from {onFoot.Count} and {onToes.Count} points.");
    }

    static void Write(SerializedProperty property, Transform bone, List<Vector3> points)
    {
        Vector3[] outermost = Ways().Select(way => points.OrderByDescending(point => Vector3.Dot(point, way.normalized)).First())
            .Distinct().ToArray();
        property.arraySize = outermost.Length;
        for (int i = 0; i < outermost.Length; i++)
            property.GetArrayElementAtIndex(i).vector3Value = bone.InverseTransformPoint(outermost[i]);
    }
}
