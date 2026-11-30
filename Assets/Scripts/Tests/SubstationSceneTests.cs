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

        [TestCase("Tower_A", HumanBodyBones.LeftFoot)]
        [TestCase("Tower_C", HumanBodyBones.RightFoot)]
        [TestCase("Tower_B", HumanBodyBones.LeftHand)]
        [TestCase("Tower_D", HumanBodyBones.RightHand)]
        public void EachTowerBurnsItsOwnLimb(string tower, HumanBodyBones limb)
        {
            int i = Enumerable.Range(0, 4).Single(n => ((Transform)Of(n, "spot")).parent.name == tower);
            Assert.That(towers.GetArrayElementAtIndex(i).FindPropertyRelative("limb").intValue, Is.EqualTo((int)limb));
            Assert.That(Of(i, "burnMark"), Is.Not.Null);
        }

        [Test]
        public void TheControlHouseIsLockedWhileItStands()
        {
            var door = (Door)new SerializedObject(giant).FindProperty("controlDoor").objectReferenceValue;
            Assert.That(door, Is.Not.Null);
            Assert.That(door.name, Is.EqualTo("Door_Control"));
            Assert.That(door.IsLocked, Is.True);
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
