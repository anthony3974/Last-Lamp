using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

namespace LastLamp.Tests
{
    public class GiantBrainTests
    {
        const float WalkNoise = 6f;
        const float SprintNoise = 14f;

        GiantBrain brain;

        [SetUp]
        public void SetUp() => brain = new GiantBrain();

        void Pass(float seconds)
        {
            for (float t = 0f; t < seconds; t += 0.05f) brain.Tick(0.05f);
        }

        [Test]
        public void ItStartsOnPatrol() => Assert.That(brain.Mode, Is.EqualTo(GiantMode.Patrol));

        [Test]
        public void ASoundFartherThanItCarriesIsNotHeard()
        {
            Assert.That(brain.HearSound(WalkNoise + 0.1f, WalkNoise), Is.False);
            Assert.That(brain.Mode, Is.EqualTo(GiantMode.Patrol));
        }

        [Test]
        public void ASoundNearbyIsGoneTo()
        {
            Assert.That(brain.HearSound(5.5f, WalkNoise), Is.True);
            Assert.That(brain.Mode, Is.EqualTo(GiantMode.Investigate));
        }

        [Test]
        public void ASoundVeryCloseStartsAGrab()
        {
            brain.HearSound(GiantBrain.CatchRange, WalkNoise);
            Assert.That(brain.Mode, Is.EqualTo(GiantMode.Attack));
            Assert.That(brain.State, Is.EqualTo(EnemyState.Attack));
        }

        [Test]
        public void TheGrabLandsOnceAfterItsWindUp()
        {
            brain.HearSound(2f, WalkNoise);
            Assert.That(brain.Tick(GiantBrain.WindupSeconds - 0.1f), Is.False);
            Assert.That(brain.Tick(0.2f), Is.True);
            Assert.That(brain.Tick(0.2f), Is.False);
            Assert.That(brain.Mode, Is.EqualTo(GiantMode.Search));
        }

        [Test]
        public void ABellIsAnsweredThenSearchedForEightSeconds()
        {
            Assert.That(brain.HearBell(2), Is.True);
            Assert.That(brain.Mode, Is.EqualTo(GiantMode.Answer));

            brain.Arrive();
            Assert.That(brain.Mode, Is.EqualTo(GiantMode.Search));
            Assert.That(brain.Bell, Is.EqualTo(2));

            Pass(GiantBrain.BellSearchSeconds - 0.2f);
            Assert.That(brain.Mode, Is.EqualTo(GiantMode.Search));
            Pass(0.4f);
            Assert.That(brain.Mode, Is.EqualTo(GiantMode.Patrol));
            Assert.That(brain.Bell, Is.EqualTo(-1));
        }

        [Test]
        public void AnotherBellCallsItAway()
        {
            brain.HearBell(0);
            brain.Arrive();
            brain.HearBell(3);
            Assert.That(brain.Mode, Is.EqualTo(GiantMode.Answer));
            Assert.That(brain.Bell, Is.EqualTo(3));
        }

        [Test]
        public void AFootstepALittleWayOffDoesNotTurnItFromABell()
        {
            brain.HearBell(1);
            Assert.That(brain.HearSound(10f, SprintNoise), Is.False);
            Assert.That(brain.Mode, Is.EqualTo(GiantMode.Answer));
        }

        [Test]
        public void AFootstepVeryCloseStillStopsItOnTheWayToABell()
        {
            brain.HearBell(1);
            brain.HearSound(3f, WalkNoise);
            Assert.That(brain.Mode, Is.EqualTo(GiantMode.Attack));
        }

        [Test]
        public void WhileBurnedItHearsNothing()
        {
            brain.Burn();
            Assert.That(brain.HearBell(0), Is.False);
            Assert.That(brain.HearSound(1f, SprintNoise), Is.False);
            Pass(GiantBrain.BurnedSeconds + 0.1f);
            Assert.That(brain.Mode, Is.EqualTo(GiantMode.Patrol));
        }

        [Test]
        public void ResetPutsItBackOnPatrol()
        {
            brain.HearBell(1);
            brain.Reset();
            Assert.That(brain.Mode, Is.EqualTo(GiantMode.Patrol));
            Assert.That(brain.Bell, Is.EqualTo(-1));
        }

        [Test]
        public void ALampBurnsOnlyWhenLitWithItsFootThere()
        {
            Assert.That(GiantBrain.Burns(true, 0f), Is.True);
            Assert.That(GiantBrain.Burns(false, 0f), Is.False);
            Assert.That(GiantBrain.Burns(true, GiantBrain.SpotRadius + 0.1f), Is.False);
        }
    }

    public class GiantPathsTests
    {
        static readonly GiantPaths Paths = new GiantPaths(0f, new[]
        {
            new Vector3(-9f, 0f, 36f), new Vector3(9f, 0f, 36f), new Vector3(-9f, 0f, 52f), new Vector3(9f, 0f, 52f),
        });

        static List<Vector3> Route(Vector3 from, Vector3 to)
        {
            var corners = new List<Vector3>();
            Paths.Route(from, to, corners);
            return corners;
        }

        [Test]
        public void AcrossTheYardItGoesByTheSpine()
        {
            Assert.That(Route(new Vector3(-9f, 0f, 36f), new Vector3(9f, 0f, 52f)), Is.EqualTo(new[]
            {
                new Vector3(0f, 0f, 36f), new Vector3(0f, 0f, 52f), new Vector3(9f, 0f, 52f),
            }));
        }

        [Test]
        public void AlongOneSpurItGoesStraight()
        {
            Assert.That(Route(new Vector3(-9f, 0f, 36f), new Vector3(9f, 0f, 36f)), Is.EqualTo(new[] { new Vector3(9f, 0f, 36f) }));
        }

        [Test]
        public void ASoundOffTheWaysIsGoneToAtTheNearestPointOnThem()
        {
            Assert.That(Paths.Nearest(new Vector3(-12f, 0f, 38f)), Is.EqualTo(new Vector3(-9f, 0f, 36f)));
            Assert.That(Paths.Nearest(new Vector3(2f, 0f, 44f)), Is.EqualTo(new Vector3(0f, 0f, 44f)));
            Assert.That(Paths.Nearest(new Vector3(1f, 0f, 70f)), Is.EqualTo(new Vector3(1f, 0f, 52f)));
        }
    }
}
