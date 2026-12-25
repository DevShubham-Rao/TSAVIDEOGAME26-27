using System.Collections;
using System.IO;
using System.Reflection;
using UnityEngine;

namespace SignalLost
{
    /// <summary>
    /// Dev tool: run the player with  -slShots "C:/some/dir"  to get a muted tour of every screen as PNGs,
    /// plus frame times per quality level. Add  -slLaptop  to tour with Laptop controls, or  -slPerf  to skip
    /// the tour and log what each part of a busy scene costs.
    /// Uses a throwaway save folder, so the real save and settings are never touched.
    /// </summary>
    public class ShotTour : MonoBehaviour
    {
        private static string dir;
        private static bool laptop;
        private static bool muteOnly;
        private static bool perf;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Boot()
        {
            string[] args = System.Environment.GetCommandLineArgs();
            for (int i = 0; i < args.Length; i++)
            {
                if (args[i] == "-slShots" && i + 1 < args.Length) dir = args[i + 1];
                if (args[i] == "-slLaptop") laptop = true;
                if (args[i] == "-slMute") muteOnly = true;
                if (args[i] == "-slPerf") perf = true;
            }
            if (muteOnly && string.IsNullOrEmpty(dir))
            {
                // Bot balance runs: just keep the game silent.
                AudioListener.volume = 0f;
                AudioListener.pause = true;
                GameObject m = new GameObject("[Mute]");
                DontDestroyOnLoad(m);
                m.AddComponent<ShotTour>().enabled = true;
                return;
            }
            if (string.IsNullOrEmpty(dir)) return;
            AudioListener.volume = 0f;
            AudioListener.pause = true;
            Directory.CreateDirectory(dir);
            string save = Path.Combine(dir, "_save");
            if (Directory.Exists(save)) Directory.Delete(save, true);
            Directory.CreateDirectory(save);
            SaveManager.DirectoryOverride = save;
            GameObject go = new GameObject("[ShotTour]");
            DontDestroyOnLoad(go);
            go.AddComponent<ShotTour>();
        }

        private void LateUpdate()
        {
            AudioListener.volume = 0f;
            AudioListener.pause = true;
        }

        private IEnumerator Start()
        {
            if (string.IsNullOrEmpty(dir)) yield break;
            Application.runInBackground = true;
            while (GameManager.I == null || !GameManager.I.IsReady) yield return null;
            if (laptop) SettingsManager.I.Change(s => s.controls = "laptop");
            if (perf) { yield return Ablate(); Application.Quit(); yield break; }
            yield return Wait(2.5f);
            yield return Shot("01_menu");
            GameManager.I.StartGameplay();
            yield return Wait(3f);
            yield return Shot("02_intro");
            yield return Wait(4f);
            yield return Shot("03_intro_b");
            if (CutscenePlayer.I != null && CutscenePlayer.I.IsPlaying) CutscenePlayer.I.Skip();
            yield return Wait(5f);
            yield return Shot("04_tutorial");
            if (TutorialDirector.I != null) TutorialDirector.I.Skip();
            GameManager.I.Refund(5e3);
            BuffSystem.I.Add("all_data", 2, 60f);
            BuffSystem.I.Add("drone_speed", 1.5, 60f);
            BuffSystem.I.Add("combo_window", 1, 60f);
            yield return Wait(6f);
            yield return Shot("05_play");
            yield return Measure();
            SettingsScreen.I.Open();
            yield return Wait(1f);
            yield return Shot("06_settings");
            MethodInfo tab = typeof(SettingsScreen).GetMethod("SelectTab", BindingFlags.Instance | BindingFlags.NonPublic);
            if (tab != null)
            {
                tab.Invoke(SettingsScreen.I, new object[] { 2, false });
                yield return Wait(0.6f);
                yield return Shot("06b_settings_gameplay");
            }
            SettingsScreen.I.Close();
            yield return Wait(0.6f);
            PauseMenu.I.Open();
            yield return Wait(1f);
            yield return Shot("06c_pause");
            GameSettings.S.highContrast = true;
            UIContrast.ApplyAll();
            yield return Wait(0.3f);
            yield return Shot("06d_pause_high_contrast");
            PauseMenu.I.Close();
            GameSettings.S.highContrast = false;
            UIContrast.ApplyAll();
            yield return Wait(0.6f);
            DayManager.I.DebugEndDay();
            yield return Wait(3f);
            yield return Shot("07_report");
            EndOfDayScreen.I.GoTo(EndOfDayScreen.Step.Mail);
            yield return Wait(2f);
            if (MailUI.I != null) MailUI.I.Open();
            yield return Wait(3f);
            yield return Shot("08_mail");
            if (MailUI.I != null && MailUI.I.IsOpen) MailUI.I.Close();
            EndOfDayScreen.I.GoTo(EndOfDayScreen.Step.Tree);
            yield return Wait(2f);
            yield return Shot("08b_static_pick"); // opens by itself
            EndOfDayScreen.I.transform.Find("PickCards/Card0").GetComponent<UnityEngine.UI.Button>().onClick.Invoke();
            yield return Wait(1f);
            GameManager.I.Refund(5e6);
            GameManager.I.AddCores(40);
            int bought = 0;
            for (int pass = 0; pass < 4; pass++)
                foreach (UpgradeDef u in SkillTree.I.Nodes(false))
                    if (bought < 22 && SkillTree.I.CanBuy(u) && SkillTree.I.TryBuy(u, bought % 2)) bought++;
            EndOfDayScreen.I.GoTo(EndOfDayScreen.Step.Tree);
            yield return Wait(2f);
            TreeView tv = FindObjectOfType<TreeView>();
            if (tv != null) { tv.Refresh(); tv.FitView(); }
            yield return Wait(1f);
            yield return Shot("09_tree");
            Transform pickNode = EndOfDayScreen.I.transform.Find("TreeStep/Viewport/Content/Nodes/station_b/Fill");
            pickNode.GetComponent<UnityEngine.UI.Button>().onClick.Invoke();
            yield return Wait(1.5f);
            yield return Shot("09b_swap_cards");
            EndOfDayScreen.I.GetComponentInChildren<PickCards>(true).Close();
            if (tv != null)
            {
                tv.ZoomBy(1.8f);
                yield return Wait(1f);
                yield return Shot("10_tree_zoom");
            }
            // Final-goal bar: build the Antenna spine up to IX.
            GameManager.I.AddCores(60);
            for (int a = 1; a <= 9; a++)
            {
                UpgradeDef ant = Balance.I.Upgrade("antenna_" + a);
                if (ant != null && !SkillTree.I.Owns(ant.id)) SkillTree.I.TryBuy(ant);
            }
            EndOfDayScreen.I.GoTo(EndOfDayScreen.Step.Tree);
            yield return Wait(2f);
            tv = FindObjectOfType<TreeView>();
            if (tv != null) tv.FocusGoal();
            yield return Wait(1f);
            yield return Shot("11_goal_bar");
            GameSettings.S.highContrast = true;
            UIContrast.ApplyAll();
            yield return Wait(0.3f);
            yield return Shot("12_tree_high_contrast");
            GameSettings.S.highContrast = false;
            UIContrast.ApplyAll();
            Debug.Log("[ShotTour] done");
            Application.Quit();
        }

