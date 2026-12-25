using System;
using UnityEngine;

namespace SignalLost
{
    /// <summary>
    /// Final gameplay values, all read from data: stat bases in balance.json, plus skill tree nodes,
    /// plus timed buffs, plus tomorrow's conditions set by mail (DayManager modifiers).
    /// </summary>
    public static class GameStats
    {
        private static BalanceData B { get { return Balance.B; } }

        private static double T(string stat)
        {
            return SkillTree.I != null ? SkillTree.I.Stat(stat) : B.StatBase(stat);
        }

        private static double BuffAdd(string key)
        {
            return BuffSystem.I != null ? BuffSystem.I.Sum(key) : 0d;
        }

        private static double BuffMult(string key)
        {
            return BuffSystem.I != null ? BuffSystem.I.Product(key) : 1d;
        }

        private static double Mod(string key, double fallback)
        {
            return DayManager.I != null ? DayManager.I.Modifier(key, fallback) : fallback;
        }

        private static int Day { get { return DayManager.I != null ? DayManager.I.Day : 1; } }

        // ---------- story / signal ----------

        public static int Antenna { get { return (int)Math.Round(T("antenna")); } }
        public static double SignalStrength { get { return Math.Min(1d, T("signal_strength")); } }

        // ---------- shift ----------

        public static float ShiftSeconds { get { return Mathf.Max(20f, (float)(T("shift_seconds") + Mod("shift_seconds", 0d))); } }

        public static float SpawnPerSecond
        {
            get
            {
                float daily = 1f + B.days.spawnGrowthPerDay * (Day - 1);
                return (float)(B.spawn.basePerSecond * T("spawn_rate") * daily * Mod("spawn_mult", 1d));
            }
        }

        public static int MaxBlobs
        {
            get
            {
                double cap = T("max_blobs") + B.days.capGrowthPerDay * (Day - 1);
                cap *= Mod("spawn_mult", 1d);
                return Math.Min(B.spawn.hardCap, Math.Max(1, (int)Math.Round(cap)));
            }
        }

        // ---------- pop ----------

        public static int ClickPower { get { return Math.Max(1, (int)Math.Round(T("click_power"))); } }
        public static float PopArea { get { return (float)T("pop_area"); } }
        public static double CritChance { get { return T("crit_chance"); } }
        public static int CritBitsMult { get { return Math.Max(1, (int)Math.Round(T("crit_bits_mult"))); } }
        /// <summary>Chain Spark: chance a player pop sparks to a same-color neighbor; jumps = extra hops after that.</summary>
        public static double ChainChance { get { return T("chain_pop"); } }
        public static int ChainJumps { get { return (int)Math.Round(T("chain_jumps")); } }
        public static int ShockwaveDamage { get { return Math.Max(1, (int)Math.Round(T("shockwave_damage"))); } }
        /// <summary>Deadeye Protocol: every Nth click is a guaranteed crit (0 = off).</summary>
        public static int DeadeyeEvery { get { return (int)Math.Round(T("deadeye_every")); } }
        public static double BonusBitChance { get { return T("bonus_bit_chance"); } }
        public static int ShockwaveEvery { get { return T("shockwave") > 0d ? Math.Max(1, (int)Math.Round(T("shockwave_every"))) : 0; } }
        public static float ShockwaveRadius { get { return (float)T("shockwave_radius"); } }
        public static int AutoPop { get { return (int)Math.Round(T("auto_pop")); } }
        public static int ExtraBitsPerPop { get { return (int)Math.Round(T("bits_per_pop")); } }

        public static float ComboWindow { get { return (float)(T("combo_window") + BuffAdd("combo_window")); } }
        /// <summary>Max combo multiplier: base x2.5 (stat_base.combo_cap), +x0.5 per Max Combo node.</summary>
        public static float ComboCap
        {
            get
            {
                double cap = T("combo_cap");
                return Mathf.Min(5f, cap > 1d ? (float)cap : B.combo.cap); // x3 base, upgrades reach the x5 ceiling
            }
        }

        // ---------- sweep ----------

        public static float VacuumRadius { get { return (float)T("vacuum_radius"); } }
        public static int VacuumCapacity { get { return Math.Max(1, (int)Math.Round(T("vacuum_capacity"))); } }
        public static float SweepSpeed { get { return (float)T("sweep_speed"); } }
        public static float BitMagnet { get { return (float)T("bit_magnet"); } }
        public static bool MagnetPulse { get { return T("magnet_pulse") > 0d; } }
        public static float MagnetPulseInterval { get { return Mathf.Max(2f, (float)T("magnet_pulse_interval")); } }
        public static float MagnetPulseDistance { get { return (float)T("magnet_pulse_distance"); } }
        public static bool UniversalChute { get { return T("universal_chute") > 0d; } }
        /// <summary>Black Hole: the vacuum swallows small red Static whole (pops it) while it runs.</summary>
        public static bool BlackHole { get { return T("black_hole") > 0d; } }
        /// <summary>Overcharge: at the combo cap, every hand pop sparks to the nearest Static of any color.</summary>
        public static bool Overcharge { get { return T("overcharge") > 0d; } }
        /// <summary>Off-color bits fed through the Universal Chute keep this share of their value.</summary>
        public static double UniversalValue { get { return Math.Min(1d, T("universal_value")); } }
        public static float ChuteCatchRadius { get { return B.sort.catchRadius * (UniversalChute ? 1.8f : 1f); } }

