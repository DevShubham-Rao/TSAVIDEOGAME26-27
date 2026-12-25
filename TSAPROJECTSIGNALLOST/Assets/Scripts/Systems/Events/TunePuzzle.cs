using System.Collections;
using UnityEngine;

namespace SignalLost
{
    /// <summary>
    /// Tune the Dish: change your wave's height (amplitude) and number of waves (frequency) until it sits on top of the
    /// signal's wave.
    /// </summary>
    public class TunePuzzle : PuzzleEvent
    {
        private const int Steps = 5;
        private int amp, freq, goalAmp, goalFreq;
        private int solved, rounds;
        private bool busy;

        public TunePuzzle(EventDef def, EventOverlay ui) : base(def, ui) { }

        public override IEnumerator Play(float timeLimit)
        {
            rounds = (int)Def.Param("rounds", 2);
            UI.SetInstructions(Def.instructions);
            UI.CreateWaves(d => Turn(d, 0), d => Turn(0, d));
            Deal();
            yield return Countdown(timeLimit, () => solved >= rounds);
            Succeeded = solved >= rounds;
        }

        private void Deal()
        {
            busy = false;
            int pa = goalAmp, pf = goalFreq;
            do { goalAmp = Random.Range(1, Steps + 1); goalFreq = Random.Range(1, Steps + 1); } while (goalAmp == pa && goalFreq == pf);
            if (solved == 0)
            {
                do { amp = Random.Range(1, Steps + 1); } while (Mathf.Abs(amp - goalAmp) < 1);
                do { freq = Random.Range(1, Steps + 1); } while (Mathf.Abs(freq - goalFreq) < 1);
            }
            else if (amp == goalAmp && freq == goalFreq) amp = amp % Steps + 1;
            if (Assist > 0) amp = goalAmp == amp ? amp : goalAmp + (amp > goalAmp ? 1 : -1); // Signal skill: you start closer
            if (Assist > 0 && amp == goalAmp && freq == goalFreq) freq = freq % Steps + 1;
            Refresh();
        }

        private void Turn(int da, int df)
        {
            if (busy || solved >= rounds) return;
            amp = Mathf.Clamp(amp + da, 1, Steps);
            freq = Mathf.Clamp(freq + df, 1, Steps);
            AudioManager.Play("sort_ding", 0.6f + freq * 0.12f, 0.3f + amp * 0.08f);
            Refresh();
            if (amp != goalAmp || freq != goalFreq) return;
            solved++;
            busy = true;
            UI.WavesLocked();
            UI.SetCounter("LOCKED " + solved + " / " + rounds);
            AudioManager.Play("shield", 1.3f);
            if (solved < rounds) Juice.Run(DealAfter());
        }

        private IEnumerator DealAfter()
        {
            yield return Wait(0.6f);
            if (!Over) Deal();
        }

        private void Refresh()
        {
            UI.SetWaves(amp / (float)Steps, freq, goalAmp / (float)Steps, goalFreq);
            UI.SetCounter("LOCKED " + solved + " / " + rounds);
        }

        public override void BotStep()
        {
            if (amp != goalAmp) Turn(goalAmp > amp ? 1 : -1, 0);
            else if (freq != goalFreq) Turn(0, goalFreq > freq ? 1 : -1);
        }
    }
}
