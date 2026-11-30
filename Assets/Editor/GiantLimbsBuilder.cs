using System.Linq;
using LastLamp;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// One-off tool: gives all four of Substation_01's lamps a limb of the giant to burn (the front two its feet, the back two
/// its arms), with an ember for each, gives it its crawl, and locks the control house's door until it is down. The back
/// lamps are aimed lower and wider, so their beams take in a crawling giant's whole arm. It changes the scene in place.
/// Safe to run again. Delete once checked.
/// </summary>
public static class GiantLimbsBuilder
{
    const string ScenePath = "Assets/Scenes/Substation_01.unity";
    // A back lamp's aim: this far out from it towards the giant's spot, and this high.
    const float AimOut = 4.45f, AimHeight = 1.8f, BeamAngle = 60f, InnerAngle = 40f;
    // Its safe zone on the ground starts this far out from the lamp, and is this long.
    const float ZoneStart = 1.95f, ZoneLength = 8f;

    [MenuItem("Tools/Add Giant Limbs")]
    public static void Run()
    {
        if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        Scene scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        GameObject[] roots = scene.GetRootGameObjects();
        Giant giant = roots.SelectMany(root => root.GetComponentsInChildren<Giant>()).Single();
        Door door = roots.SelectMany(root => root.GetComponentsInChildren<Door>()).Single(d => d.name == "Door_Control");

        if (giant.GetComponent<GiantCrawl>() == null) giant.gameObject.AddComponent<GiantCrawl>();

        var locked = new SerializedObject(door);
        locked.FindProperty("locked").boolValue = true;
        locked.ApplyModifiedPropertiesWithoutUndo();

        var serialized = new SerializedObject(giant);
        serialized.FindProperty("controlDoor").objectReferenceValue = door;
        SerializedProperty towers = serialized.FindProperty("towers");
        // The first ember, on the left foot, is the one the others are copied from.
        GameObject ember = giant.transform.Find("Burn_Left_Foot").gameObject;
        for (int i = 0; i < towers.arraySize; i++)
        {
            SerializedProperty tower = towers.GetArrayElementAtIndex(i);
            var spot = (Transform)tower.FindPropertyRelative("spot").objectReferenceValue;
            var (limb, name) = Limb(spot.parent.name);
            if (limb == HumanBodyBones.LeftHand || limb == HumanBodyBones.RightHand) AimLamp(spot.parent.Find("Lamp"), spot);
            Transform mark = giant.transform.Find(name);
            if (mark == null)
            {
                mark = Object.Instantiate(ember, giant.transform).transform;
                mark.name = name;
            }
            tower.FindPropertyRelative("limb").intValue = (int)limb;
            tower.FindPropertyRelative("burnMark").objectReferenceValue = mark.gameObject;
        }
        serialized.ApplyModifiedPropertiesWithoutUndo();

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Debug.Log("Add Giant Limbs: done.");
    }

    static void AimLamp(Transform lamp, Transform spot)
    {
        Vector3 outward = spot.position - lamp.position;
        outward.y = 0f;
        outward.Normalize();
        Vector3 aim = lamp.position + outward * AimOut;
        aim.y = AimHeight;
        Quaternion facing = Quaternion.LookRotation(aim - lamp.position);

        lamp.Find("Housing").rotation = facing;
        Transform beam = lamp.Find("Beam");
        beam.Find("Lens").SetPositionAndRotation(lamp.position + facing * Vector3.forward * 0.19f, facing);
        Transform light = beam.Find("Spot Light");
        light.SetPositionAndRotation(lamp.position + facing * Vector3.forward * 0.25f, facing);
        var spotLight = light.GetComponent<Light>();
        spotLight.spotAngle = BeamAngle;
        spotLight.innerSpotAngle = InnerAngle;

        Transform zone = beam.Find("Safe Zone");
        Vector3 start = lamp.position + outward * ZoneStart;
        zone.position = new Vector3(start.x, zone.position.y, start.z);
        var pool = new SerializedObject(zone.GetComponent<LampZone>());
        pool.FindProperty("length").floatValue = ZoneLength;
        pool.ApplyModifiedPropertiesWithoutUndo();
    }

    // West towers take the left limbs, east ones the right.
    static (HumanBodyBones, string) Limb(string tower)
    {
        switch (tower)
        {
            case "Tower_A": return (HumanBodyBones.LeftFoot, "Burn_Left_Foot");
            case "Tower_C": return (HumanBodyBones.RightFoot, "Burn_Right_Foot");
            case "Tower_B": return (HumanBodyBones.LeftHand, "Burn_Left_Arm");
            case "Tower_D": return (HumanBodyBones.RightHand, "Burn_Right_Arm");
            default: throw new System.ArgumentException($"There is no tower called {tower}.");
        }
    }
}
