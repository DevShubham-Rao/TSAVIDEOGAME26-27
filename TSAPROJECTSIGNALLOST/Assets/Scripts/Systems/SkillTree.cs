using System;
using System.Collections.Generic;
using UnityEngine;

namespace SignalLost
{
    /// <summary>
    /// The one central skill tree (tree.json). It replaces the old upgrade cards, level-up stats and the
    /// separate skill tree. Nodes are bought with Data on the end-of-day screen only. Each rank adds its
    /// effects to named stats; gameplay reads stats through <see cref="GameStats"/>, so a new node that
    /// targets an existing stat needs no code. Deep Signal nodes (rebirth) are bought with Echoes and are
    /// never reset by Rebroadcast.
    /// </summary>
    public class SkillTree : MonoBehaviour
    {
        public static SkillTree I { get; private set; }

        public const string CenterId = "core";

        private readonly Dictionary<string, int> levels = new Dictionary<string, int>();
        private readonly Dictionary<string, int> deepLevels = new Dictionary<string, int>();
        private readonly Dictionary<string, int> picks = new Dictionary<string, int>();
        private readonly HashSet<string> fused = new HashSet<string>();
        private readonly List<string> tonight = new List<string>();
        private readonly Dictionary<string, double> statCache = new Dictionary<string, double>();
        private bool cacheDirty = true;

        private void Awake()
        {
            I = this;
        }

        public IEnumerable<UpgradeDef> Nodes(bool deep)
        {
            foreach (UpgradeDef u in Balance.I.Upgrades) if (u.deep == deep) yield return u;
        }

        // ---------------- ownership ----------------

        public int Level(string id)
        {
            if (id == CenterId) return 1;
            if (levels.TryGetValue(id, out int l)) return l;
            return deepLevels.TryGetValue(id, out int d) ? d : 0;
        }

        public bool Owns(string id)
        {
            return Level(id) > 0;
        }

        // ---------------- A-or-B picks ----------------

        /// <summary>The switched-on option of an A-or-B upgrade (0 or 1).</summary>
        public int Pick(UpgradeDef u)
        {
            return u.IsPick && picks.TryGetValue(u.id, out int p) ? Mathf.Clamp(p, 0, u.options.Count - 1) : 0;
        }

        /// <summary>Effects a node gives right now: its own, or those of the picked option.</summary>
        public List<UpgradeEffect> Effects(UpgradeDef u)
        {
            if (!u.IsPick) return u.AllEffects();
            if (!fused.Contains(u.id)) return u.options[Pick(u)].effects;
            if (!bothSides.TryGetValue(u.id, out List<UpgradeEffect> both))
            {
                both = new List<UpgradeEffect>(u.options[0].effects);
                both.AddRange(u.options[1].effects);
                bothSides[u.id] = both;
            }
            return both;
        }

        private readonly Dictionary<string, List<UpgradeEffect>> bothSides = new Dictionary<string, List<UpgradeEffect>>();

        /// <summary>What the player sees: the picked side, or both once fused.</summary>
        public string DisplayName(UpgradeDef u)
        {
            if (!u.IsPick) return u.name;
            return fused.Contains(u.id) ? u.options[0].name + " + " + u.options[1].name : u.options[Pick(u)].name;
        }

        // ---------------- fusion (Prism Cores) ----------------

        public bool IsFused(UpgradeDef u) { return u != null && fused.Contains(u.id); }
        public int FusedCount { get { return fused.Count; } }

        /// <summary>Prism Cores to switch on both sides for good: as many as the upgrade's tier.</summary>
        public static int FuseCost(UpgradeDef u) { return Mathf.Max(1, u.tier); }

        /// <summary>Static picks can't be fused: the other Static shows up by itself later.</summary>
        public bool CanFuse(UpgradeDef u) { return u != null && u.IsPick && !u.IsFreePick && Owns(u.id) && !IsFused(u) && ShopOpen(u); }

        public bool Fuse(UpgradeDef u)
        {
            if (!CanFuse(u) || GameManager.I.PrismCores < FuseCost(u)) return false;
            GameManager.I.AddPrismCores(-FuseCost(u));
            fused.Add(u.id);
            cacheDirty = true;
            if (DayManager.I != null) DayManager.I.NoteUnlock("Fused " + DisplayName(u));
            EventBus.RaiseUpgradeBought("fuse", 0);
            SaveManager.I.RequestSave();
            return true;
        }

        /// <summary>Id of what was really bought (the picked option for A-or-B upgrades). Tips listen for this.</summary>
        public string BoughtId(string id)
        {
            UpgradeDef u = Balance.I.Upgrade(id);
            return u != null && u.IsPick ? u.options[Pick(u)].id : id;
        }

