using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace LastLamp.Tests
{
    public class WickFeetTests
    {
        [Test]
        public void ThePrefabKnowsWhereItsFeetEndAndWhatTheyStandOn()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Wick.prefab");
            var wick = new SerializedObject(prefab.GetComponent<WickAnimator>());
            foreach (string sole in new[] { "leftSole", "rightSole" })
            {
                Assert.That(wick.FindProperty(sole + ".ankleHeight").floatValue, Is.InRange(0.03f, 0.3f), sole);
                Assert.That(wick.FindProperty(sole + ".foot").arraySize, Is.GreaterThan(0), sole);
                Assert.That(wick.FindProperty(sole + ".toes").arraySize, Is.GreaterThan(0), sole);
            }

            int ground = wick.FindProperty("ground").intValue;
            Assert.That(ground & 1 << LayerMask.NameToLayer("Default"), Is.Not.Zero);
            Assert.That(ground & LayerMask.GetMask("Enemy", "Player"), Is.Zero, "It would stand on itself or on him.");
        }

        [TestCase(-0.3f, -0.3f)]
        [TestCase(0.5f, 0f)]
        public void ClawsUnderTheFloorAreTurnedUpNoFurtherThanLevel(float floor, float tipHeight)
        {
            var toe = new GameObject("Toe").transform;
            try
            {
                // A claw a metre long, pointing forward and steeply down.
                var tip = new Vector3(0f, -0.8f, 0.6f);
                WickAnimator.Level(toe, new[] { tip }, floor);

                Vector3 after = toe.TransformPoint(tip);
                Assert.That(after.y, Is.EqualTo(tipHeight).Within(0.001f));
                Assert.That(after.magnitude, Is.EqualTo(1f).Within(0.001f));
                Assert.That(after.z, Is.GreaterThan(0f));
            }
            finally
            {
                Object.DestroyImmediate(toe.gameObject);
            }
        }

        [Test]
        public void ClawsAboveTheFloorAreLeftAlone()
        {
            var toe = new GameObject("Toe").transform;
            try
            {
                WickAnimator.Level(toe, new[] { new Vector3(0f, -0.2f, 0.5f) }, -1f);
                Assert.That(toe.rotation, Is.EqualTo(Quaternion.identity));
            }
            finally
            {
                Object.DestroyImmediate(toe.gameObject);
            }
        }
    }
}
