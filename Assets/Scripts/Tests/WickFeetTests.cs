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

        [TestCase(0f)]
        [TestCase(1f)]
        [TestCase(1.8f)]
        [TestCase(2.3f)]
        [TestCase(4.8f)]
        public void TheKneesNeverBendBackwardOrDropToTheFloor(float speed)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Wick.prefab");
            // High above whatever scene happens to be open, so its own height is the floor.
            var wick = Object.Instantiate(prefab, Vector3.up * 1000f, Quaternion.identity);
            try
            {
                var animator = wick.GetComponent<Animator>();
                animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
                animator.Rebind();
                animator.SetFloat("Speed", speed);
                var posing = wick.GetComponent<WickAnimator>();
                // Long enough for two strides of the walk.
                for (int frame = 0; frame < 90; frame++)
                {
                    animator.Update(1f / 30f);
                    posing.PoseOverClip();
                    foreach (var leg in new[]
                    {
                        (HumanBodyBones.LeftUpperLeg, HumanBodyBones.LeftLowerLeg, HumanBodyBones.LeftFoot),
                        (HumanBodyBones.RightUpperLeg, HumanBodyBones.RightLowerLeg, HumanBodyBones.RightFoot),
                    })
                    {
                        Vector3 hip = animator.GetBoneTransform(leg.Item1).position;
                        Vector3 knee = animator.GetBoneTransform(leg.Item2).position;
                        Vector3 ankle = animator.GetBoneTransform(leg.Item3).position;
                        Vector3 bend = knee - hip - Vector3.Project(knee - hip, ankle - hip);
                        Vector3 front = WickAnimator.KneeSide(ankle - hip, wick.transform.rotation, 0f);
                        Assert.That(Vector3.Dot(bend, front.normalized), Is.GreaterThan(-0.005f), $"{leg.Item2}, frame {frame}");
                        Assert.That(knee.y - wick.transform.position.y, Is.GreaterThan(0.3f), $"{leg.Item2}, frame {frame}");
                    }
                }
            }
            finally
            {
                Object.DestroyImmediate(wick);
            }
        }

        [Test]
        public void APoseTheAnimatorHasNotRewrittenIsLeftAsItIs()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Wick.prefab");
            var wick = Object.Instantiate(prefab, Vector3.up * 1000f, Quaternion.identity);
            try
            {
                var animator = wick.GetComponent<Animator>();
                animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
                animator.Rebind();
                animator.SetFloat("Speed", 1.8f);
                animator.Update(0.5f);
                var posing = wick.GetComponent<WickAnimator>();
                posing.PoseOverClip();
                Transform hips = animator.GetBoneTransform(HumanBodyBones.Hips);
                Transform spine = animator.GetBoneTransform(HumanBodyBones.Spine);
                Vector3 place = hips.localPosition;
                Quaternion turn = spine.localRotation;

                // As off screen, where the pose is changed again and again with nothing writing it afresh.
                for (int i = 0; i < 20; i++) posing.PoseOverClip();

                Assert.That(Vector3.Distance(hips.localPosition, place), Is.LessThan(0.0001f));
                Assert.That(Quaternion.Angle(spine.localRotation, turn), Is.LessThan(0.01f));
            }
            finally
            {
                Object.DestroyImmediate(wick);
            }
        }

        [TestCase(-1f)]
        [TestCase(1f)]
        public void AKneePointsToTheFrontOfItsLegHoweverTheLegSwings(float side)
        {
            Vector3 standing = WickAnimator.KneeSide(Vector3.down, Quaternion.identity, side);
            Assert.That(standing.z, Is.GreaterThan(0.9f));
            Assert.That(standing.x * side, Is.GreaterThan(0f), "Out to its own side.");

            // Kicked out behind, the knee faces the ground; raised ahead, the sky.
            Assert.That(WickAnimator.KneeSide(Vector3.back, Quaternion.identity, side).y, Is.LessThan(-0.9f));
            Assert.That(WickAnimator.KneeSide(Vector3.forward, Quaternion.identity, side).y, Is.GreaterThan(0.9f));

            Quaternion turned = Quaternion.Euler(0f, 90f, 0f);
            Assert.That(WickAnimator.KneeSide(Vector3.down, turned, side).x, Is.GreaterThan(0.9f));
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
