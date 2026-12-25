using System;
using System.IO;
using UnityEngine;

namespace SignalLost
{
    /// <summary>
    /// Autosaves to persistentDataPath/save.json every 30 s, on purchases, mail replies, pause and quit.
    /// Writes to a temp file first, then swaps it in, so a crash never corrupts the save.
    /// </summary>
    public class SaveManager : MonoBehaviour
    {
        public const int CurrentVersion = 7;

        public static SaveManager I { get; private set; }

        public SaveData Loaded { get; private set; }
        public bool WasNewGame { get; private set; }
        public bool Ready { get; set; }

        private float timer;
        private bool saveQueued;
        private bool suppressSaving;

        /// <summary>Optional folder override (automated tests), otherwise Application.persistentDataPath.</summary>
        public static string DirectoryOverride;

        private static string SavePath
        {
            get { return Path.Combine(string.IsNullOrEmpty(DirectoryOverride) ? Application.persistentDataPath : DirectoryOverride, "save.json"); }
        }
        private static string TempPath { get { return SavePath + ".tmp"; } }
        private static string BackupPath { get { return SavePath + ".bak"; } }

        private void Awake()
        {
            I = this;
        }

        public SaveData LoadOrCreate()
        {
            WasNewGame = true;
            Loaded = new SaveData();
            // A damaged save falls back to the copy from the save before it.
            foreach (string path in new[] { SavePath, BackupPath })
            {
                try
                {
                    if (!File.Exists(path)) continue;
                    SaveData s = JsonUtil.Parse<SaveData>(File.ReadAllText(path));
                    if (s == null) continue;
                    if (s.version < CurrentVersion)
                    {
                        // Keep the original next to the save before anything overwrites it.
                        string keep = SavePath.Replace("save.json", "save.v" + s.version + ".json");
                        if (!File.Exists(keep)) File.Copy(path, keep);
                    }
                    Loaded = Migrate(s);
                    WasNewGame = false;
                    return Loaded;
                }
                catch (Exception e)
                {
                    Debug.LogWarning("[Save] Could not read " + Path.GetFileName(path) + ": " + e.Message);
                }
            }
            return Loaded;
        }

        /// <summary>
        /// Save layout v7 adds Prism Cores, fusions, the Day Log. A v6 run carries on where it
        /// was. Older runs used upgrades that no longer exist, so they restart at Day 1 but keep Echoes, endings,
        /// Rebroadcasts and Deep Signal upgrades.
        /// </summary>
        public static SaveData Migrate(SaveData s)
        {
            if (s.version < 6)
            {
                Debug.Log("[Save] v" + s.version + " save: new run, permanent progress kept.");
                SaveData old = s;
                s = new SaveData { echoes = old.echoes, rebroadcasts = old.rebroadcasts, endingsSeen = old.endingsSeen, deep = old.deep, tutorial = old.tutorial, settings = old.settings };
                bool any = s.echoes > 0 || (s.deep != null && s.deep.Count > 0);
                s.day = new DaySave { introSeen = true, phase = any ? "deep" : "shift" };
            }
            else if (s.version == 6)
            {
                // Tonight's purchases were made at the old prices: lock them, or Undo would refund the new ones.
                if (s.tonight != null) s.tonight.Clear();
                // Money moved at old prices tonight, so this one day cannot be logged correctly. The log starts tomorrow.
                if (s.day != null && s.day.phase == "night") s.day.dayStartData = -1d;
            }
            s.version = CurrentVersion;
            if (s.picks == null) s.picks = new System.Collections.Generic.Dictionary<string, int>();
            if (s.fused == null) s.fused = new System.Collections.Generic.List<string>();
            if (s.history == null) s.history = new System.Collections.Generic.List<DayRecord>();
            s.history.RemoveAll(r => r == null);
            foreach (DayRecord r in s.history)
            {
                if (r.bought == null) r.bought = new System.Collections.Generic.List<string>();
                if (r.unlocks == null) r.unlocks = new System.Collections.Generic.List<string>();
                if (r.milestones == null) r.milestones = new System.Collections.Generic.List<string>();
            }
            if (s.tutorial == null) s.tutorial = new TutorialSave();
            if (s.upgrades == null) s.upgrades = new System.Collections.Generic.Dictionary<string, int>();
            if (s.deep == null) s.deep = new System.Collections.Generic.Dictionary<string, int>();
            if (s.tonight == null) s.tonight = new System.Collections.Generic.List<string>();
            if (s.day == null) s.day = new DaySave();
            if (s.day.modifiers == null) s.day.modifiers = new System.Collections.Generic.Dictionary<string, double>();
            if (s.day.storedBits == null) s.day.storedBits = new System.Collections.Generic.List<int>();
            if (s.day.lastReport == null) s.day.lastReport = new DayReport();
            if (s.day.lastReport.unlocks == null) s.day.lastReport.unlocks = new System.Collections.Generic.List<string>();
            if (s.endingsSeen == null) s.endingsSeen = new System.Collections.Generic.List<string>();
            if (s.trust == null) s.trust = new System.Collections.Generic.Dictionary<string, int>();
            if (s.buffs == null) s.buffs = new System.Collections.Generic.List<BuffSave>();
            if (s.flags == null) s.flags = new System.Collections.Generic.Dictionary<string, double>();
            if (s.statsTracking == null) s.statsTracking = new StatsTracking();
            if (s.mail == null) s.mail = new MailSave();
            if (s.mail.inbox == null) s.mail.inbox = new System.Collections.Generic.List<InboxSave>();
            if (s.mail.read == null) s.mail.read = new System.Collections.Generic.List<string>();
            if (s.mail.unread == null) s.mail.unread = new System.Collections.Generic.List<string>();
            if (s.mail.flavorSeen == null) s.mail.flavorSeen = new System.Collections.Generic.List<string>();
            if (s.mail.pending == null) s.mail.pending = new System.Collections.Generic.List<FollowupSave>();
            return s;
        }

