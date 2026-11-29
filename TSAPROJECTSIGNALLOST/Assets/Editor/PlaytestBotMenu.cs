using System.IO;
using UnityEditor;
using UnityEngine;

namespace SignalLost.EditorTools
{
    /// <summary>
    /// Tools > Auto-Balance menu for the automated playtest bot (see PlaytestBot). The bot only runs when
    /// started from here; pressing Play normally never starts it. Audio is muted while it plays and every
    /// global (audio, time scale, frame capture) is restored when play mode ends.
    /// </summary>
    [InitializeOnLoad]
    public static class PlaytestBotMenu
    {
        static PlaytestBotMenu()
        {
            EditorApplication.playModeStateChanged += OnPlayModeChanged;
        }

        private static string ResultsDir
        {
            get { return Path.Combine(Path.GetDirectoryName(Application.dataPath), "PlaytestResults"); }
        }

        [MenuItem("Tools/Auto-Balance/Run Playtest Bot", false, 1)]
        private static void RunOne()
        {
            Launch("styles=casual;runs=1;speed=2;turbo=0");
        }

        [MenuItem("Tools/Auto-Balance/Run Playtest Bot (Pick Style)/Rush", false, 2)]
        private static void RunRush() { Launch("styles=rush;runs=1;speed=2;turbo=0"); }

        [MenuItem("Tools/Auto-Balance/Run Playtest Bot (Pick Style)/Economy", false, 3)]
        private static void RunEconomy() { Launch("styles=economy;runs=1;speed=2;turbo=0"); }

        [MenuItem("Tools/Auto-Balance/Run Playtest Bot (Pick Style)/Combo", false, 4)]
        private static void RunCombo() { Launch("styles=combo;runs=1;speed=2;turbo=0"); }

        [MenuItem("Tools/Auto-Balance/Run Playtest Bot (Pick Style)/Casual", false, 5)]
        private static void RunCasual() { Launch("styles=casual;runs=1;speed=2;turbo=0"); }

        [MenuItem("Tools/Auto-Balance/Run Balance Batch (All Styles, Turbo)", false, 20)]
        private static void RunBatch()
        {
            Launch("styles=rush,economy,combo,casual;runs=2;speed=2;turbo=1;quit=1");
        }

        [MenuItem("Tools/Auto-Balance/Stop Playtest Bot", false, 40)]
        private static void Stop()
        {
            SessionState.EraseString(PlaytestBot.SessionKey);
            if (EditorApplication.isPlaying) EditorApplication.isPlaying = false;
            PlaytestBot.RestoreGlobals();
        }

        [MenuItem("Tools/Auto-Balance/Open Results Folder", false, 41)]
        private static void OpenResults()
        {
            Directory.CreateDirectory(ResultsDir);
            EditorUtility.RevealInFinder(ResultsDir);
        }

        [MenuItem("Tools/Auto-Balance/Clear Results", false, 42)]
        private static void ClearResults()
        {
            foreach (string f in new[] { "runs.jsonl", "days.csv", "summary.txt" })
            {
                string p = Path.Combine(ResultsDir, f);
                if (File.Exists(p)) File.Delete(p);
            }
            Debug.Log("[PlaytestBot] results cleared: " + ResultsDir);
        }

        private static void Launch(string config)
        {
            if (EditorApplication.isPlaying)
            {
                Debug.LogWarning("[PlaytestBot] Stop play mode first.");
                return;
            }
            SessionState.SetString(PlaytestBot.SessionKey, config + ";out=" + ResultsDir);
            EditorApplication.isPlaying = true;
        }

        private static void OnPlayModeChanged(PlayModeStateChange change)
        {
            if (change == PlayModeStateChange.EnteredEditMode)
            {
                // A batch never leaks into the next normal Play press, and the editor gets its audio back.
                SessionState.EraseString(PlaytestBot.SessionKey);
                PlaytestBot.RestoreGlobals();
            }
        }
    }
}
