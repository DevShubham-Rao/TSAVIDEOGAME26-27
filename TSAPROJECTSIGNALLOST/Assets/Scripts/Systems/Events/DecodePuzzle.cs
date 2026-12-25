using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace SignalLost
{
    /// <summary>
    /// Decode: the Static sends a squeezed message such as "3 triangles, 2 circles"; pick the full message it
    /// stands for. This is run-length encoding, the simplest real compression. A wrong pick deals a new message.
    /// </summary>
    public class DecodePuzzle : PuzzleEvent
    {
        private static readonly char[] Shapes = { SymbolText.Triangle, SymbolText.Circle, SymbolText.Star };
        private int solved;
        private int rounds;
        private int answer;
        private bool busy;

        public DecodePuzzle(EventDef def, EventOverlay ui) : base(def, ui) { }

        public override IEnumerator Play(float timeLimit)
        {
            rounds = (int)Def.Param("rounds", 3);
            UI.SetInstructions(Def.instructions);
            Deal();
            yield return Countdown(timeLimit, () => solved >= rounds);
            Succeeded = solved >= rounds;
        }

        /// <summary>Runs as (shape, count) pairs written out in full: 3 triangles then 1 star.</summary>
        private static string Full(List<int> shape, List<int> count)
        {
            string s = "";
            for (int i = 0; i < shape.Count; i++) s += new string(Shapes[shape[i]], count[i]);
            return s;
        }

        private void Deal()
        {
            busy = false;
            int runs = solved == 0 ? 2 : 3; // the first one teaches the idea
            List<int> shape = new List<int>(), count = new List<int>();
            for (int i = 0; i < runs; i++)
            {
                int s;
                do { s = Random.Range(0, Shapes.Length); } while (i > 0 && s == shape[i - 1]);
                shape.Add(s);
                count.Add(Random.Range(1, 4));
            }
            // Two runs with equal counts of the same length would make the "swapped" wrong answer pointless, so vary them.
            if (count[0] == count[1]) count[1] = count[1] % 3 + 1;

            string code = "";
            for (int i = 0; i < runs; i++) code += (i > 0 ? " " : "") + count[i] + Shapes[shape[i]];

            string right = Full(shape, count);
            List<string> options = new List<string> { right };
            int want = Assist > 0 ? 2 : 3; // Signal skill: one wrong answer is already crossed out
            for (int guard = 0; options.Count < want && guard < 60; guard++)
            {
                List<int> c = new List<int>(count), sh = new List<int>(shape);
                if (guard % 2 == 0)
                {
                    int i = Random.Range(0, runs), j = (i + 1) % runs;
                    int t = c[i]; c[i] = c[j]; c[j] = t;
                }
                else
                {
                    int i = Random.Range(0, runs);
                    c[i] = c[i] == 3 ? 2 : c[i] + 1;
                }
                string o = Full(sh, c);
                if (!options.Contains(o)) options.Add(o);
            }
            for (int i = options.Count - 1; i > 0; i--)
            {
                int j = Random.Range(0, i + 1);
                string t = options[i]; options[i] = options[j]; options[j] = t;
            }
            answer = options.IndexOf(right);
            UI.SetCounter("MESSAGE " + (solved + 1) + " / " + rounds);
            UI.ShowDecode(code, options, Pick);
        }

        private void Pick(int i)
        {
            if (busy || solved >= rounds) return;
            busy = true;
            bool ok = i == answer;
            UI.MarkChoice(answer, Palette.Green);
            if (!ok) UI.MarkChoice(i, Palette.Red);
            AudioManager.Play(ok ? "sort_ding" : "boop", ok ? 1f + solved * 0.15f : 1f);
            if (ok) solved++;
            if (solved < rounds) Juice.Run(DealAfter(ok ? 0.35f : 1f));
        }

        private IEnumerator DealAfter(float s)
        {
            yield return Wait(s);
            if (!Over) Deal();
        }

        public override void BotStep() { Pick(answer); }
    }
}