        public SaveData Collect()
        {
            SaveData s = new SaveData();
            s.version = CurrentVersion;
            s.timestamp = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
            if (GameManager.I != null) GameManager.I.WriteSave(s);
            if (SkillTree.I != null) SkillTree.I.WriteSave(s);
            if (DayManager.I != null) DayManager.I.WriteSave(s);
            if (BuffSystem.I != null) BuffSystem.I.WriteSave(s);
            if (MailDirector.I != null) MailDirector.I.WriteSave(s);
            if (EventDirector.I != null) EventDirector.I.WriteSave(s);
            if (TutorialDirector.I != null) TutorialDirector.I.WriteSave(s);
            return s;
        }

        /// <summary>Queues a save for the end of this frame (cheap to call from many places).</summary>
        public void RequestSave()
        {
            saveQueued = true;
        }

#if UNITY_WEBGL && !UNITY_EDITOR
        [System.Runtime.InteropServices.DllImport("__Internal")]
        private static extern void JS_FileSystem_Sync(); // built into Unity
#endif

        /// <summary>Browsers hold written files in memory only, and lose them on refresh, until told to store them.</summary>
        public static void KeepFiles()
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            JS_FileSystem_Sync();
#endif
        }

        public void SaveNow()
        {
            if (!Ready || suppressSaving) return;
            saveQueued = false;
            timer = 0f;
            try
            {
                string json = JsonUtil.Write(Collect());
                File.WriteAllText(TempPath, json);
                if (File.Exists(SavePath))
                {
                    try
                    {
                        File.Replace(TempPath, SavePath, BackupPath);
                    }
                    catch (Exception)
                    {
                        // Some platforms do not support File.Replace; fall back to copy + move.
                        File.Copy(SavePath, BackupPath, true);
                        File.Delete(SavePath);
                        File.Move(TempPath, SavePath);
                    }
                }
                else
                {
                    File.Move(TempPath, SavePath);
                }
            }
            catch (Exception e)
            {
                Debug.LogWarning("[Save] Save failed: " + e.Message);
            }
            KeepFiles();
        }

        /// <summary>Deletes every save file. The caller reloads the scene afterwards.</summary>
        public void DeleteSave()
        {
            suppressSaving = true;
            try
            {
                if (File.Exists(SavePath)) File.Delete(SavePath);
                if (File.Exists(BackupPath)) File.Delete(BackupPath);
                if (File.Exists(TempPath)) File.Delete(TempPath);
            }
            catch (Exception e)
            {
                Debug.LogWarning("[Save] Could not delete save: " + e.Message);
            }
            KeepFiles();
        }

        /// <summary>Writes an explicit SaveData (used by Rebroadcast), then blocks further saves until reload.</summary>
        public void WriteAndLock(SaveData s)
        {
            try
            {
                s.version = CurrentVersion;
                s.timestamp = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
                File.WriteAllText(TempPath, JsonUtil.Write(s));
                if (File.Exists(SavePath)) File.Delete(SavePath);
                File.Move(TempPath, SavePath);
            }
            catch (Exception e)
            {
                Debug.LogWarning("[Save] Rebroadcast save failed: " + e.Message);
            }
            KeepFiles();
            suppressSaving = true;
        }

        private void Update()
        {
            if (!Ready) return;
            timer += Time.unscaledDeltaTime;
            float interval = Balance.B != null ? Balance.B.autosaveSeconds : 30f;
            if (timer >= interval) saveQueued = true;
        }

        private void LateUpdate()
        {
            if (saveQueued) SaveNow();
        }

        private void OnApplicationPause(bool paused)
        {
            if (paused) SaveNow();
        }

#if UNITY_WEBGL
        // A closed browser tab never sends OnApplicationQuit, so save whenever the player looks away.
        private void OnApplicationFocus(bool focused)
        {
            if (!focused) SaveNow();
        }
#endif

        private void OnApplicationQuit()
        {
            SaveNow();
        }
    }
}