        /// <summary>One busy scene, one thing switched off at a time. Ratios matter, not the absolute numbers.</summary>
        private IEnumerator Ablate()
        {
            GameManager.I.StartGameplay();
            yield return Wait(1f);
            if (CutscenePlayer.I != null && CutscenePlayer.I.IsPlaying) CutscenePlayer.I.Skip();
            yield return Wait(4f);
            if (TutorialDirector.I != null) TutorialDirector.I.Skip();
            yield return Wait(3f);
            Camera cam = GameManager.I.Cam;
            UnityEngine.Rendering.Universal.UniversalAdditionalCameraData extra = cam.GetComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>();
            Canvas[] canvases = System.Array.FindAll(FindObjectsOfType<Canvas>(), c => c.enabled && c.isRootCanvas);
            Debug.Log("[ShotTour] perf started at quality " + GameSettings.S.quality);
            yield return Sample("HIGH", 2);
            yield return Shot("perf_high");
            yield return Sample("MEDIUM", 1);
            yield return Sample("LOW", 0);
            yield return Shot("perf_low");
            CameraClearFlags flags = cam.clearFlags;
            cam.clearFlags = CameraClearFlags.SolidColor;
            yield return Sample("LOW no sky", 0);
            cam.clearFlags = flags;
            bool post = extra != null && extra.renderPostProcessing;
            if (extra != null) extra.renderPostProcessing = false;
            yield return Sample("LOW no post", 0);
            if (extra != null) extra.renderPostProcessing = post;
            SettingsManager.I.Change(s => s.bloom = false);
            yield return Sample("LOW no bloom", 0);
            SettingsManager.I.Change(s => s.bloom = true);
            foreach (Canvas c in canvases) c.enabled = false;
            yield return Sample("LOW no UI", 0);
            foreach (Canvas c in canvases) c.enabled = true;
            int mask = cam.cullingMask;
            cam.cullingMask = 0;
            yield return Sample("LOW no 3D objects", 0);
            cam.cullingMask = mask;
            yield return Sample("LOW again", 0);
            Debug.Log("[ShotTour] done");
        }

        private IEnumerator Sample(string name, int quality)
        {
            SettingsManager.I.Change(s => { s.quality = quality; s.autoQuality = false; s.vsync = false; s.fpsCap = -1; });
            int missing = 24 - BlobSpawner.I.FieldCount();
            for (int i = 0; i < missing; i++) BlobSpawner.I.SpawnRandom(false);
            yield return Wait(0.7f);
            float t = 0f, worst = 0f;
            int n = 0;
            while (t < 2.5f) { float d = Time.unscaledDeltaTime; t += d; worst = Mathf.Max(worst, d); n++; yield return null; }
            Debug.Log("[ShotTour] perf " + name + ": " + (t / n * 1000f).ToString("0.00") + " ms/frame, worst " + (worst * 1000f).ToString("0.0") + ", blobs " + BlobSpawner.I.FieldCount());
        }

        /// <summary>Average frame time with VSync off at each quality level (relative numbers only).</summary>
        private IEnumerator Measure()
        {
            SettingsData keep = GameSettings.S.Clone();
            foreach (int q in new[] { 2, 1, 0 })
            {
                SettingsManager.I.Change(s => { s.quality = q; s.vsync = false; s.fpsCap = -1; });
                yield return Wait(1f);
                float t = 0f;
                int n = 0;
                while (t < 3f) { t += Time.unscaledDeltaTime; n++; yield return null; }
                Debug.Log("[ShotTour] perf quality " + q + ": " + (t / n * 1000f).ToString("0.00") + " ms/frame");
            }
            SettingsManager.I.Change(s => { s.quality = keep.quality; s.vsync = keep.vsync; s.fpsCap = keep.fpsCap; s.autoQuality = keep.autoQuality; });
        }

        private static IEnumerator Wait(float s) { yield return new WaitForSecondsRealtime(s); }

        private static IEnumerator Shot(string name)
        {
            yield return new WaitForEndOfFrame();
            ScreenCapture.CaptureScreenshot(Path.Combine(dir, name + ".png"));
            yield return null;
            Debug.Log("[ShotTour] " + name);
        }
    }
}