        /// <summary>Owned picks can be swapped for free between days. Static unlocks stay as they are.</summary>
        public bool CanSwap(UpgradeDef u)
        {
            return u != null && u.IsPick && !u.IsFreePick && Owns(u.id) && !IsFused(u) && ShopOpen(u);
        }

        public bool Swap(UpgradeDef u, int option)
        {
            if (!CanSwap(u) || option == Pick(u)) return false;
            picks[u.id] = option;
            cacheDirty = true;
            AudioManager.Play("buy", 1.15f);
            EventBus.RaiseUpgradeBought("swap", 0);
            SaveManager.I.RequestSave();
            return true;
        }

        /// <summary>A free pick waiting for an answer, or null.</summary>
        public UpgradeDef WaitingFreePick()
        {
            foreach (UpgradeDef u in Balance.I.Upgrades) if (u.IsFreePick && CanBuy(u)) return u;
            return null;
        }

        /// <summary>How many nodes of a chain are owned (pop_power_1..pop_power_5 count as 0 to 5).</summary>
        public int TierCount(string baseId)
        {
            int n = 0;
            for (int i = 1; i <= 12; i++)
            {
                if (Owns(baseId + "_" + i)) n++;
                else break;
            }
            return n;
        }

        /// <summary>Debug menu: show every node (fog of war off) without owning it.</summary>
        public bool RevealAll { get; set; }

        /// <summary>
        /// Fog of war: a node is visible once you own it or own a node next to it (one of its requirements).
        /// Nodes that join the center need nothing, so each branch's first node is visible from the start.
        /// </summary>
        public bool IsVisible(UpgradeDef u)
        {
            if (RevealAll || u.id == CenterId) return true;
            if (Owns(u.id)) return true;
            if (u.requires == null || u.requires.Count == 0) return true;
            foreach (string r in u.requires) if (Owns(r)) return true;
            return false;
        }

        /// <summary>Debug / tests: grants a Deep Signal node without paying for it.</summary>
        public void DebugGrantDeep(string id)
        {
            deepLevels[id] = 1;
            cacheDirty = true;
            EventBus.RaiseUpgradeBought("debug", 0);
        }

        /// <summary>Debug menu: owns every node, except the last Antenna levels (they end the run).</summary>
        public void DebugOwnAll()
        {
            foreach (UpgradeDef u in Balance.I.Upgrades)
            {
                if (u.id == CenterId || u.deep) continue;
                if (u.id == "antenna_9" || u.id == "antenna_10") continue;
                levels[u.id] = 1;
            }
            cacheDirty = true;
            EventBus.RaiseUpgradeBought("debug", 0);
            SaveManager.I.RequestSave();
        }

        public bool IsMaxed(UpgradeDef u)
        {
            return Level(u.id) >= u.maxLevel;
        }

        /// <summary>Cost of the next rank: base x growth^rank (Data, or Echoes for Deep Signal nodes).</summary>
        public double Cost(UpgradeDef u, int level)
        {
            double c = u.baseCost * Math.Pow(u.growth, level);
            return u.deep ? Math.Ceiling(c) : Math.Round(c);
        }

        public double NextCost(UpgradeDef u)
        {
            return Cost(u, Level(u.id));
        }

        /// <summary>Connected to something you own (the tree grows out from the center).</summary>
        public bool IsReachable(UpgradeDef u)
        {
            if (u.id == CenterId) return true;
            if (u.requires == null || u.requires.Count == 0) return true;
            foreach (string r in u.requires) if (Owns(r)) return true;
            return false;
        }

        /// <summary>Extra gates on top of reachability: Antenna level,
        /// Signal Lock tasks, or a Deep Signal memory's ending.</summary>
        public bool MeetsUnlock(UpgradeDef u)
        {
            return LockText(u, false) == null;
        }

        /// <summary>Owned main-tree nodes in a branch (Antenna and project nodes don't count).</summary>
        public int OwnedIn(string branch)
        {
            int n = 0;
            foreach (UpgradeDef o in Balance.I.Upgrades)
                if (!o.deep && o.branch == branch && Owns(o.id)) n++;
            return n;
        }

        public static readonly string[] Counters = { "bits_crunched", "sorts", "events", "hand_pops" };

        /// <summary>Run-long activity counters used by Signal Lock tasks.</summary>
        public static double Counter(string key)
        {
            StatsTracking t = GameManager.I != null ? GameManager.I.Tracking : null;
            if (t == null) return 0d;
            switch (key)
            {
                case "bits_crunched": return t.bitsCrunched;
                case "sorts": return t.correctSorts;
                case "events": return t.eventsSolved;
                case "hand_pops": return t.handPops;
                default: return 0d;
            }
        }

        public static string CounterName(string key)
        {
            switch (key)
            {
                case "bits_crunched": return "bits crunched";
                case "sorts": return "bits sorted";
                case "events": return "puzzles solved";
                case "hand_pops": return "hand pops";
                default: return key;
            }
        }