        // ---------- station ----------

        public static int CompressorCapacity { get { return Math.Max(1, (int)Math.Round(T("compressor_size"))); } }
        public static double CompressorMult { get { return T("compressor_mult"); } }
        public static float CrunchSpeed { get { return (float)(1d + T("crunch_speed")) * (OverclockActive ? 1.5f : 1f); } }
        public static double JackpotChance { get { return T("jackpot_chance"); } }
        public static double JackpotMult { get { return T("jackpot_mult"); } }
        public static bool OverclockActive { get { return T("overclock") > 0d && DayManager.I != null && DayManager.I.InShift && DayManager.I.TimeLeft <= B.days.overclockSeconds; } }

        public static int DroneCount
        {
            get { return Math.Min(B.drones.max + 3, (int)Math.Round(T("drone_count") + BuffAdd("extra_drones"))); }
        }

        /// <summary>Drones from the tree (without temporary mail/event drones).</summary>
        public static int PermanentDroneCount { get { return (int)Math.Round(T("drone_count")); } }

        public static int DroneTank { get { return Math.Max(1, (int)Math.Round(T("drone_tank"))); } }

        public static float DroneSpeedMult
        {
            get { return (float)(T("drone_speed") * BuffMult("drone_speed")) * (OverclockActive ? 1.5f : 1f); }
        }

        // ---------- signal ----------

        /// <summary>Gold Static: picked on night 1, or out on Day 3 (balance.json days.golden_from_day).</summary>
        public static bool GoldFound { get { return T("static_gold") > 0d || Day >= B.days.goldenFromDay; } }
        /// <summary>Mega and Burst: your second Static pick, then the other one with a later Antenna.</summary>
        public static bool MegaUnlocked { get { return T("static_mega") > 0d || Antenna >= B.days.bothStaticAntenna; } }
        public static bool BurstUnlocked { get { return T("static_burst") > 0d || Antenna >= B.days.bothStaticAntenna; } }

        // ---------- Prism (opened with Echoes, in the Deep Signal tree) ----------

        public static bool PrismUnlocked { get { return T("prism_unlock") > 0d; } }
        public static int PrismVisits { get { return 1 + (int)Math.Round(T("prism_visits")); } }
        public static float PrismSeconds { get { return B.prism.seconds + (float)T("prism_seconds"); } }
        public static int PrismBits { get { return Math.Max(2, B.prism.bitsPerLayer - (int)Math.Round(T("prism_soft"))); } }
        /// <summary>Prisms grow harder with every few Cores you have earned; the hardest ones hold 2 Cores.</summary>
        public static int PrismLayers
        {
            get
            {
                int earned = GameManager.I != null ? GameManager.I.PrismCoresEarned : 0;
                return Math.Min(B.prism.maxLayers, B.prism.layers + earned / Math.Max(1, B.prism.coresPerLayer));
            }
        }
        public static int PrismReward { get { return PrismLayers >= B.prism.maxLayers ? 2 : 1; } }

        /// <summary>Static colors that can show up today (red, blue, green). Their chutes are open.</summary>
        public static bool ColorUnlocked(BlobColor c)
        {
            foreach (BlobTypeDef t in B.blobs) if (t.id != "prism" && Palette.ParseColor(t.color) == c) return IsUnlocked(t);
            return true;
        }

        /// <summary>
        /// A mail deal that promises Gold Static ("tomorrow Gold is likelier") makes it appear even before
        /// Antenna 3, so the game never promises something the player cannot find.
        /// </summary>
        public static bool GoldPromisedByMail { get { return Mod("golden_mult", 1d) > 1.001d; } }

        public static bool GoldenUnlocked { get { return GoldFound || GoldPromisedByMail || BuffAdd("golden_chance") > 0d; } }

        public static float GoldenChance
        {
            get
            {
                if (!GoldenUnlocked) return 0f;
                double c = T("golden_chance") + BuffAdd("golden_chance");
                c *= 1d + T("golden_chance_pct");
                c *= Mod("golden_mult", 1d);
                if (DayManager.I != null && DayManager.I.Lucky) c *= B.days.luckyShiftGoldenMult;
                // Before Antenna 3 only the mail deal opens Gold: make sure one really shows up that day.
                if (!GoldFound && GoldPromisedByMail) c = Math.Max(c, B.days.questGoldenChance);
                return (float)Math.Min(0.5d, c);
            }
        }

