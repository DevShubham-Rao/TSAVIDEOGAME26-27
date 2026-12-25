using System;
using System.Collections;
using UnityEngine;

namespace SignalLost
{
    /// <summary>
    /// Base for a 5 to 10 second puzzle event. Events always reward and never punish:
    /// failing just means a smaller reward. Subclasses are picked by EventDef.puzzle.
    /// </summary>
    public abstract class PuzzleEvent
    {
        protected readonly EventDef Def;
        protected readonly EventOverlay UI;

        public bool Succeeded { get; protected set; }

        /// <summary>
        /// Automated playtest bot only: ends the puzzle early with this result (the bot "plays" the puzzle
        /// with a human-like success rate instead of clicking UI). Null in normal play.
        /// </summary>
        public bool? BotResult { get; private set; }

        public void BotFinish(bool success)
        {
            BotResult = success;
        }

        /// <summary>Automated playtest only: makes one correct move through the same code the buttons use.</summary>
        public virtual void BotStep() { }

        /// <summary>Played with the Static itself (sorting, popping), so the world keeps moving.</summary>
        public virtual bool UsesWorld { get { return false; } }

        /// <summary>Puzzle time this frame. It keeps running while the world is frozen, but not in the pause menu.</summary>
        public static float DeltaTime
        {
            get
            {
                if (EventDirector.I == null || !EventDirector.I.WorldFrozen) return Time.deltaTime;
                return CoroutineHost.Paused ? 0f : Mathf.Min(Time.unscaledDeltaTime, Time.maximumDeltaTime) * CoroutineHost.SpeedMultiplier;
            }
        }

        public static IEnumerator Wait(float seconds)
        {
            for (float t = 0f; t < seconds; t += DeltaTime) yield return null;
        }

        /// <summary>The time ran out or the puzzle was solved: late callbacks must not touch the screen.</summary>
        protected bool Over { get; private set; }

        /// <summary>0 to 2 steps easier, from the matching skill branch.</summary>
        protected int Assist { get { return GameStats.SkillAssist(Def.skill); } }

        protected PuzzleEvent(EventDef def, EventOverlay ui)
        {
            Def = def;
            UI = ui;
        }

        public static PuzzleEvent Create(EventDef def, EventOverlay ui)
        {
            switch (def.puzzle)
            {
                case "mash": return new MashPuzzle(def, ui);
                case "sequence": return new SequencePuzzle(def, ui);
                case "patch": return new PatchPuzzle(def, ui);
                case "rush": return new RushPuzzle(def, ui);
                case "swarm": return new SwarmPuzzle(def, ui);
                case "decode": return new DecodePuzzle(def, ui);
                case "tune": return new TunePuzzle(def, ui);
                default:
                    Debug.LogWarning("[Events] Unknown puzzle type '" + def.puzzle + "' for " + def.id + "; using mash.");
                    return new MashPuzzle(def, ui);
            }
        }

        /// <summary>Called while the warning banner is up (alarm, sparks, flashes).</summary>
        public virtual void OnWarning() { }

        public abstract IEnumerator Play(float timeLimit);

        public virtual void Cleanup() { }

        public virtual void OnSorted(Blob b) { }

        /// <summary>Ticks the timer bar until done() returns true or the time runs out.</summary>
        protected IEnumerator Countdown(float limit, Func<bool> done, Action tick = null)
        {
            float t = limit;
            while (t > 0f && !done() && !BotResult.HasValue)
            {
                t -= DeltaTime;
                if (UI != null) UI.SetTimer(Mathf.Clamp01(t / limit), t);
                if (tick != null) tick();
                yield return null;
            }
            Over = true;
            if (UI != null) UI.SetTimer(Mathf.Clamp01(t / limit), Mathf.Max(0f, t));
        }
    }
}
