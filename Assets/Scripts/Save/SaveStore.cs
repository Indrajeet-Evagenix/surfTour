using System;
using System.Collections.Generic;
using SurfTour.Core;

namespace SurfTour.Save
{
    /// <summary>Atomic write with backup, and the main → tmp → bak → defaults read chain (design 13.3).</summary>
    public sealed class SaveStore
    {
        public const string Main = "save.json";
        public const string Bak = "save.json.bak";
        public const string Tmp = "save.json.tmp";

        readonly ISaveStorage storage;
        bool mainValid;

        public SaveStore(ISaveStorage storage) { this.storage = storage; }

        public bool MainValid => mainValid;

        /// <summary>Loads the first candidate that parses. needsRewrite is true when main was not the winner.</summary>
        public SaveData Load(out bool needsRewrite)
        {
            needsRewrite = false;
            mainValid = false;
            bool anyExists = false;
            string[] order = { Main, Tmp, Bak };
            for (int i = 0; i < order.Length; i++)
            {
                string name = order[i];
                bool exists;
                try { exists = storage.Exists(name); }
                catch (Exception e) { GameLog.Warn("Save check failed for " + name + ": " + e.Message); continue; }
                if (!exists) continue;
                anyExists = true;
                try
                {
                    string json = storage.ReadAllText(name);
                    var data = SaveSerializer.Deserialize(json, out List<string> issues);
                    if (issues.Count > 0) GameLog.Warn("Save sanitized: " + string.Join(", ", issues));
                    if (i == 0) mainValid = true;
                    else { needsRewrite = true; GameLog.Warn("Save recovered from " + name); }
                    return data;
                }
                catch (Exception e)
                {
                    GameLog.Warn("Save file " + name + " unreadable: " + e.Message);
                }
            }
            if (!anyExists) GameLog.Info("No save; using defaults");
            else needsRewrite = true;
            return SaveData.CreateDefault();
        }

        /// <summary>Atomic write. Returns false on IO failure (data stays in memory).</summary>
        public bool Write(SaveData data)
        {
            try
            {
                string json = SaveSerializer.Serialize(data);
                storage.WriteAllText(Tmp, json);
                bool mainExists = storage.Exists(Main);
                if (mainExists && mainValid) storage.Copy(Main, Bak, true);
                if (mainExists) storage.Delete(Main);
                storage.Move(Tmp, Main);
                mainValid = true;
                return true;
            }
            catch (Exception e)
            {
                GameLog.SaveFailure("Save write failed: " + e.Message);
                return false;
            }
        }
    }
}
