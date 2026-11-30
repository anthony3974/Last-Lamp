using System.Linq;
using LastLamp;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// One-off tool: wires the title screen's Continue button in Main. Its On Click loads the saved game, and the title menu
/// is told which button it is, to turn it on once there is a save. Safe to run again. Delete once checked.
/// </summary>
public static class ContinueWirer
{
    const string MainPath = "Assets/Scenes/Main.unity";

    [MenuItem("Tools/Wire Continue")]
    public static void Run()
    {
        if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

        Scene scene = EditorSceneManager.OpenScene(MainPath, OpenSceneMode.Single);
        TitleMenu menu = scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<TitleMenu>(true)).Single();
        Button button = menu.GetComponentsInChildren<Button>(true).Single(candidate => candidate.name == "Continue");

        while (button.onClick.GetPersistentEventCount() > 0) UnityEventTools.RemovePersistentListener(button.onClick, 0);
        UnityEventTools.AddPersistentListener(button.onClick, menu.Continue);
        PrefabUtility.RecordPrefabInstancePropertyModifications(button);

        var fields = new SerializedObject(menu);
        fields.FindProperty("continueButton").objectReferenceValue = button;
        fields.ApplyModifiedPropertiesWithoutUndo();

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Debug.Log("Wire Continue: done.");
    }
}
