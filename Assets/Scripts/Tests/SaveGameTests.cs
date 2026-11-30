using NUnit.Framework;
using UnityEngine;

namespace LastLamp.Tests
{
    public class SaveGameTests
    {
        string realKey;

        [SetUp]
        public void UseAKeyOfItsOwn()
        {
            realKey = SaveGame.Key;
            SaveGame.Key = "LastLamp.Save.Test";
            PlayerPrefs.DeleteKey(SaveGame.Key);
        }

        [TearDown]
        public void LeaveTheRealSaveAlone()
        {
            PlayerPrefs.DeleteKey(SaveGame.Key);
            PlayerPrefs.Save();
            SaveGame.Key = realKey;
        }

        [Test]
        public void NothingSavedReadsAsNoSave() => Assert.That(SaveGame.Read(), Is.Null);

        [Test]
        public void ReadsBackWhatWasWritten()
        {
            SaveGame.Write(new SaveGame
            {
                level = "Warehouse_01", atCheckpoint = true, checkpoint = new Vector3(19.94f, 0.05f, 36.85f), facing = 90f, lives = 2, giantBurns = 96
            });

            SaveGame save = SaveGame.Read();
            Assert.That(save.level, Is.EqualTo("Warehouse_01"));
            Assert.That(save.atCheckpoint, Is.True);
            Assert.That(save.checkpoint, Is.EqualTo(new Vector3(19.94f, 0.05f, 36.85f)));
            Assert.That(save.facing, Is.EqualTo(90f));
            Assert.That(save.lives, Is.EqualTo(2));
            Assert.That(save.giantBurns, Is.EqualTo(96));
        }

        [TestCase("not a save")]
        [TestCase("{}")]
        [TestCase("{\"level\":\"Warehouse_01\",\"lives\":0}")]
        public void ADamagedSaveReadsAsNoSave(string text)
        {
            PlayerPrefs.SetString(SaveGame.Key, text);
            Assert.That(SaveGame.Read(), Is.Null);
        }

        [TestCase(2, 2)]
        [TestCase(9, 3)]
        [TestCase(0, 1)]
        public void RestoringPutsBackTheLivesWithinBounds(int saved, int expected)
        {
            var player = new GameObject("Player");
            var spot = new GameObject("Checkpoint");
            try
            {
                var lives = player.AddComponent<PlayerLives>();
                var checkpoint = spot.AddComponent<Checkpoint>();
                lives.StartLevel(checkpoint);
                Assert.That(lives.ReachedCheckpoint, Is.Null, "A level's first checkpoint isn't reached until stood on.");

                lives.Restore(checkpoint, saved);
                Assert.That(lives.Lives, Is.EqualTo(expected));
                Assert.That(lives.ReachedCheckpoint, Is.EqualTo(checkpoint));
            }
            finally
            {
                Object.DestroyImmediate(player);
                Object.DestroyImmediate(spot);
            }
        }
    }
}
