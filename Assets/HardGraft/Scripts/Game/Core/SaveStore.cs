using System;
using System.Collections.Generic;
using System.IO;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace HardGraft.Game.Core
{
    /// <summary>
    /// save/SaveStore.ts: three save slots, each with a backup (the previous good save) and a snapshot (one at least ten
    /// minutes old), every write checked first and checksummed, so a damaged save never replaces a good one. The game's
    /// localStorage keys are files in Application.persistentDataPath ("sfuk.save.v3.json", "….sum"…). Exported saves
    /// (.hgsave) read and write the game's envelope, so a save moves between the web game and this one.
    /// </summary>
    public static class SaveStore
    {
        public static readonly int[] SLOTS = { 1, 2, 3 };
        const string SLOT_KEY = "hg.save.slot";
        const double SNAP_EVERY_MS = 10 * 60 * 1000;
        const int MIN_SAVE_BYTES = 400;
        public const string EXPORT_TAG = "hard-graft-save";
        public const int EXPORT_FORMAT = 1;

        static string Base(int slot) => slot == 1 ? "sfuk.save.v3" : "sfuk.save.v3.s" + slot;
        static string MAIN(int s) => Base(s);
        static string BACKUP(int s) => Base(s) + ".backup";
        static string SNAP(int s) => Base(s) + ".snap";
        static string SUM(string key) => key + ".sum";

        /// <summary>Why the last write failed: storage | invalid, or null.</summary>
        public static string lastError;

        // ---------------------------------------------------------------- test saves
        const string ENV = "HG_TEST_SAVES", ENV_AT = "HG_TEST_SAVES_AT";
        /// <summary>How long an armed switch waits for its play session: a Play pressed later is the player's own.</summary>
        const double ARM_SECONDS = 15;

        /// <summary>
        /// Send every save file (slots, sums, backups, snapshots, settings, the first port's file) to a folder of its own
        /// (persistentDataPath/TestSaves/<paramref name="name"/>) instead of the player's, for a test that enters Play
        /// Mode by script. Call it just before EnterPlaymode. It holds across script reloads (a process environment
        /// variable) and switches itself off when that play session ends (or if no play starts within fifteen seconds),
        /// so pressing Play yourself always gets your own save. <paramref name="fresh"/> empties the test folder first.
        /// Throws (and stays off) if the folder can't be made or written: a test must never fall back to the real saves.
        /// </summary>
        public static string UseTestSaves(string name = "test", bool fresh = true)
        {
            if (string.IsNullOrEmpty(name)) name = "test";
            // Only a plain name, and only ever a folder inside TestSaves: never anything that could reach the player's own.
            foreach (var ch in name) if (!(char.IsLetterOrDigit(ch) || ch == '-' || ch == '_')) throw new ArgumentException("Test save folder names are letters, digits, - and _ only: " + name);
            var root = System.IO.Path.GetFullPath(System.IO.Path.Combine(Application.persistentDataPath, "TestSaves"));
            var dir = System.IO.Path.GetFullPath(System.IO.Path.Combine(root, name));
            if (!dir.StartsWith(root + System.IO.Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase)) throw new ArgumentException("Test save folder must be inside TestSaves");
            // No folder, no test: fail loudly rather than fall back to the player's saves.
            if (fresh && Directory.Exists(dir)) Directory.Delete(dir, true);
            Directory.CreateDirectory(dir);
            var probe = System.IO.Path.Combine(dir, ".write-test");
            File.WriteAllText(probe, "ok");
            File.Delete(probe);
            Environment.SetEnvironmentVariable(ENV, dir);
            Environment.SetEnvironmentVariable(ENV_AT, DateTime.UtcNow.Ticks.ToString());
            return dir;
        }

        /// <summary>Back to the player's own saves.</summary>
        public static void UseRealSaves()
        {
            Environment.SetEnvironmentVariable(ENV, null);
            Environment.SetEnvironmentVariable(ENV_AT, null);
        }

        /// <summary>The test folder in use, or null when saves go to the player's own folder.</summary>
        public static string TestFolder => Environment.GetEnvironmentVariable(ENV);

        /// <summary>Where every save file goes now.</summary>
        public static string Dir => TestFolder ?? Application.persistentDataPath;

#if UNITY_EDITOR
        [UnityEditor.InitializeOnLoadMethod]
        static void WatchPlayMode()
        {
            UnityEditor.EditorApplication.playModeStateChanged += s =>
            {
                if (s == UnityEditor.PlayModeStateChange.EnteredEditMode) UseRealSaves();
                // Armed but never used: a Play pressed long after is the player's own.
                if (s == UnityEditor.PlayModeStateChange.ExitingEditMode && TestFolder != null
                    && long.TryParse(Environment.GetEnvironmentVariable(ENV_AT), out var at) && (DateTime.UtcNow - new DateTime(at, DateTimeKind.Utc)).TotalSeconds > ARM_SECONDS)
                    UseRealSaves();
            };
        }
#endif

        // ---------------------------------------------------------------- the key-value store (files)
        static string PathOf(string key) => System.IO.Path.Combine(Dir, key + ".json");
        static string Get(string key) { try { var p = PathOf(key); return File.Exists(p) ? File.ReadAllText(p) : null; } catch { return null; } }
        static void Put(string key, string v) => File.WriteAllText(PathOf(key), v);
        static void Remove(string key) { try { var p = PathOf(key); if (File.Exists(p)) File.Delete(p); } catch { } }

        /// <summary>save/SaveStore.ts checksum: FNV-1a over the text's code units, eight hex digits.</summary>
        public static string checksum(string text)
        {
            unchecked
            {
                uint h = 2166136261;
                foreach (char c in text) h = (h ^ c) * 16777619;
                return h.ToString("x8");
            }
        }

        public static int Slot
        {
            get { int.TryParse(Get(SLOT_KEY), out var n); return Array.IndexOf(SLOTS, n) >= 0 ? n : 1; }
            set { try { Put(SLOT_KEY, value.ToString()); } catch { } }
        }

        // Replace: a list or dictionary read from the save replaces the default, never adds to it (styles.learned grew
        // a "street" each load when the default list was reused).
        static readonly JsonSerializerSettings Json = new JsonSerializerSettings { NullValueHandling = NullValueHandling.Ignore, MissingMemberHandling = MissingMemberHandling.Ignore, ObjectCreationHandling = ObjectCreationHandling.Replace, Error = (s, e) => e.ErrorContext.Handled = true };

        public sealed class LoadResult { public SaveData save; public bool recovered; public string from; }

        /// <summary>Load a slot: its main save, else its backup, else its snapshot; slot 1 also takes the first port's single file.</summary>
        public static LoadResult Load(int slot = 0)
        {
            if (slot == 0) slot = Slot;
            lastLoadUnreadable = false;
            var main = Read(MAIN(slot));
            if (main != null) return new LoadResult { save = main };
            var backup = Read(BACKUP(slot));
            if (backup != null) return new LoadResult { save = backup, recovered = true, from = "backup" };
            var snap = Read(SNAP(slot));
            if (snap != null) return new LoadResult { save = snap, recovered = true, from = "snapshot" };
            if (slot != 1) { NoteUnreadable(slot); return null; }
            try
            {
                var legacy = GameSession.SavePath;
                if (File.Exists(legacy))
                {
                    var o = JObject.Parse(File.ReadAllText(legacy));
                    if (o["character"] == null) o["character"] = JObject.FromObject(GameSession.DefaultCharacter());
                    var s = Parse(o.ToString(Formatting.None));
                    if (s != null) return new LoadResult { save = s };
                }
            }
            catch { }
            NoteUnreadable(slot);
            return null;
        }

        /// <summary>
        /// The slot had files but none could be read (not the same as empty): set when Load returns null for that reason.
        /// The game then mustn't save over them; <see cref="Rescue"/> keeps a copy.
        /// </summary>
        public static bool lastLoadUnreadable;

        static void NoteUnreadable(int slot)
        {
            lastLoadUnreadable = Get(MAIN(slot)) != null || Get(BACKUP(slot)) != null || Get(SNAP(slot)) != null || (slot == 1 && File.Exists(GameSession.SavePath));
        }

        /// <summary>Copy a slot's files (and the first port's file) to RescuedSaves/&lt;time&gt; beside them. Returns the folder.</summary>
        public static string Rescue(int slot = 0)
        {
            if (slot == 0) slot = Slot;
            var dir = System.IO.Path.Combine(Dir, "RescuedSaves", DateTime.Now.ToString("yyyyMMdd-HHmmss"));
            try
            {
                Directory.CreateDirectory(dir);
                foreach (var k in new[] { MAIN(slot), BACKUP(slot), SNAP(slot) })
                    foreach (var key in new[] { k, SUM(k) })
                        if (File.Exists(PathOf(key))) File.Copy(PathOf(key), System.IO.Path.Combine(dir, key + ".json"), true);
                if (slot == 1 && File.Exists(GameSession.SavePath)) File.Copy(GameSession.SavePath, System.IO.Path.Combine(dir, "hardgraft_save.json"), true);
            }
            catch { }
            return dir;
        }

        /// <summary>Write a slot. Refuses, and keeps what's there, if the save doesn't check out.</summary>
        public static bool Write(SaveData save, int slot = 0)
        {
            if (slot == 0) slot = Slot;
            lastError = null;
            save.savedAt = DateTime.UtcNow.ToString("o");
            string text;
            try { text = JsonConvert.SerializeObject(save, Json); }
            catch { lastError = "invalid"; return false; }
            if (text.Length < MIN_SAVE_BYTES || Parse(text) == null) { lastError = "invalid"; return false; }
            try
            {
                Directory.CreateDirectory(Dir);
                var current = Get(MAIN(slot));
                if (current != null && Valid(MAIN(slot), current))
                {
                    Put(BACKUP(slot), current);
                    Put(SUM(BACKUP(slot)), checksum(current));
                    var snapAt = ReadSaved(SNAP(slot));
                    double snapMs = snapAt.HasValue ? (DateTime.UtcNow - snapAt.Value).TotalMilliseconds : double.MaxValue;
                    if (snapMs > SNAP_EVERY_MS)
                    {
                        Put(SNAP(slot), current);
                        Put(SUM(SNAP(slot)), checksum(current));
                    }
                }
                Put(MAIN(slot), text);
                Put(SUM(MAIN(slot)), checksum(text));
                return true;
            }
            catch { lastError = "storage"; return false; }
        }

        public sealed class SlotInfo { public int slot; public string name, area, savedAt; public int level; public bool damaged; }

        /// <summary>Every slot's summary, for the saves screen.</summary>
        public static List<SlotInfo> Slots()
        {
            var o = new List<SlotInfo>();
            foreach (var slot in SLOTS)
            {
                var main = Read(MAIN(slot));
                var any = main ?? Read(BACKUP(slot)) ?? Read(SNAP(slot)) ?? (slot == 1 ? Load(1)?.save : null);
                o.Add(new SlotInfo
                {
                    slot = slot, name = any?.character?.name ?? "", level = any?.level ?? 0, area = any?.area ?? "", savedAt = any?.savedAt,
                    damaged = main == null && any != null && Get(MAIN(slot)) != null,
                });
            }
            return o;
        }

        /// <summary>Empty a slot (main, backup, snapshot). Slot 1 also sets the first port's single file aside.</summary>
        public static void ClearSlot(int slot)
        {
            foreach (var k in new[] { MAIN(slot), BACKUP(slot), SNAP(slot) }) { Remove(k); Remove(SUM(k)); }
            // The first port's single file isn't thrown away: it's set aside (….bak), so a new game in slot 1 doesn't pick it up again.
            if (slot == 1) { try { var old = GameSession.SavePath; if (File.Exists(old)) File.Copy(old, old + ".bak", true); if (File.Exists(old)) File.Delete(old); } catch { } }
        }

        public static void Clear() => ClearSlot(Slot);

        /// <summary>The text of a .hgsave file for a slot, or null if it's empty.</summary>
        public static string ExportSlot(int slot = 0)
        {
            var save = Load(slot == 0 ? Slot : slot)?.save;
            if (save == null) return null;
            var data = JsonConvert.SerializeObject(save, Json);
            return new JObject { ["game"] = EXPORT_TAG, ["format"] = EXPORT_FORMAT, ["exportedAt"] = DateTime.UtcNow.ToString("o"), ["sum"] = checksum(data), ["save"] = data }.ToString(Formatting.None);
        }

        public static bool ImportInto(SaveData save, int slot) => Write(save, slot);

        /// <summary>save/SaveStore.ts parseImport: a .hgsave envelope or a bare save, checked.</summary>
        public static (SaveData save, string why) ParseImport(string text)
        {
            JToken raw;
            try { raw = JToken.Parse(text); } catch { return (null, "That file isn’t a Hard Graft save (it isn’t readable)."); }
            string data = text;
            if (raw is JObject env && env["game"] != null)
            {
                if ((string)env["game"] != EXPORT_TAG) return (null, "That file is from something else, not Hard Graft.");
                if (env["format"]?.Type != JTokenType.Integer || (int)env["format"] > EXPORT_FORMAT) return (null, "That save is from a newer version of the game.");
                if (env["save"]?.Type != JTokenType.String) return (null, "That save file is incomplete.");
                data = (string)env["save"];
                if (env["sum"]?.Type == JTokenType.String && checksum(data) != (string)env["sum"]) return (null, "That save file is damaged (its check doesn’t match).");
            }
            var save = Parse(data);
            if (save == null) return (null, "That file doesn’t hold a fighter the game can load.");
            return (save, null);
        }

        static SaveData Parse(string text)
        {
            try
            {
                var o = JObject.Parse(text);
                if (o["character"] == null || o["character"].Type != JTokenType.Object) return null;
                var s = o.ToObject<SaveData>(JsonSerializer.CreateDefault(Json));
                return GameSession.Sanitise(s);
            }
            catch { return null; }
        }

        static bool Valid(string key, string raw)
        {
            var sum = Get(SUM(key));
            if (sum != null && sum != checksum(raw)) return false;
            return Parse(raw) != null;
        }

        static SaveData Read(string key)
        {
            var raw = Get(key);
            if (raw == null || !Valid(key, raw)) return null;
            return Parse(raw);
        }

        static DateTime? ReadSaved(string key)
        {
            var raw = Get(key);
            if (raw == null) return null;
            try { var t = (string)JObject.Parse(raw)["savedAt"]; return t != null ? DateTime.Parse(t, null, System.Globalization.DateTimeStyles.RoundtripKind).ToUniversalTime() : (DateTime?)null; }
            catch { return null; }
        }
    }
}
