using System;
using UnityEngine;

namespace LastLamp
{
    /// <summary>
    /// The one saved game: the level, where in it the player was, and their lives. <see cref="LevelLoader"/> writes it
    /// as each level begins, at each checkpoint touched, after each catch and as a limb of the giant burns, and Continue on
    /// the title screen reads it.
    /// Beyond those it keeps only the giant's burns, so a loaded level starts over: monsters, doors and bells are as they
    /// first were.
    /// It lives in Player Prefs, which are written to disk at once, so it outlasts a crash.
    /// </summary>
    [Serializable]
    internal class SaveGame
    {
        /// <summary>The Player Prefs entry. Tests point it elsewhere, to leave the real save alone.</summary>
        internal static string Key = "LastLamp.Save";

        /// <summary>The level's scene name. In a joined world, the area that holds the checkpoint.</summary>
        public string level;
        /// <summary>False when the player hasn't been on a checkpoint in this level yet, so it begins from its start.</summary>
        public bool atCheckpoint;
        /// <summary>Where the checkpoint is, which is how it is found again.</summary>
        public Vector3 checkpoint;
        /// <summary>Which way the player was looking there, in degrees around Y.</summary>
        public float facing;
        public int lives;
        /// <summary>The giant's burned limbs (<see cref="Giant.BurnMask"/>), 0 in a level without it.</summary>
        public int giantBurns;

        internal static void Write(SaveGame save)
        {
            PlayerPrefs.SetString(Key, JsonUtility.ToJson(save));
            PlayerPrefs.Save();
        }

        /// <returns>The saved game, or null if there is none or it can't be read.</returns>
        internal static SaveGame Read()
        {
            string text = PlayerPrefs.GetString(Key, "");
            if (text.Length == 0) return null;

            SaveGame save;
            try
            {
                save = JsonUtility.FromJson<SaveGame>(text);
            }
            catch (ArgumentException)
            {
                return null;
            }
            return save != null && !string.IsNullOrEmpty(save.level) && save.lives > 0 ? save : null;
        }
    }
}