        /// <summary>Progress on a task: counted since the node this one grows from was bought.</summary>
        public int TaskProgress(UpgradeDef u, TaskDef t)
        {
            string from = u.requires != null && u.requires.Count > 0 ? u.requires[0] : CenterId;
            if (!Owns(from)) return 0;
            double since = Counter(t.counter) - GameManager.I.Flag("task_base:" + from + ":" + t.counter);
            return (int)System.Math.Max(0d, System.Math.Min(t.amount, since));
        }

        /// <summary>Why u can't be bought yet (null = no gate). Short form fits under a tree node.</summary>
        public string LockText(UpgradeDef u, bool shortForm)
        {
            UnlockDef k = u.unlock;
            if (k == null) return null;
            if (!string.IsNullOrEmpty(k.ending) && (GameManager.I == null || !GameManager.I.HasSeenEnding(k.ending)))
                return shortForm ? "SEE ENDING" : "See this ending first.";
            if (k.antenna > GameStats.Antenna) return shortForm ? "NEEDS ANTENNA " + k.antenna : "Needs Antenna " + k.antenna + ".";
            if (k.tasks != null && k.tasks.Count > 0 && GameManager.I != null)
            {
                System.Text.StringBuilder sb = null;
                foreach (TaskDef t in k.tasks)
                {
                    int got = TaskProgress(u, t);
                    if (got >= t.amount) continue;
                    if (shortForm) return "TASK " + got + "/" + t.amount;
                    if (sb == null) sb = new System.Text.StringBuilder();
                    else sb.Append(",  ");
                    sb.Append(got).Append(" / ").Append(t.amount).Append(' ').Append(CounterName(t.counter));
                }
                if (sb != null) return sb.Append('.').ToString();
            }
            return null;
        }

        /// <summary>Remembers the activity counters when a node is bought, so tasks that grow from it count from now.</summary>
        private void RecordTaskBase(string id)
        {
            foreach (UpgradeDef o in Balance.I.Upgrades)
            {
                if (o.unlock == null || o.unlock.tasks == null || o.unlock.tasks.Count == 0) continue;
                if (o.requires == null || o.requires.Count == 0 || o.requires[0] != id) continue;
                foreach (TaskDef t in o.unlock.tasks) GameManager.I.SetFlag("task_base:" + id + ":" + t.counter, Counter(t.counter));
            }
        }

        /// <summary>The next step toward winning: the next Antenna, then the three Signal Lock stages. Null once won.</summary>
        public UpgradeDef NextGoal()
        {
            for (int n = 1; n <= 9; n++) if (!Owns("antenna_" + n)) return Balance.I.Upgrade("antenna_" + n);
            foreach (string id in new[] { "signal_lock_1", "signal_lock_2", "antenna_10" }) if (!Owns(id)) return Balance.I.Upgrade(id);
            return null;
        }

        public bool CanAfford(UpgradeDef u)
        {
            double cost = NextCost(u);
            return u.deep ? GameManager.I.Echoes >= cost : GameManager.I.CanAfford(cost) && GameManager.I.Cores >= u.cores;
        }

        /// <summary>Main-tree nodes can only be bought between days (the end-of-day screen).</summary>
        public bool ShopOpen(UpgradeDef u)
        {
            if (u.deep) return true;
            return DayManager.I == null || DayManager.I.ShopOpen;
        }

        public bool CanBuy(UpgradeDef u)
        {
            return u != null && u.id != CenterId && !IsMaxed(u) && IsReachable(u) && MeetsUnlock(u) && ShopOpen(u) && CanAfford(u);
        }

        public bool TryBuy(UpgradeDef u, int option = 0)
        {
            if (!CanBuy(u)) return false;
            double cost = NextCost(u);
            if (u.deep)
            {
                if (!GameManager.I.TrySpendEchoes((int)cost)) return false;
                deepLevels[u.id] = Level(u.id) + 1;
                if (DayManager.I != null) DayManager.I.NoteUnlock(u.name);
            }
            else
            {
                if (!GameManager.I.TrySpend(cost)) return false;
                if (u.cores > 0) GameManager.I.AddCores(-u.cores);
                levels[u.id] = Level(u.id) + 1;
                if (u.IsPick) picks[u.id] = option;
                tonight.Add(u.id);
                RecordTaskBase(u.id);
            }
            cacheDirty = true;
            AudioManager.Play("buy");
            EventBus.RaiseUpgradeBought(u.id, Level(u.id));
            SaveManager.I.RequestSave();
            return true;
        }

        // ---------------- undo tonight ----------------

        public bool HasTonightPurchases { get { return tonight.Count > 0; } }
        public IList<string> Tonight { get { return tonight; } }