        /// <summary>Resolves {goldx2} / {goldx3} / {nogold} in mail reply hints to words that are true right now.</summary>
        public static string ResolveHint(string hint)
        {
            if (string.IsNullOrEmpty(hint) || hint.IndexOf('{') < 0) return hint;
            bool known = GoldFound;
            hint = hint.Replace("{goldx2}", known ? "2x Gold" : "1 Gold Static");
            hint = hint.Replace("{goldx3}", known ? "3x Gold" : "1 Gold Static");
            hint = hint.Replace("{nogold}", "no Gold");
            return hint;
        }

        public static bool OpenChannel { get { return T("open_channel") > 0d; } }
        public static bool NightStorage { get { return T("night_storage") > 0d; } }
        /// <summary>Night Storage keeps this share of loose bits overnight, up to NightStorageCap.</summary>
        public static double NightStorageShare { get { return Math.Min(1d, T("night_storage")); } }
        public static int NightStorageCap { get { return (int)Math.Round(T("night_storage_cap")); } }
        public static double LuckyShiftChance { get { return Math.Min(1d, T("lucky_shift")); } }
        public static bool EventsNeverFail { get { return T("events_never_fail") > 0d; } }

        // ---------- multipliers ----------

        /// <summary>Product of every source that says "all Data": Antenna, Data Value, buffs, tomorrow's mail deal.</summary>
        public static double GlobalMult
        {
            get
            {
                double m = T("antenna_data_mult");
                m *= 1d + T("data_mult");
                m *= BuffMult("all_data");
                m *= Math.Min(1.5d, Mod("data_mult", 1d)); // mail deals: at most +50% all Data
                return m;
            }
        }

        public static double CrunchBuffMult { get { return BuffMult("crunch_payout") * BuffMult("sort_mult") * BuffMult("click_data"); } }

        public static double EventTimerMult { get { return 1d + T("event_timer_pct"); } }

        // ---------- technician skills ----------

        /// <summary>Your level in a skill branch: how many of its upgrades you own.</summary>
        public static int SkillLevel(string branch)
        {
            return SkillTree.I != null && !string.IsNullOrEmpty(branch) ? SkillTree.I.OwnedIn(branch) : 0;
        }

        /// <summary>Extra puzzle time from the matching skill: +10% per level, up to +60%.</summary>
        public static float SkillTimeBonus(string branch) { return Mathf.Min(0.6f, 0.1f * SkillLevel(branch)); }
        /// <summary>Every second level makes the puzzle itself easier (up to two steps).</summary>
        public static int SkillAssist(string branch) { return Mathf.Min(2, SkillLevel(branch) / 2); }

        /// <summary>Extra Cores for finishing a shift (Antenna VI) and for the first puzzle of a shift (Puzzle Savant).</summary>
        public static int ShiftCores { get { return 1 + (int)Math.Round(T("shift_cores")); } }
        public static int FirstPuzzleCores { get { return 1 + (int)Math.Round(T("first_puzzle_core")); } }

        /// <summary>Crunch bonus for mixing colors: 1 color x1, 2 colors, all 3 colors.</summary>
        public static double SpectrumMult(int colors)
        {
            double b = colors >= 3 ? B.compressor.spectrumThree : (colors == 2 ? B.compressor.spectrumTwo : 0d);
            return 1d + b * (1d + T("spectrum_bonus"));
        }

        public static double EventRewardMult { get { return 1d + T("event_reward_pct"); } }

        // ---------- blob values ----------

        public static bool IsUnlocked(BlobTypeDef t)
        {
            if (t.id == "prism" && !PrismUnlocked) return false;
            return Day >= t.unlockDay || (!string.IsNullOrEmpty(t.unlockStat) && T(t.unlockStat) > 0d);
        }

        /// <summary>Golden Static is worth 100x the best unlocked regular type (Prism excluded).</summary>
        public static double BestBlobValue
        {
            get
            {
                double best = 1d;
                foreach (BlobTypeDef t in B.blobs)
                {
                    if (t.id == "prism" || !IsUnlocked(t)) continue;
                    best = Math.Max(best, t.value);
                }
                return best * B.dataValueScale;
            }
        }

        public static double AverageSpawnValue
        {
            get
            {
                double wsum = 0d, vsum = 0d;
                foreach (BlobTypeDef t in B.blobs)
                {
                    if (!IsUnlocked(t)) continue;
                    wsum += t.weight;
                    vsum += t.weight * t.value;
                }
                double avg = wsum > 0 ? vsum / wsum : 1d;
                return avg * B.dataValueScale;
            }
        }
    }
}
