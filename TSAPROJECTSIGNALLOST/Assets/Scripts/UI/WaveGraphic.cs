using UnityEngine;
using UnityEngine.UI;

namespace SignalLost
{
    /// <summary>A scrolling sine wave drawn as a UI ribbon (the Tune the Dish puzzle).</summary>
    [RequireComponent(typeof(CanvasRenderer))]
    public class WaveGraphic : MaskableGraphic
    {
        private const int Segments = 96;
        public float Thickness = 10f;
        private float amp, freq, wantAmp, wantFreq;

        /// <summary>amplitude 0..1 of half the height; frequency = full waves across the width.</summary>
        public void Set(float amplitude, float frequency, bool snap)
        {
            wantAmp = amplitude;
            wantFreq = frequency;
            if (snap) { amp = wantAmp; freq = wantFreq; }
            SetVerticesDirty();
        }

        private void Update()
        {
            float k = 1f - Mathf.Exp(-14f * Time.unscaledDeltaTime);
            amp = Mathf.Lerp(amp, wantAmp, k);
            freq = Mathf.Lerp(freq, wantFreq, k);
            SetVerticesDirty(); // both waves share the same clock, so matching settings overlap exactly
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            Rect r = rectTransform.rect;
            float phase = Time.unscaledTime * 2.2f;
            for (int i = 0; i <= Segments; i++)
            {
                // Neighboring pieces share vertices, so a see-through wave has no seams.
                Vector2 p = Point(r, phase, i), n = (Point(r, phase, i + 1) - Point(r, phase, i - 1)).normalized * Thickness * 0.5f;
                n = new Vector2(-n.y, n.x);
                vh.AddVert(p - n, color, Vector2.zero);
                vh.AddVert(p + n, color, Vector2.zero);
                if (i == 0) continue;
                int v = i * 2;
                vh.AddTriangle(v - 2, v - 1, v + 1);
                vh.AddTriangle(v - 2, v + 1, v);
            }
        }

        private Vector2 Point(Rect r, float phase, int i)
        {
            float t = i / (float)Segments;
            return new Vector2(r.xMin + t * r.width, r.center.y + Mathf.Sin(t * freq * Mathf.PI * 2f + phase) * amp * (r.height * 0.5f - Thickness));
        }
    }
}
