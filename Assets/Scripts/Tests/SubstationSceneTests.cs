using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace LastLamp.Tests
{
    /// <summary>Checks how the giant's level is put together, so a moved tower or transformer shows up.</summary>
    public class SubstationSceneTests
    {
        const string ScenePath = "Assets/Scenes/Substation_01.unity";
        // Room each side of its way for its legs, in metres.
        const float LegRoom = 2f;

        Scene scene;
        bool openedHere;
        Giant giant;
        SerializedProperty towers;

        [OneTimeSetUp]
        public void Open()
        {
            scene = SceneManager.GetSceneByPath(ScenePath);
            openedHere = !scene.isLoaded;
            if (openedHere) scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Additive);
            giant = scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<Giant>()).Single();
            towers = new SerializedObject(giant).FindProperty("towers");
        }

        [OneTimeTearDown]
        public void Close()
        {
            if (openedHere) EditorSceneManager.CloseScene(scene, true);
        }

        Object Of(int tower, string field) => towers.GetArrayElementAtIndex(tower).FindPropertyRelative(field).objectReferenceValue;

        [Test]
        public void TheGiantKnowsAllFourTowers()
        {
            Assert.That(towers.arraySize, Is.EqualTo(4));
            for (int i = 0; i < 4; i++)
            {
                var bell = (BellRope)Of(i, "bell");
                var lamp = (LampLever)Of(i, "lamp");
                var spot = (Transform)Of(i, "spot");
                Assert.That(bell, Is.Not.Null);
                Assert.That(lamp, Is.Not.Null);
                Assert.That(spot, Is.Not.Null);
                // All three belong to one tower.
                Assert.That(bell.transform.IsChildOf(spot.parent), Is.True, spot.parent.name);
                Assert.That(lamp.transform.IsChildOf(spot.parent), Is.True, spot.parent.name);
            }
        }

        [Test]
        public void OnlyTowerABurnsItSoFar()
        {
            for (int i = 0; i < 4; i++)
            {
                bool burns = towers.GetArrayElementAtIndex(i).FindPropertyRelative("burns").boolValue;
                Assert.That(burns, Is.EqualTo(((Transform)Of(i, "spot")).parent.name == "Tower_A"));
            }
        }

        [Test]
        public void ItIsSixTimesAWick()
        {
            Assert.That(giant.GetComponentInChildren<Animator>().transform.localScale, Is.EqualTo(Vector3.one * 6f));
        }

        [Test]
        public void ItsWaysKeepClearOfTheTransformers()
        {
            var spots = Enumerable.Range(0, 4).Select(i => ((Transform)Of(i, "spot")).position).ToArray();
            float spine = giant.transform.position.x;
            var ways = spots.Select(spot => (from: new Vector3(spine, 0f, spot.z), to: spot)).ToList();
            ways.Add((new Vector3(spine, 0f, spots.Min(s => s.z)), new Vector3(spine, 0f, spots.Max(s => s.z))));

            var transformers = scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<Transform>())
                .Where(t => t.name.StartsWith("Transformer_")).Select(t => t.GetComponent<Renderer>().bounds).ToArray();
            Assert.That(transformers.Length, Is.EqualTo(5));

            foreach (var (from, to) in ways)
            {
                for (float along = 0f; along <= 1f; along += 0.02f)
                {
                    Vector3 point = Vector3.Lerp(from, to, along);
                    foreach (Bounds box in transformers)
                    {
                        point.y = box.center.y;
                        Assert.That(Mathf.Sqrt(box.SqrDistance(point)), Is.GreaterThan(LegRoom), $"{point} is close to {box.center}");
                    }
                }
            }
        }
    }
}
