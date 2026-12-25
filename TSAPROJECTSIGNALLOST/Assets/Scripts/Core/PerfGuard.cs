using UnityEngine;

namespace SignalLost
{
    /// <summary>
    /// Keeps weak laptops smooth: during play it watches the frame rate, and if it stays under ~45 FPS it
    /// steps graphics quality (and particle density) down one level, or straight to Low under ~28 FPS. It never
    /// overrides a quality the player picked by hand in Settings.
    /// </summary>
    public class PerfGuard : MonoBehaviour
    {
        private const float WarmUp = 2f, Window = 4f, SlowFrame = 1f / 45f, VerySlowFrame = 1f / 28f;
        private float warm, time;
        private int frames;

#if UNITY_EDITOR || SL_PLAYTEST_BOT
        private static bool Bot { get { return PlaytestBot.IsActive; } }
#else
        private static bool Bot { get { return false; } }
#endif

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Boot()
        {
            if (FindObjectOfType<PerfGuard>() != null) return;
            GameObject go = new GameObject("[PerfGuard]");
            DontDestroyOnLoad(go);
            go.AddComponent<PerfGuard>();
        }

        private void Update()
        {
            GameManager gm = GameManager.I;
            SettingsData s = GameSettings.S;
            // Cap each frame so one loading hitch cannot fail a window, while a PC that is always this slow still does.
            float dt = Mathf.Min(Time.unscaledDeltaTime, 0.25f);
            bool capped = !s.vsync && s.fpsCap > 0 && s.fpsCap < 50;
            bool watching = !Bot && !capped && Application.isFocused && s.autoQuality && s.quality > 0
                && gm != null && gm.IsReady && gm.State == GameState.Playing && !gm.IsPaused
                && (UIManager.I == null || !UIManager.I.BlocksEvents);
            if (!watching) { warm = 0f; time = 0f; frames = 0; return; }
            if ((warm += dt) < WarmUp) return;
            time += dt;
            frames++;
            if (time < Window) return;
            float avg = time / frames;
            time = 0f;
            frames = 0;
            if (avg <= SlowFrame || SettingsManager.I == null) return;
            warm = 0f;
            int q = avg > VerySlowFrame ? 0 : s.quality - 1;
            SettingsManager.I.Change(d => { d.quality = q; d.particleDensity = Mathf.Min(d.particleDensity, q); });
            string name = q == 0 ? "LOW" : "MEDIUM";
            Debug.Log("[PerfGuard] avg " + (avg * 1000f).ToString("0.0") + " ms -> quality " + name);
            if (HUD.I != null) HUD.I.Toast("Graphics set to " + name + " for smoother play", Palette.Cyan);
        }
    }
}
