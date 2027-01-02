using System;
using System.IO;
using UnityEngine;

namespace Kaalvan.App
{
    /// <summary>One saved moment of a mission.</summary>
    [Serializable]
    public sealed class SaveData
    {
        public int version = SaveGame.Version;
        public int mission = -1; // a GameMode; -1 when no mission is open
        public int step, fields, cartridges;
        /// <summary>The number of the told mission, when mission is GameMode.Story.</summary>
        public int told = -1;
        /// <summary>A told mission may go on in another place (SPEC-29).</summary>
        public int part;
        public float fear;
        public bool headman, woman;
        public float x, z, yaw;
        public string when = "";
        // free roaming, apart from the missions
        public bool roamed, shotgun;
        public int annas, rifleRounds, shells, rawMeat, meat, bread;
        public float food = 70f, water = 70f;
        /// <summary>Missions that were played to the end, by their number in MISSION_DESIGN.md.</summary>
        public int[] finished = Array.Empty<int>();
    }

    /// <summary>Keeps the save file. It is written beside the old one first, so a dead battery never leaves half a file.</summary>
    public static class SaveGame
    {
        public const int Version = 1;

        /// <summary>Tests use another folder.</summary>
        public static string Folder { get; set; }

        private static string File1 => Path.Combine(Folder ?? Application.persistentDataPath, "save.json");
        private static SaveData _now;

        public static SaveData Now => _now ??= Read();
        public static bool CanContinue => Now.mission == (int)GameMode.Village || Now.mission == (int)GameMode.Hunt || Now.mission == (int)GameMode.Story && Tales.Of(Now.told, Now.part) != null;

        private static SaveData Read()
        {
            foreach (string path in new[] { File1, File1 + ".old" })
            {
                try
                {
                    if (!File.Exists(path)) continue;
                    SaveData data = JsonUtility.FromJson<SaveData>(File.ReadAllText(path));
                    if (data != null && data.version == Version) return data;
                }
                catch (Exception e)
                {
                    Debug.LogWarning("The save file could not be read: " + e.Message);
                }
            }
            return new SaveData();
        }

        public static void Write()
        {
            try
            {
                Now.when = DateTime.Now.ToString("d MMM, HH:mm");
                string fresh = File1 + ".new";
                File.WriteAllText(fresh, JsonUtility.ToJson(Now));
                if (File.Exists(File1)) File.Replace(fresh, File1, File1 + ".old");
                else File.Move(fresh, File1);
            }
            catch (Exception e)
            {
                Debug.LogWarning("The game could not be saved: " + e.Message);
            }
        }

        /// <summary>Ends the open mission. Finished missions stay finished.</summary>
        public static void Close(int finished)
        {
            Now.mission = -1;
            Now.step = Now.part = 0;
            if (Array.IndexOf(Now.finished, finished) < 0)
            {
                var more = new int[Now.finished.Length + 1];
                Now.finished.CopyTo(more, 0);
                more[more.Length - 1] = finished;
                Now.finished = more;
            }
            Write();
        }

        /// <summary>Reads the file again, for tests.</summary>
        public static void Forget() => _now = null;
    }

    /// <summary>The fourteen missions of the story, in order.</summary>
    public static class Missions
    {
        public readonly struct Mission
        {
            public readonly int Number;
            public readonly string Title;
            public readonly GameMode Mode; // Menu when it is not built yet
            public Mission(int number, string title, GameMode mode = GameMode.Menu) { Number = number; Title = title; Mode = mode; }
        }

        public static readonly Mission[] All =
        {
            new Mission(0, "A Promise", GameMode.Story), new Mission(1, "Four Marches", GameMode.Story), new Mission(2, "The Road by Moonlight", GameMode.Story), new Mission(3, "Closed Doors", GameMode.Village),
            new Mission(4, "Meat and Trust", GameMode.Story), new Mission(5, "What the Ravine Says", GameMode.Story), new Mission(6, "The Woman Who Lost Her Voice", GameMode.Story), new Mission(7, "Three Days", GameMode.Story),
            new Mission(8, "Twenty Men", GameMode.Story), new Mission(9, "The Wrong Tracks", GameMode.Story), new Mission(10, "Blue Beads", GameMode.Story), new Mission(11, "The Beat", GameMode.Hunt),
            new Mission(12, "Torches", GameMode.Story), new Mission(13, "The Voice", GameMode.Story)
        };

        public static Mission Of(GameMode mode) => mode == GameMode.Story ? All[SaveGame.Now.told] : Array.Find(All, m => m.Mode == mode);
    }
}