        /// <summary>Echoes tonight's purchases will pay at dawn.</summary>
        public int TonightEchoes
        {
            get
            {
                int n = 0;
                foreach (string id in tonight) { UpgradeDef u = Balance.I.Upgrade(id); if (u != null) n += u.echoes; }
                return n;
            }
        }

        /// <summary>The Deep Signal tree opens for good once you have ever had an Echo.</summary>
        public bool DeepOpen { get { return GameManager.I != null && (GameManager.I.Echoes > 0 || GameManager.I.Rebroadcasts > 0 || deepLevels.Count > 0); } }

        public double TonightSpent
        {
            get
            {
                double sum = 0d;
                Dictionary<string, int> sim = new Dictionary<string, int>(levels);
                for (int i = tonight.Count - 1; i >= 0; i--)
                {
                    UpgradeDef u = Balance.I.Upgrade(tonight[i]);
                    if (u == null) continue;
                    int l = sim.TryGetValue(u.id, out int v) ? v : 0;
                    sum += Cost(u, Mathf.Max(0, l - 1));
                    sim[u.id] = l - 1;
                }
                return sum;
            }
        }

        /// <summary>"Undo tonight": refunds everything bought on this end-of-day screen.</summary>
        public void UndoTonight()
        {
            if (tonight.Count == 0) return;
            double refund = 0d;
            int coreRefund = 0;
            for (int i = tonight.Count - 1; i >= 0; i--)
            {
                string id = tonight[i];
                UpgradeDef u = Balance.I.Upgrade(id);
                int l = Level(id);
                if (u == null || l <= 0) continue;
                refund += Cost(u, l - 1);
                coreRefund += u.cores;
                if (l - 1 <= 0) levels.Remove(id);
                else levels[id] = l - 1;
            }
            tonight.Clear();
            cacheDirty = true;
            if (coreRefund > 0) GameManager.I.SetFlag("cores", GameManager.I.Cores + coreRefund);
            GameManager.I.Refund(refund);
            AudioManager.Play("whoosh", 0.8f, 0.6f);
            EventBus.RaiseUpgradeBought("undo", 0);
            SaveManager.I.RequestSave();
        }

        /// <summary>Purchases lock in once the next day starts.</summary>
        public void LockTonight()
        {
            tonight.Clear();
        }

        // ---------------- stats ----------------

        /// <summary>Final value of a stat: its base in balance.json plus every owned node's effects.</summary>
        public double Stat(string stat)
        {
            if (cacheDirty)
            {
                statCache.Clear();
                cacheDirty = false;
            }
            if (statCache.TryGetValue(stat, out double cached)) return cached;
            double value = Balance.B.StatBase(stat);
            double add = 0d, pct = 0d, mult = 1d;
            foreach (UpgradeDef u in Balance.I.Upgrades)
            {
                int l = Level(u.id);
                if (l <= 0 || u.id == CenterId) continue;
                foreach (UpgradeEffect e in Effects(u))
                {
                    if (e.stat != stat) continue;
                    switch (e.mode)
                    {
                        case "pct": pct += e.perLevel * l; break;
                        case "mult": mult *= Math.Pow(1d + e.perLevel, l); break;
                        default: add += e.perLevel * l; break;
                    }
                }
            }
            value = (value + add) * (1d + pct) * mult;
            statCache[stat] = value;
            return value;
        }

        public bool Has(string stat)
        {
            return Stat(stat) > 0d;
        }

        public void MarkDirty()
        {
            cacheDirty = true;
        }

        // ---------------- save ----------------

        public void ReadSave(SaveData s)
        {
            levels.Clear();
            picks.Clear();
            if (s.picks != null) foreach (KeyValuePair<string, int> kv in s.picks) picks[kv.Key] = kv.Value;
            deepLevels.Clear();
            tonight.Clear();
            fused.Clear();
            if (s.fused != null) foreach (string id in s.fused) if (Balance.I.Upgrade(id) != null) fused.Add(id);
            if (s.upgrades != null) foreach (KeyValuePair<string, int> kv in s.upgrades) if (Balance.I.Upgrade(kv.Key) != null) levels[kv.Key] = kv.Value;
            if (s.deep != null) foreach (KeyValuePair<string, int> kv in s.deep) if (Balance.I.Upgrade(kv.Key) != null) deepLevels[kv.Key] = kv.Value;
            if (s.tonight != null) foreach (string id in s.tonight) if (Balance.I.Upgrade(id) != null) tonight.Add(id);
            cacheDirty = true;
        }

        public void WriteSave(SaveData s)
        {
            s.upgrades = new Dictionary<string, int>(levels);
            s.picks = new Dictionary<string, int>(picks);
            s.deep = new Dictionary<string, int>(deepLevels);
            s.tonight = new List<string>(tonight);
            s.fused = new List<string>(fused);
        }
    }
}
