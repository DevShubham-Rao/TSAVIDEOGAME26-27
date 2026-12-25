using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using UnityEngine;

namespace SignalLost
{
    /// <summary>
    /// The Day Log: one record per finished day, written once at dawn (when tonight's purchases lock in), so an
    /// undone purchase never shows up. Records are keyed by run and day: replaying a day replaces its record.
    /// </summary>
    public static class DayLog
    {
        public static List<DayRecord> Records = new List<DayRecord>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() { Records = new List<DayRecord>(); }

        /// <summary>The day being played right now, as it would be written at dawn. Null when its start is unknown (a day carried over from an old save).</summary>
        public static DayRecord Today()
        {
            GameManager gm = GameManager.I;
            DayManager d = DayManager.I;
            SkillTree t = SkillTree.I;
            if (gm == null || d == null || t == null || d.DayStartData < 0d) return null;
            DayReport rep = d.Report;
            DayRecord r = new DayRecord
            {
                // Whole Data, cut the way the HUD cuts it, so every row adds up on screen.
                run = gm.Rebroadcasts + 1, day = d.Day, start = Math.Floor(d.DayStartData), end = Math.Floor(gm.Data), spent = t.TonightSpent,
                cores = rep.coresEarned, prismCores = rep.prismCores, echoes = t.TonightEchoes,
                signal = Mathf.RoundToInt((float)GameStats.SignalStrength * 100f),
                popped = rep.staticPopped, sorted = rep.bitsSorted, crunches = rep.crunches, bestCombo = rep.bestCombo,
            };
            r.earned = r.end - r.start + r.spent;
            r.unlocks.AddRange(rep.unlocks);

            int bestTier = 0;
            double bestDay = 0d;
            int bestCombo = 0;
            foreach (DayRecord o in Records)
            {
                if (o.run != r.run || o.day >= r.day) continue;
                bestTier = Mathf.Max(bestTier, o.tier);
                bestDay = Math.Max(bestDay, o.earned);
                bestCombo = Mathf.Max(bestCombo, o.bestCombo);
            }
            r.tier = bestTier;
            bool antenna = false;
            foreach (string id in t.Tonight)
            {
                UpgradeDef u = Balance.I.Upgrade(id);
                if (u == null) continue;
                r.bought.Add(t.DisplayName(u));
                r.tier = Mathf.Max(r.tier, u.tier);
                antenna |= id.StartsWith("antenna_");
            }
            if (antenna) r.milestones.Add("Signal " + r.signal + "%"); // once a night: two Antennas share the final number
            if (r.tier > bestTier && r.tier > 1) r.milestones.Add("Reached Tier " + r.tier);
            if (r.day > 1 && r.earned > bestDay && bestDay > 0d) r.milestones.Add("Best day so far");
            if (r.day > 1 && r.bestCombo > bestCombo && bestCombo > 0 && r.bestCombo >= 25) r.milestones.Add("Best combo: " + r.bestCombo);
            return r;
        }

        /// <summary>Every day so far, oldest first. Today counts too, until it is written down at dawn.</summary>
        public static List<DayRecord> All()
        {
            List<DayRecord> all = new List<DayRecord>(Records);
            DayRecord today = Today();
            if (today != null)
            {
                all.RemoveAll(x => x.run == today.run && x.day == today.day);
                all.Add(today);
            }
            return all;
        }

        /// <summary>Writes today's record. Called from one place: DayManager.StartNextDay.</summary>
        public static void Commit()
        {
            DayRecord r = Today();
            if (r == null) return;
            int i = Records.FindIndex(x => x.run == r.run && x.day == r.day);
            if (i >= 0) Records[i] = r;
            else Records.Add(r);
        }

        /// <summary>Adds a line to the newest record (endings happen after the day is written).</summary>
        public static void NoteLast(string milestone, int echoes)
        {
            if (Records.Count == 0) return;
            Records[Records.Count - 1].milestones.Add(milestone);
            Records[Records.Count - 1].echoes += echoes;
        }

        // ---------------- report ----------------

        public const string FileName = "signal-lost-day-log.csv";

        public static string Csv()
        {
            StringBuilder sb = new StringBuilder("run,day,start_data,earned,spent,net,end_data,signal_percent,tier,cores,echoes,prism_cores,popped,sorted,crunches,best_combo,bought,unlocks,milestones\n");
            foreach (DayRecord r in All())
            {
                sb.Append(r.run).Append(',').Append(r.day);
                foreach (double v in new[] { r.start, r.earned, r.spent, r.Net(), r.end }) sb.Append(',').Append(v.ToString("0", CultureInfo.InvariantCulture));
                foreach (int v in new[] { r.signal, r.tier, r.cores, r.echoes, r.prismCores, r.popped, r.sorted, r.crunches, r.bestCombo }) sb.Append(',').Append(v);
                foreach (List<string> l in new[] { r.bought, r.unlocks, r.milestones }) sb.Append(",\"").Append(string.Join("; ", l).Replace("\"", "'")).Append('"');
                sb.Append('\n');
            }
            return sb.ToString();
        }

#if UNITY_WEBGL && !UNITY_EDITOR
        [System.Runtime.InteropServices.DllImport("__Internal")]
        private static extern void SLDownloadText(string fileName, string text);
#endif

        /// <summary>Saves the report as a spreadsheet file (a browser download on the web). Returns the line to show the player.</summary>
        public static string Export()
        {
            string csv = Csv();
#if UNITY_WEBGL && !UNITY_EDITOR
            SLDownloadText(FileName, csv);
            return "Downloaded " + FileName;
#else
            if (string.IsNullOrEmpty(SaveManager.DirectoryOverride)) GUIUtility.systemCopyBuffer = csv; // a test run leaves the clipboard alone
            try
            {
                string path = Path.Combine(string.IsNullOrEmpty(SaveManager.DirectoryOverride) ? Application.persistentDataPath : SaveManager.DirectoryOverride, FileName);
                File.WriteAllText(path, csv);
                return "Copied, and saved to " + path;
            }
            catch (Exception e)
            {
                Debug.LogWarning("[DayLog] Could not write the report: " + e.Message);
                return "Copied. Paste it into a spreadsheet.";
            }
#endif
        }
    }
}
