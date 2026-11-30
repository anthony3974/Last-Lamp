using System.Reflection;
using NUnit.Framework;
using UnityEngine;

namespace LastLamp.Tests
{
    public class CheckpointTests
    {
        [TestCase(0f, 0)]
        [TestCase(20f, 1)]
        public void TheFirstCheckpointIsAnnouncedOnlyWhenTheLevelStartsAwayFromIt(float startsAway, int announcements)
        {
            // Far from whatever scene happens to be open.
            var place = new Vector3(500f, 0f, 500f);
            var player = new GameObject("Player");
            var spot = new GameObject("Checkpoint");
            spot.transform.position = place;
            var lives = player.AddComponent<PlayerLives>();
            var checkpoint = spot.AddComponent<Checkpoint>();
            try
            {
                // Unity doesn't call these outside Play mode.
                Call(lives, "Awake");
                Call(checkpoint, "OnEnable");
                int announced = 0;
                lives.CheckpointReached += reached => announced++;

                player.transform.position = place + Vector3.back * startsAway;
                lives.StartLevel(checkpoint);
                Call(lives, "Update");
                foreach (float away in new[] { 0f, 5f, 0f })
                {
                    player.transform.position = place + Vector3.back * away;
                    Call(lives, "Update");
                }

                Assert.That(announced, Is.EqualTo(announcements));
                Assert.That(lives.ReachedCheckpoint, Is.EqualTo(checkpoint));
            }
            finally
            {
                Call(checkpoint, "OnDisable");
                Object.DestroyImmediate(player);
                Object.DestroyImmediate(spot);
            }
        }

        static void Call(MonoBehaviour target, string method) =>
            target.GetType().GetMethod(method, BindingFlags.Instance | BindingFlags.NonPublic).Invoke(target, null);
    }
}
