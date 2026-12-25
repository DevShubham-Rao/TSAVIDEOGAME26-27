using System.Collections.Generic;

namespace SignalLost
{
    /// <summary>
    /// One node of the skill tree (StreamingAssets/Data/tree.json). Nodes have ranks; each rank adds its
    /// effects to named stats, so gameplay only ever reads stats. A node can be bought once any node in
    /// <see cref="requires"/> is owned (the tree grows outward from the center). Deep Signal nodes
    /// (deep = true) are the permanent rebirth tree, bought with Echoes instead of Data.
    /// </summary>
    public class UpgradeDef
    {
        public string id;
        public string name;
        public string desc;
        public string icon;
        public double baseCost = 10;
        public double growth = 1.15;
        /// <summary>Signal Cores needed on top of the Data cost (the big upgrades).</summary>
        public int cores;
        /// <summary>Price tier 1 to 6. Each tier costs several times the one before it.</summary>
        public int tier;
        /// <summary>Echoes this node pays at dawn, once the purchase can no longer be undone.</summary>
        public int echoes;
        public int maxLevel = 1;

        /// <summary>pop, sweep, station, signal (main tree) or deep (rebirth tree).</summary>
        public string branch = "pop";
        /// <summary>Grid position inside the branch: col -1..1, row 0 = closest to the center.</summary>
        public float col;
        public int row;
        /// <summary>Any one of these owned unlocks this node. Empty = connected to the center.</summary>
        public List<string> requires = new List<string>();
        /// <summary>Big unlock: changes how you play (drawn as a star).</summary>
        public bool star;
        public bool deep;

        // Single-effect shorthand: stat + per_level + mode.
        public string stat;
        public double perLevel;
        public string mode = "add";

        // Multi-effect form. If present it replaces the shorthand.
        public List<UpgradeEffect> effects;

        /// <summary>A-or-B upgrades: buying one means picking an option. Swapping later is free on any night.</summary>
        public List<UpgradeOption> options;
        /// <summary>Small line under the two cards of the picker.</summary>
        public string note;
        public bool IsPick { get { return options != null && options.Count > 0; } }
        /// <summary>A free pick (a new kind of Static): it opens by itself and has to be answered.</summary>
        public bool IsFreePick { get { return IsPick && baseCost <= 0d && cores <= 0; } }

        public UnlockDef unlock = new UnlockDef();

        private List<UpgradeEffect> cached;

        public List<UpgradeEffect> AllEffects()
        {
            if (cached != null) return cached;
            if (effects != null && effects.Count > 0)
            {
                cached = effects;
            }
            else
            {
                cached = new List<UpgradeEffect>();
                if (!string.IsNullOrEmpty(stat)) cached.Add(new UpgradeEffect { stat = stat, perLevel = perLevel, mode = mode });
            }
            return cached;
        }
    }

    /// <summary>One side of an A-or-B upgrade.</summary>
    public class UpgradeOption
    {
        public string id;
        public string name;
        public string desc;
        public string icon;
        /// <summary>Optional icon color (hex).</summary>
        public string tint;
        public List<UpgradeEffect> effects = new List<UpgradeEffect>();
    }

    public class UpgradeEffect
    {
        public string stat;
        public double perLevel;
        /// <summary>add: base + per*L. pct: base * (1 + per*L). mult: base * (1 + per)^L.</summary>
        public string mode = "add";
    }

    public class UnlockDef
    {
        public int antenna;
        /// <summary>Deep Signal memory nodes: only buyable after seeing this ending.</summary>
        public string ending;
        /// <summary>Signal Lock stages: activity counted since the node in requires[0] was bought.</summary>
        public List<TaskDef> tasks;
    }

    public class TaskDef
    {
        /// <summary>bits_crunched, sorts, events, hand_pops (see SkillTree.Counter).</summary>
        public string counter;
        public int amount;
    }
}
