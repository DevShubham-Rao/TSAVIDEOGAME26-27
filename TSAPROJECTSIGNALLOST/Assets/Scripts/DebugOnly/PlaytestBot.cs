#if UNITY_EDITOR || SL_PLAYTEST_BOT
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace SignalLost
{
    /// <summary>
    /// Automated playtest bot for balance work. Editor only (menu Tools > Auto-Balance), or a player build
    /// compiled with SL_PLAYTEST_BOT and launched with -slPlaytest. Never present in normal builds.
    ///
    /// It plays full runs like a person would: reaction delays of 150 to 400 ms (style dependent), limited
    /// hand speed, aim error (some clicks miss), a sweep threshold, weighted skill-tree picks that mix
    /// greedy, style-focused and exploratory choices, and mail replies chosen by the style's priorities.
    /// While it runs, all audio is muted (AudioListener paused, volume 0) and saves go to a private folder,
    /// so your own save and your other apps are untouched. Results are written as runs.jsonl, days.csv
    /// and summary.txt in the results folder.
    /// </summary>
    public class PlaytestBot : MonoBehaviour
    {
        // ---------------- configuration ----------------

        public class Config
        {
            public List<string> styles = new List<string> { "casual" };
            public int runsPerStyle = 1;
            public float speed = 1f;
            public bool turbo;
            public int seed = 1234;
            public string outDir;
            public int maxDays = 45;
            public bool quitWhenDone;

            public static Config Parse(string s)
            {
                Config c = new Config();
                if (string.IsNullOrEmpty(s)) return c;
                foreach (string part in s.Split(';'))
                {
                    int eq = part.IndexOf('=');
                    if (eq <= 0) continue;
                    string k = part.Substring(0, eq).Trim();
                    string v = part.Substring(eq + 1).Trim();
                    switch (k)
                    {
                        case "styles": c.styles = v.Split(',').Select(x => x.Trim()).Where(x => x.Length > 0).ToList(); break;
                        case "runs": int.TryParse(v, out c.runsPerStyle); break;
                        case "speed": float.TryParse(v, NumberStyles.Float, CultureInfo.InvariantCulture, out c.speed); break;
                        case "turbo": c.turbo = v == "1" || v == "true"; break;
                        case "seed": int.TryParse(v, out c.seed); break;
                        case "out": c.outDir = v; break;
                        case "maxdays": int.TryParse(v, out c.maxDays); break;
                        case "quit": c.quitWhenDone = v == "1" || v == "true"; break;
                    }
                }
                if (c.styles.Count == 0) c.styles.Add("casual");
                c.runsPerStyle = Mathf.Max(1, c.runsPerStyle);
                return c;
            }
        }

        /// <summary>How a simulated player behaves.</summary>
        public class Style
        {
            public string name;
            public float reactMin = 0.15f, reactMax = 0.4f;   // seconds before acting on a decision
            public float clickGap = 0.11f;                     // seconds between repeat clicks on a tough Static
            public float handSpeed = 11f;                      // cursor travel, metres per second
            public float aimSigma = 0.12f;                     // aim error (metres, gaussian)
            public int sweepAt = 6;                            // loose bits before going to sweep
            public float comboFocus;                           // 0..1: keeps pop streaks alive before sweeping
            public float lookAwayPerSec;                       // chance per second to stop for 1-3 s
            public float eventSkill = 0.75f;                   // chance to solve a puzzle event
            public float greedy = 0.6f;                        // chance to take the best-scored node
            public float explore = 0.15f;                      // chance to take a random affordable node
            public float stopShopping;                         // chance to stop buying after each purchase
            public bool savesForAntenna;                       // holds Data for the next Antenna when close
            public Dictionary<string, float> weights = new Dictionary<string, float>();
            public float defaultWeight = 1f;
            public Dictionary<string, float> mail = new Dictionary<string, float>();

            public float Weight(string id)
            {
                string key = BaseId(id);
                return weights.TryGetValue(key, out float w) ? w : defaultWeight;
            }
        }

        public static Style MakeStyle(string name)
        {
            Style s = new Style { name = name };
            switch (name)
            {
                case "rush":
                    s.reactMin = 0.15f; s.reactMax = 0.3f; s.aimSigma = 0.17f; s.sweepAt = 6; s.eventSkill = 0.8f;
                    s.greedy = 0.7f; s.explore = 0.1f; s.savesForAntenna = true;
                    s.weights = W("antenna", 12, "data_value", 3, "crunch_bonus", 3, "overtime", 3, "tank_size", 1.5f, "pop_power", 1.3f, "drone_bay", 1.5f);
                    s.defaultWeight = 0.5f;
                    s.mail = W("data_mult", 3, "shift_seconds", 1, "data_days", 2, "golden_mult", 0.5f, "spawn_mult", 1);
                    break;
                case "economy":
                    s.reactMin = 0.2f; s.reactMax = 0.35f; s.aimSigma = 0.18f; s.sweepAt = 8; s.eventSkill = 0.75f;
                    s.greedy = 0.65f; s.explore = 0.12f;
                    s.weights = W("crunch_bonus", 4, "compressor_size", 2.5f, "crunch_speed", 1.5f, "drone_bay", 4, "drone_speed", 2.5f,
                        "drone_tank", 2.5f, "auto_feed", 3, "overclock", 2.5f, "jackpot_crunch", 2.5f, "data_value", 3, "overtime", 3,
                        "static_density", 2.5f, "antenna", 3.5f, "night_storage", 2, "golden_chance", 1.5f);
                    s.defaultWeight = 0.7f;
                    s.mail = W("data_mult", 2, "shift_seconds", 2, "data_days", 3, "golden_mult", 1, "spawn_mult", 1.5f, "extra_drones", 2);
                    break;
                case "combo":
                    s.reactMin = 0.15f; s.reactMax = 0.25f; s.clickGap = 0.09f; s.aimSigma = 0.17f; s.sweepAt = 9; s.comboFocus = 0.85f;
                    s.eventSkill = 0.8f; s.greedy = 0.65f; s.explore = 0.12f;
                    s.weights = W("combo_window", 5, "max_combo", 5, "pop_power", 3, "crit_pop", 2.5f, "pop_area", 3, "chain_spark", 3,
                        "shockwave_pop", 2.5f, "auto_pop_tower", 1.5f, "antenna", 3.5f, "overtime", 2, "tank_size", 1.5f, "static_density", 2);
                    s.defaultWeight = 0.6f;
                    s.mail = W("combo_window", 3, "data_mult", 1.5f, "spawn_mult", 2, "shift_seconds", 1, "no_events", 0.5f);
                    break;
                default: // casual / average player
                    s.name = "casual";
                    s.reactMin = 0.25f; s.reactMax = 0.55f; s.clickGap = 0.16f; s.handSpeed = 7f; s.aimSigma = 0.25f; s.sweepAt = 5;
                    s.lookAwayPerSec = 0.03f; s.eventSkill = 0.55f; s.greedy = 0.35f; s.explore = 0.4f; s.stopShopping = 0.08f;
                    s.weights = W("antenna", 2.5f);
                    s.defaultWeight = 1f;
                    s.mail = W("data_mult", 1, "golden_mult", 1, "shift_seconds", 1);
                    break;
            }
            return s;
        }

        private static Dictionary<string, float> W(params object[] kv)
        {
            Dictionary<string, float> d = new Dictionary<string, float>();
            for (int i = 0; i + 1 < kv.Length; i += 2) d[(string)kv[i]] = System.Convert.ToSingle(kv[i + 1], CultureInfo.InvariantCulture);
            return d;
        }

        public static string BaseId(string id)
        {
            int u = id.LastIndexOf('_');
            if (u > 0 && int.TryParse(id.Substring(u + 1), out _)) return id.Substring(0, u);
            return id;
        }

        // ---------------- boot ----------------

        public static PlaytestBot Instance { get; private set; }
        public static bool IsActive { get { return Instance != null; } }

        /// <summary>Editor menu sets this (via SessionState) before entering play mode.</summary>
        public const string SessionKey = "SignalLost.PlaytestBot.Config";

        private static Config cfg;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Boot()
        {
            string conf = null;
#if UNITY_EDITOR
            conf = UnityEditor.SessionState.GetString(SessionKey, "");
#endif
            string[] args = System.Environment.GetCommandLineArgs();
            for (int i = 0; i < args.Length; i++)
            {
                if (args[i] == "-slPlaytest") conf = (i + 1 < args.Length && !args[i + 1].StartsWith("-")) ? args[i + 1] : "styles=casual";
            }
            if (string.IsNullOrEmpty(conf)) return;

            cfg = Config.Parse(conf);
            if (string.IsNullOrEmpty(cfg.outDir))
            {
                cfg.outDir = Application.isEditor
                    ? Path.Combine(Path.GetDirectoryName(Application.dataPath), "PlaytestResults")
                    : Path.Combine(Application.persistentDataPath, "PlaytestResults");
            }
            Directory.CreateDirectory(cfg.outDir);
            string saveDir = Path.Combine(cfg.outDir, "_botsave");
            Directory.CreateDirectory(saveDir);
            foreach (string f in Directory.GetFiles(saveDir)) File.Delete(f);
            // Never touch the player's real save or settings.
            SaveManager.DirectoryOverride = saveDir;

            GameObject go = new GameObject("[PlaytestBot]");
            DontDestroyOnLoad(go);
            Instance = go.AddComponent<PlaytestBot>();
        }

        // ---------------- run state ----------------

        private System.Random rng;
        private Style style;
        private string runId;
        private int runIndex;
        private readonly StringBuilder daysCsv = new StringBuilder();
        private readonly List<string> purchases = new List<string>();
        private readonly Dictionary<int, int> antennaDay = new Dictionary<int, int>();
        private int clicks, misses, eventsWon, eventsLost, capHits;
        private float runGameTime;
        private Vector3 hand;
        private EventDef handledEvent;
        private bool savedTimeSettings;
        private int oldVsync, oldTargetFps;

        private void Awake()
        {
            Application.runInBackground = true;
            ApplyTime();
            Mute();
        }

        // Per-day income breakdown (reset each night after it is logged).
        private double dayCrunch, dayAll, dayGoldValue;
        private int dayGold;

        private void OnEnable()
        {
            EventBus.ComboChanged += OnCombo;
            EventBus.Crunched += OnCrunched;
            EventBus.DataGained += OnGained;
            EventBus.BlobPopped += OnPopped;
        }

        private void OnDisable()
        {
            EventBus.ComboChanged -= OnCombo;
            EventBus.Crunched -= OnCrunched;
            EventBus.DataGained -= OnGained;
            EventBus.BlobPopped -= OnPopped;
        }

        private void OnCrunched(double v) { dayCrunch += v; }
        private void OnGained(double v) { dayAll += v; }

        private void OnPopped(Blob b, double value)
        {
            if (b != null && b.IsGolden)
            {
                dayGold++;
                dayGoldValue += value;
            }
        }

        private void OnCombo(int combo, float mult)
        {
            if (combo > 0 && mult >= GameStats.ComboCap - 0.001f) capHits++;
        }

        private void Update()
        {
            Mute();
            if (CoroutineHost.SpeedMultiplier != TargetSpeed) CoroutineHost.SpeedMultiplier = TargetSpeed;
        }

        private float TargetSpeed { get { return cfg.turbo ? Mathf.Min(cfg.speed, 2f) : Mathf.Clamp(cfg.speed, 0.25f, 4f); } }

        private static void Mute()
        {
            AudioListener.pause = true;
            AudioListener.volume = 0f;
        }

        private void ApplyTime()
        {
            if (!savedTimeSettings)
            {
                oldVsync = QualitySettings.vSyncCount;
                oldTargetFps = Application.targetFrameRate;
                savedTimeSettings = true;
            }
            CoroutineHost.SpeedMultiplier = TargetSpeed;
            if (cfg.turbo)
            {
                // Fixed 1/30 s steps, rendered as fast as the machine allows: deterministic deltaTime, many x faster.
                Time.captureDeltaTime = 1f / 30f;
                QualitySettings.vSyncCount = 0;
                Application.targetFrameRate = -1;
            }
            Time.maximumDeltaTime = 0.1f;
        }

        /// <summary>Puts every global back the way normal play expects it.</summary>
        public static void RestoreGlobals()
        {
            AudioListener.pause = false;
            AudioListener.volume = 1f;
            Time.captureDeltaTime = 0f;
            Time.maximumDeltaTime = 1f / 3f;
            CoroutineHost.SpeedMultiplier = 1f;
            if (Time.timeScale > 1f) Time.timeScale = 1f;
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
            RestoreGlobals();
            if (savedTimeSettings)
            {
                QualitySettings.vSyncCount = oldVsync;
                Application.targetFrameRate = oldTargetFps;
            }
        }

        private void OnApplicationQuit()
        {
            RestoreGlobals();
        }

        // ---------------- helpers ----------------

        private float R(float a, float b) { return a + (float)rng.NextDouble() * (b - a); }
        private bool Chance(float p) { return rng.NextDouble() < p; }

        private float Gauss(float sigma)
        {
            double u1 = 1.0 - rng.NextDouble(), u2 = rng.NextDouble();
            return (float)(System.Math.Sqrt(-2.0 * System.Math.Log(u1)) * System.Math.Cos(2.0 * System.Math.PI * u2)) * sigma;
        }

        private IEnumerator React()
        {
            yield return new WaitForSeconds(R(style.reactMin, style.reactMax));
        }

        private static IEnumerator UntilReal(System.Func<bool> cond, float timeout)
        {
            float t = 0f;
            while (!cond() && t < timeout)
            {
                t += Time.unscaledDeltaTime;
                yield return null;
            }
        }

        private static void Press(Transform t)
        {
            if (t == null) return;
            Button b = t.GetComponent<Button>();
            if (b != null && b.interactable) b.onClick.Invoke();
        }

        private static Transform Eod(string path) { return EndOfDayScreen.I != null ? EndOfDayScreen.I.transform.Find(path) : null; }

        private static bool InShift { get { return DayManager.I != null && DayManager.I.InShiftOrLastCall && GameManager.I.State == GameState.Playing; } }

        private static Vector3 Plane(Vector3 p) { return new Vector3(p.x, GameManager.I.PlaneY, p.z); }

        // ---------------- batch driver ----------------

        private IEnumerator Start()
        {
            yield return UntilReal(() => GameManager.I != null && GameManager.I.IsReady, 30f);
            Debug.Log("[PlaytestBot] started: styles=" + string.Join(",", cfg.styles) + " runs=" + cfg.runsPerStyle + " speed=" + TargetSpeed + (cfg.turbo ? " TURBO" : "") + " -> " + cfg.outDir);
            string daysPath = Path.Combine(cfg.outDir, "days.csv");
            if (!File.Exists(daysPath)) File.WriteAllText(daysPath, "run,style,day,antenna,data_earned,bank,popped,sorted,wrong,crunches,best_combo,combo_cap,bought_tonight,shift_seconds,crunch_data,other_data,gold_pops,gold_base_value,global_mult,compressor_mult,drones,avg_spawn_value\n");

            int total = cfg.styles.Count * cfg.runsPerStyle;
            for (int s = 0; s < cfg.styles.Count; s++)
            {
                for (int r = 0; r < cfg.runsPerStyle; r++)
                {
                    runIndex++;
                    yield return PlayRun(cfg.styles[s], cfg.seed + runIndex * 7919);
                    Debug.Log("[PlaytestBot] run " + runIndex + "/" + total + " done");
                    if (runIndex < total) yield return FreshGame();
                }
            }
            WriteSummary();
            Debug.Log("[PlaytestBot] batch finished. Results: " + cfg.outDir);
#if UNITY_EDITOR
            UnityEditor.SessionState.EraseString(SessionKey);
            if (cfg.quitWhenDone) UnityEditor.EditorApplication.isPlaying = false;
            else Destroy(gameObject);
#else
            if (cfg.quitWhenDone) Application.Quit();
            else Destroy(gameObject);
#endif
        }

        /// <summary>Erases the bot save and reloads the scene straight into a new Day 1.</summary>
        private IEnumerator FreshGame()
        {
            SaveManager.I.DeleteSave();
            GameManager.SkipMenuOnLoad = true;
            CoroutineHost.SetPaused(false);
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
            yield return null;
            yield return UntilReal(() => GameManager.I != null && GameManager.I.IsReady, 30f);
        }

        private IEnumerator PlayRun(string styleName, int seed)
        {
            style = MakeStyle(styleName);
            rng = new System.Random(seed);
            Random.InitState(seed);
            runId = style.name + "_" + runIndex;
            purchases.Clear();
            antennaDay.Clear();
            clicks = misses = eventsWon = eventsLost = capHits = 0;
            runGameTime = 0f;
            float realStart = Time.realtimeSinceStartup;
            float gameStart = Time.time;
            handledEvent = null;

            if (GameManager.I.State == GameState.MainMenu) GameManager.I.StartGameplay();
            bool tutorialSkipped = false;
            string result = "stalled";
            string ending = "";
            int finaleDay = 0;
            int lastNightDay = 0;

            while (true)
            {
                GameManager gm = GameManager.I;
                if (gm == null) { yield return null; continue; }
                if (CutscenePlayer.I != null && CutscenePlayer.I.IsPlaying)
                {
                    yield return new WaitForSeconds(R(0.5f, 1.2f));
                    if (CutscenePlayer.I.IsPlaying) CutscenePlayer.I.Skip();
                    continue;
                }
                if (gm.State == GameState.Finale)
                {
                    finaleDay = DayManager.I.Day;
                    yield return FinishFinale();
                    ending = gm.EndingId;
                    result = "ending";
                    break;
                }
                if (DayManager.I.Day > cfg.maxDays) break;
                if (InShift)
                {
                    if (!tutorialSkipped && TutorialDirector.I != null)
                    {
                        TutorialDirector.I.Skip();
                        tutorialSkipped = true;
                    }
                    yield return PlayShift();
                    continue;
                }
                if (EndOfDayScreen.I != null && EndOfDayScreen.I.IsOpen && DayManager.I.Phase == DayPhase.Night && lastNightDay != DayManager.I.Day)
                {
                    lastNightDay = DayManager.I.Day;
                    yield return PlayNight();
                    continue;
                }
                if (gm.State == GameState.MainMenu) gm.StartGameplay();
                yield return null;
            }

            runGameTime = Time.time - gameStart;
            WriteRun(result, ending, finaleDay, Time.realtimeSinceStartup - realStart);
        }

        // ---------------- shift ----------------

        private IEnumerator PlayShift()
        {
            hand = BlobSpawner.I.ViewCenter;
            while (InShift)
            {
                if (style.lookAwayPerSec > 0f && Chance(style.lookAwayPerSec * 0.3f))
                {
                    yield return new WaitForSeconds(R(1f, 3f));
                    continue;
                }

                if (EventDirector.I != null && EventDirector.I.Running && EventDirector.I.Current != handledEvent)
                {
                    handledEvent = EventDirector.I.Current;
                    StartCoroutine(PlayEvent(handledEvent));
                }

                Blob gold = Find(b => b.IsPoppable && b.IsGolden);
                int bits = CountBits();
                Blob target = gold;
                bool sweep = false;
                if (target == null)
                {
                    bool comboAlive = ComboTracker.I.Combo > 0 && !ComboTracker.I.InGrace;
                    bool keepStreak = style.comboFocus > 0f && comboAlive && Chance(style.comboFocus);
                    int threshold = keepStreak ? style.sweepAt * 2 : style.sweepAt;
                    if (bits >= threshold || (bits > 0 && CountPoppable() == 0)) sweep = true;
                    else target = Nearest(hand, b => b.IsPoppable);
                }

                yield return React();
                if (!InShift) break;
                if (sweep) yield return Sweep();
                else if (target != null) yield return PopTarget(target);
                else yield return new WaitForSeconds(R(0.2f, 0.4f));
            }
            if (Vacuum.I.Active) Vacuum.I.DropAll();
        }

        private IEnumerator MoveHand(Vector3 to, float speedMult, System.Action tick)
        {
            to = Plane(to);
            float guard = 0f;
            while ((hand - to).sqrMagnitude > 0.01f && guard < 3f && InShift)
            {
                hand = Vector3.MoveTowards(hand, to, style.handSpeed * speedMult * Time.deltaTime);
                if (tick != null) tick();
                guard += Time.deltaTime;
                yield return null;
            }
        }

        private IEnumerator PopTarget(Blob b)
        {
            yield return MoveHand(b.Position, 1f, null);
            int tries = 0;
            while (b != null && b.IsPoppable && InShift && tries < 8)
            {
                tries++;
                clicks++;
                Vector3 aim = b.Position + new Vector3(Gauss(style.aimSigma), 0f, Gauss(style.aimSigma));
                Vector3 off = aim - b.Position;
                off.y = 0f;
                float pick = Balance.B != null ? Balance.B.click.pickRadius : 0.14f;
                if (off.magnitude <= b.Radius + pick) BlobActions.Click(b);
                else misses++;
                yield return new WaitForSeconds(style.clickGap * R(0.8f, 1.3f));
            }
        }

        private IEnumerator Sweep()
        {
            BlobColor want = PickColor();
            bool universal = GameStats.UniversalChute;
            Blob first = Nearest(hand, b => b.IsSweepable && (universal || b.Color == want || b.Color == BlobColor.Gold || b.IsPrism));
            if (first == null) yield break;
            yield return MoveHand(first.Position, 1f, null);
            if (!InShift) yield break;
            Vacuum.I.SetCursor(hand, true);
            Vacuum.I.Begin(hand);
            float t = 0f;
            float limit = R(1.5f, 3f);
            while (InShift && t < limit && Vacuum.I.Held.Count < GameStats.VacuumCapacity)
            {
                Blob next = Nearest(hand, b => b.IsSweepable && (universal || b.Color == want || b.Color == BlobColor.Gold || b.IsPrism), 6f);
                if (next == null) break;
                hand = Vector3.MoveTowards(hand, Plane(next.Position), style.handSpeed * 0.55f * Time.deltaTime);
                Vacuum.I.Tick(hand);
                t += Time.deltaTime;
                yield return null;
            }
            if (!InShift || !Vacuum.I.Active) yield break;
            Chute chute = Vacuum.I.Held.Count > 0 ? Chute.ForBit(Vacuum.I.Held[0]) : Chute.ForColor(want);
            if (chute == null)
            {
                Vacuum.I.End(hand);
                yield break;
            }
            Vector3 target = Plane(chute.transform.position) + new Vector3(Gauss(style.aimSigma * 1.5f), 0f, Gauss(style.aimSigma * 1.5f));
            yield return MoveHand(target, 1f, () => Vacuum.I.Tick(hand));
            yield return new WaitForSeconds(R(0.05f, 0.15f));
            if (Vacuum.I.Active) Vacuum.I.End(hand);
        }

        private BlobColor PickColor()
        {
            int r = 0, g = 0, b = 0;
            foreach (Blob x in BlobSpawner.I.Active)
            {
                if (!x.IsSweepable) continue;
                if (x.Color == BlobColor.Red) r++;
                else if (x.Color == BlobColor.Green) g++;
                else if (x.Color == BlobColor.Blue) b++;
            }
            if (b >= r && b >= g) return BlobColor.Blue;
            return r >= g ? BlobColor.Red : BlobColor.Green;
        }

        private IEnumerator PlayEvent(EventDef def)
        {
            // Rush and swarm events are played by the normal shift loop (sorting / popping Gold).
            if (def.puzzle == "rush" || def.puzzle == "swarm") yield break;
            yield return new WaitForSeconds(R(1.2f, 1.6f)); // warning banner + reading the instructions
            float solveTime = R(1.5f, Mathf.Max(2f, (float)def.baseTime * 0.85f));
            float t = 0f;
            while (t < solveTime && EventDirector.I.Running && EventDirector.I.Current == def)
            {
                t += Time.deltaTime;
                yield return null;
            }
            PuzzleEvent p = EventDirector.I.ActivePuzzle;
            if (p != null && EventDirector.I.Current == def)
            {
                bool ok = Chance(style.eventSkill);
                p.BotFinish(ok);
                if (ok) eventsWon++;
                else eventsLost++;
            }
        }

        private static Blob Find(System.Func<Blob, bool> f)
        {
            foreach (Blob b in BlobSpawner.I.Active) if (b != null && f(b)) return b;
            return null;
        }

        private static Blob Nearest(Vector3 from, System.Func<Blob, bool> f, float maxDist = 999f)
        {
            Blob best = null;
            float bd = maxDist * maxDist;
            foreach (Blob b in BlobSpawner.I.Active)
            {
                if (b == null || !f(b)) continue;
                Vector3 d = b.Position - from;
                d.y = 0f;
                float m = d.sqrMagnitude;
                if (m < bd)
                {
                    bd = m;
                    best = b;
                }
            }
            return best;
        }

        private static int CountBits()
        {
            int n = 0;
            foreach (Blob b in BlobSpawner.I.Active) if (b != null && b.IsSweepable) n++;
            return n;
        }

        private static int CountPoppable()
        {
            int n = 0;
            foreach (Blob b in BlobSpawner.I.Active) if (b != null && b.IsPoppable) n++;
            return n;
        }

        // ---------------- night ----------------

        private IEnumerator PlayNight()
        {
            DayReport rep = DayManager.I.Report;
            int day = DayManager.I.Day;
            yield return new WaitForSecondsRealtime(cfg.turbo ? 0.1f : R(0.8f, 1.6f));
            if (EndOfDayScreen.I.Current == EndOfDayScreen.Step.Report) Press(Eod("Continue"));
            yield return UntilReal(() => EndOfDayScreen.I.Current != EndOfDayScreen.Step.Report, 3f);

            if (EndOfDayScreen.I.Current == EndOfDayScreen.Step.Mail)
            {
                if (MailDirector.I.AnyNeedsReply)
                {
                    Press(Eod("MailStep/Panel/OpenMail"));
                    yield return new WaitForSecondsRealtime(cfg.turbo ? 0.1f : R(1.5f, 3f));
                    foreach (MailEntry e in new List<MailEntry>(MailDirector.I.Inbox))
                    {
                        if (!e.NeedsReply) continue;
                        MailDirector.I.Reply(e, ChooseReply(e.Def));
                    }
                    yield return new WaitForSecondsRealtime(0.3f);
                    if (MailUI.I != null && MailUI.I.IsOpen) MailUI.I.Close();
                    yield return new WaitForSecondsRealtime(0.2f);
                }
                Press(Eod("Continue"));
                yield return UntilReal(() => EndOfDayScreen.I.Current == EndOfDayScreen.Step.Tree, 3f);
            }

            int before = purchases.Count;
            yield return Shop(day);
            int bought = purchases.Count - before;
            for (int a = 1; a <= 10; a++) if (GameStats.Antenna >= a && !antennaDay.ContainsKey(a)) antennaDay[a] = day;

            daysCsv.Length = 0;
            daysCsv.Append(runId).Append(',').Append(style.name).Append(',').Append(day).Append(',').Append(GameStats.Antenna).Append(',')
                .Append(rep.dataEarned.ToString("0", CultureInfo.InvariantCulture)).Append(',').Append(GameManager.I.Data.ToString("0", CultureInfo.InvariantCulture)).Append(',')
                .Append(rep.staticPopped).Append(',').Append(rep.bitsSorted).Append(',').Append(rep.wrongSorts).Append(',').Append(rep.crunches).Append(',')
                .Append(rep.bestCombo).Append(',').Append(GameStats.ComboCap.ToString("0.0", CultureInfo.InvariantCulture)).Append(',').Append(bought).Append(',')
                .Append(DayManager.I.ShiftLength.ToString("0", CultureInfo.InvariantCulture)).Append(',')
                .Append(dayCrunch.ToString("0", CultureInfo.InvariantCulture)).Append(',').Append((dayAll - dayCrunch).ToString("0", CultureInfo.InvariantCulture)).Append(',')
                .Append(dayGold).Append(',').Append(dayGoldValue.ToString("0", CultureInfo.InvariantCulture)).Append(',')
                .Append(GameStats.GlobalMult.ToString("0.00", CultureInfo.InvariantCulture)).Append(',').Append(GameStats.CompressorMult.ToString("0.00", CultureInfo.InvariantCulture)).Append(',')
                .Append(DroneManager.I != null ? DroneManager.I.Count : 0).Append(',').Append(GameStats.AverageSpawnValue.ToString("0.0", CultureInfo.InvariantCulture)).Append('\n');
            dayCrunch = dayAll = dayGoldValue = 0d;
            dayGold = 0;
            File.AppendAllText(Path.Combine(cfg.outDir, "days.csv"), daysCsv.ToString());

            yield return new WaitForSecondsRealtime(cfg.turbo ? 0.05f : R(0.4f, 1f));
            Press(Eod("StartDay"));
            yield return UntilReal(() => !EndOfDayScreen.I.IsOpen || GameManager.I.State != GameState.Playing, 10f);
        }

        private int ChooseReply(MailDef def)
        {
            List<int> vis = MailDirector.I.VisibleReplyIndices(def);
            if (vis.Count == 0) return 0;
            if (Chance(0.3f) || style.mail.Count == 0) return vis[rng.Next(vis.Count)];
            int best = vis[0];
            double bestScore = double.MinValue;
            foreach (int i in vis)
            {
                double score = R(0f, 0.2f);
                foreach (MailEffect e in def.replies[i].effects)
                {
                    string key = !string.IsNullOrEmpty(e.value) ? e.value : (!string.IsNullOrEmpty(e.instant) ? e.instant : e.buff);
                    if (key == null || !style.mail.TryGetValue(key, out float w)) continue;
                    double amt = key == "shift_seconds" ? e.amount / 30d : e.amount;
                    score += w * amt;
                }
                if (score > bestScore)
                {
                    bestScore = score;
                    best = i;
                }
            }
            return best;
        }

        private IEnumerator Shop(int day)
        {
            for (int guard = 0; guard < 60; guard++)
            {
                List<UpgradeDef> buyable = new List<UpgradeDef>();
                foreach (UpgradeDef u in SkillTree.I.Nodes(false)) if (SkillTree.I.CanBuy(u)) buyable.Add(u);
                if (buyable.Count == 0) break;

                // Rush players hold Data when the next Antenna is close.
                UpgradeDef nextAntenna = null;
                foreach (UpgradeDef u in SkillTree.I.Nodes(false))
                {
                    if (u.id.StartsWith("antenna_") && !SkillTree.I.Owns(u.id) && SkillTree.I.IsReachable(u)) { nextAntenna = u; break; }
                }
                double antCost = nextAntenna != null ? SkillTree.I.NextCost(nextAntenna) : 0d;
                bool saving = style.savesForAntenna && nextAntenna != null && !SkillTree.I.CanBuy(nextAntenna) && GameManager.I.Data >= antCost * 0.35d;

                UpgradeDef pick = null;
                if (Chance(style.explore))
                {
                    pick = buyable[rng.Next(buyable.Count)];
                }
                else
                {
                    double bestScore = double.MinValue;
                    double total = 0d;
                    List<double> scores = new List<double>();
                    foreach (UpgradeDef u in buyable)
                    {
                        double c = System.Math.Max(1d, SkillTree.I.NextCost(u));
                        double s = style.Weight(u.id) / System.Math.Pow(c, 0.8d);
                        if (saving && !u.id.StartsWith("antenna_") && c > antCost * 0.12d) s *= 0.02d;
                        scores.Add(s);
                        total += s;
                        if (s > bestScore)
                        {
                            bestScore = s;
                            pick = u;
                        }
                    }
                    if (!Chance(style.greedy) && total > 0d)
                    {
                        double roll = rng.NextDouble() * total;
                        for (int i = 0; i < buyable.Count; i++)
                        {
                            roll -= scores[i];
                            if (roll <= 0d) { pick = buyable[i]; break; }
                        }
                    }
                    if (saving && pick != null && !pick.id.StartsWith("antenna_") && SkillTree.I.NextCost(pick) > antCost * 0.12d) break;
                }
                if (pick == null || !SkillTree.I.TryBuy(pick)) break;
                purchases.Add(pick.id + "@" + day);
                yield return new WaitForSecondsRealtime(cfg.turbo ? 0.01f : R(0.25f, 0.8f));
                if (style.stopShopping > 0f && Chance(style.stopShopping)) break;
            }
        }

        // ---------------- finale ----------------

        private IEnumerator FinishFinale()
        {
            yield return UntilReal(() => MailDirector.I.AnyNeedsReply, 20f);
            foreach (MailEntry e in new List<MailEntry>(MailDirector.I.Inbox))
            {
                if (e.NeedsReply) MailDirector.I.Reply(e, 0);
            }
            yield return UntilReal(() => !string.IsNullOrEmpty(GameManager.I.EndingId), 10f);
        }

        // ---------------- results ----------------

        private void WriteRun(string result, string ending, int finaleDay, float realSeconds)
        {
            StringBuilder sb = new StringBuilder();
            sb.Append('{');
            Json(sb, "run", runId); sb.Append(',');
            Json(sb, "style", style.name); sb.Append(',');
            Json(sb, "result", result); sb.Append(',');
            Json(sb, "ending", ending ?? ""); sb.Append(',');
            sb.Append("\"finale_day\":").Append(finaleDay).Append(',');
            sb.Append("\"days_played\":").Append(DayManager.I.Day).Append(',');
            sb.Append("\"game_minutes\":").Append((runGameTime / 60f).ToString("0.0", CultureInfo.InvariantCulture)).Append(',');
            sb.Append("\"real_seconds\":").Append(realSeconds.ToString("0", CultureInfo.InvariantCulture)).Append(',');
            sb.Append("\"clicks\":").Append(clicks).Append(",\"misses\":").Append(misses).Append(',');
            sb.Append("\"events_won\":").Append(eventsWon).Append(",\"events_lost\":").Append(eventsLost).Append(',');
            sb.Append("\"best_combo\":").Append(GameManager.I.Tracking.bestCombo).Append(",\"combo_cap_hits\":").Append(capHits).Append(',');
            sb.Append("\"antenna_day\":{");
            bool first = true;
            foreach (KeyValuePair<int, int> kv in antennaDay.OrderBy(k => k.Key))
            {
                if (!first) sb.Append(',');
                first = false;
                sb.Append('"').Append(kv.Key).Append("\":").Append(kv.Value);
            }
            sb.Append("},\"purchases\":[");
            for (int i = 0; i < purchases.Count; i++)
            {
                if (i > 0) sb.Append(',');
                sb.Append('"').Append(purchases[i]).Append('"');
            }
            sb.Append("]}\n");
            File.AppendAllText(Path.Combine(cfg.outDir, "runs.jsonl"), sb.ToString());
        }

        private static void Json(StringBuilder sb, string k, string v)
        {
            sb.Append('"').Append(k).Append("\":\"").Append(v.Replace("\"", "'")).Append('"');
        }

        /// <summary>Aggregates runs.jsonl into summary.txt: pacing per style, and how often each node is bought.</summary>
        private void WriteSummary()
        {
            string path = Path.Combine(cfg.outDir, "runs.jsonl");
            if (!File.Exists(path)) return;
            List<string> lines = File.ReadAllLines(path).Where(l => l.Trim().Length > 0).ToList();
            Dictionary<string, List<int>> finale = new Dictionary<string, List<int>>();
            Dictionary<string, int> runsPerStyle = new Dictionary<string, int>();
            Dictionary<string, List<int>> nodeDays = new Dictionary<string, List<int>>();
            foreach (string l in lines)
            {
                string st = Field(l, "style");
                int fd = int.Parse(Num(l, "finale_day"), CultureInfo.InvariantCulture);
                runsPerStyle[st] = (runsPerStyle.TryGetValue(st, out int n) ? n : 0) + 1;
                if (!finale.ContainsKey(st)) finale[st] = new List<int>();
                if (fd > 0) finale[st].Add(fd);
                int p = l.IndexOf("\"purchases\":[");
                if (p < 0) continue;
                string arr = l.Substring(p + 13, l.IndexOf(']', p) - p - 13);
                foreach (string item in arr.Split(','))
                {
                    string s = item.Trim('"', ' ');
                    int at = s.IndexOf('@');
                    if (at <= 0) continue;
                    string id = s.Substring(0, at);
                    if (!nodeDays.ContainsKey(id)) nodeDays[id] = new List<int>();
                    nodeDays[id].Add(int.Parse(s.Substring(at + 1), CultureInfo.InvariantCulture));
                }
            }
            StringBuilder sb = new StringBuilder();
            sb.AppendLine("SIGNAL LOST - playtest bot summary (" + lines.Count + " runs)");
            sb.AppendLine("Target: finale around day " + Balance.B.days.targetDays);
            sb.AppendLine();
            sb.AppendLine("style      runs  finished  finale day (min / avg / max)");
            foreach (KeyValuePair<string, int> kv in runsPerStyle)
            {
                List<int> f = finale[kv.Key];
                string range = f.Count > 0 ? f.Min() + " / " + f.Average().ToString("0.0") + " / " + f.Max() : "-";
                sb.AppendLine(kv.Key.PadRight(10) + " " + kv.Value.ToString().PadLeft(4) + "  " + f.Count.ToString().PadLeft(8) + "  " + range);
            }
            sb.AppendLine();
            sb.AppendLine("node                     bought%  avg day");
            foreach (UpgradeDef u in SkillTree.I.Nodes(false))
            {
                if (u.id == SkillTree.CenterId) continue;
                List<int> d = nodeDays.TryGetValue(u.id, out List<int> v) ? v : new List<int>();
                float pct = lines.Count > 0 ? 100f * d.Count / lines.Count : 0f;
                sb.AppendLine(u.id.PadRight(24) + " " + pct.ToString("0").PadLeft(6) + "%  " + (d.Count > 0 ? d.Average().ToString("0.0") : "never"));
            }
            File.WriteAllText(Path.Combine(cfg.outDir, "summary.txt"), sb.ToString());
        }

        private static string Field(string json, string key)
        {
            string k = "\"" + key + "\":\"";
            int i = json.IndexOf(k);
            if (i < 0) return "";
            i += k.Length;
            return json.Substring(i, json.IndexOf('"', i) - i);
        }

        private static string Num(string json, string key)
        {
            string k = "\"" + key + "\":";
            int i = json.IndexOf(k);
            if (i < 0) return "0";
            i += k.Length;
            int j = i;
            while (j < json.Length && (char.IsDigit(json[j]) || json[j] == '.' || json[j] == '-')) j++;
            return json.Substring(i, j - i);
        }
    }
}
#endif
