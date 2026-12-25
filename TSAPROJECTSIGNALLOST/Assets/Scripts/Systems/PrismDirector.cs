using System.Collections.Generic;
using UnityEngine;

namespace SignalLost
{
    /// <summary>
    /// The Prism. Once a shift a crystal drifts in and asks for colors, one layer at a time: sort those bits by
    /// hand and the layer cracks. Crack every layer before it leaves and it drops a Prism Core. It cannot be
    /// clicked and never pays Data. Prism Cores fuse A-or-B upgrades (see <see cref="SkillTree.Fuse"/>).
    /// </summary>
    public class PrismDirector : MonoBehaviour
    {
        public static PrismDirector I { get; private set; }

        public readonly List<BlobColor> Code = new List<BlobColor>();
        public int Layer { get; private set; }
        public int Got { get; private set; }
        public int Need { get; private set; }
        public float TimeLeft { get; private set; }
        public float TimeTotal { get; private set; }
        public bool Active { get { return prism != null && prism.gameObject.activeInHierarchy && prism.Serial == serial; } }
        public BlobColor Wanted { get { return Code[Mathf.Clamp(Layer, 0, Code.Count - 1)]; } }
        public Blob Prism { get { return Active ? prism : null; } }

        private Blob prism;
        private int serial;
        private int visits;
        private readonly List<Transform> gems = new List<Transform>();
        private MaterialPropertyBlock mpb;

        private void Awake()
        {
            I = this;
            mpb = new MaterialPropertyBlock();
        }

        private void OnEnable()
        {
            EventBus.DayStarted += OnDayStarted;
            EventBus.DayEnded += OnDayEnded;
            EventBus.ReturnedToMenu += Clear;
        }

        private void OnDisable()
        {
            EventBus.DayStarted -= OnDayStarted;
            EventBus.DayEnded -= OnDayEnded;
            EventBus.ReturnedToMenu -= Clear;
        }

        private void OnDayStarted(int day)
        {
            visits = 0;
            Clear();
        }

        private void OnDayEnded(int day) { Clear(); }

        private void Clear()
        {
            if (Active) BlobSpawner.I.Despawn(prism);
            prism = null;
            foreach (Transform g in gems) if (g != null) g.gameObject.SetActive(false);
        }

        private static List<BlobColor> OpenColors()
        {
            List<BlobColor> open = new List<BlobColor>();
            foreach (BlobColor c in new[] { BlobColor.Red, BlobColor.Blue, BlobColor.Green }) if (GameStats.ColorUnlocked(c)) open.Add(c);
            return open;
        }

        private void Update()
        {
            DayManager d = DayManager.I;
            if (d == null || GameManager.I == null || GameManager.I.State != GameState.Playing) return;
            bool puzzle = EventDirector.I != null && EventDirector.I.Running;
            if (prism != null)
            {
                if (!Active) { Clear(); return; }
                if (!puzzle) TimeLeft -= Time.deltaTime;
                PlaceGems();
                if (TimeLeft <= 0f) Leave();
                return;
            }
            if (!d.InShift || puzzle || !GameStats.PrismUnlocked || visits >= GameStats.PrismVisits) return;
            if (TutorialDirector.I != null && TutorialDirector.I.GuidedActive) return;
            // Visits are spread over the shift: 1 comes a third in, 2 come at a fifth and three fifths.
            float at = (visits + 0.33f) / Mathf.Max(1, GameStats.PrismVisits) * d.ShiftLength;
            if (d.ShiftLength - d.TimeLeft >= at && d.TimeLeft > 12f) Arrive();
        }

        /// <summary>A Prism drifts in with a fresh color code.</summary>
        public void Arrive()
        {
            List<BlobColor> open = OpenColors();
            BlobTypeDef type = BlobSpawner.I.TypeForColor(BlobColor.Prism);
            if (open.Count < 2 || type == null || Active) return;
            visits++;
            Code.Clear();
            int layers = GameStats.PrismLayers;
            for (int i = 0; i < layers; i++)
            {
                List<BlobColor> next = new List<BlobColor>(open);
                if (i > 0) next.Remove(Code[i - 1]);
                Code.Add(next[Random.Range(0, next.Count)]);
            }
            Layer = 0;
            Got = 0;
            Need = GameStats.PrismBits;
            TimeTotal = TimeLeft = GameStats.PrismSeconds;
            prism = BlobSpawner.I.Spawn(type, BlobColor.Prism, false, false, Balance.B.prism.scale, 1, 0d, BlobSpawner.I.ViewCenter + new Vector3(Random.Range(-2f, 2f), 0f, 2.2f));
            if (prism == null) return;
            serial = prism.Serial;
            prism.EventBlob = true;
            prism.Wanted = Wanted;
            AudioManager.Play("prism_in");
            VFXPlayer.Shockwave(prism.Position, 3f, Color.white);
            VFXPlayer.Confetti(prism.Position, 24);
            if (HUD.I != null) HUD.I.ShowPrism();
        }

        /// <summary>A bit the player sorted by hand. Gold counts as any color.</summary>
        public void NotifySorted(Blob b, Vector3 from)
        {
            if (!Active || (b.Color != Wanted && b.Color != BlobColor.Gold)) return;
            Got++;
            Color c = Palette.ForBlob(Wanted);
            VFXPlayer.Beam(from, prism.Position, c);
            prism.Flash(0.7f);
            AudioManager.Play("sort_ding", 1.2f + 0.12f * Got, 0.8f);
            if (Got < Need) return;

            Got = 0;
            Layer++;
            VFXPlayer.Pop(prism.Position, c, 34);
            VFXPlayer.Shockwave(prism.Position, 2.4f, c);
            Juice.Shake(0.12f, 0.2f);
            AudioManager.Play("prism_crack", 0.9f + 0.12f * Layer);
            if (Layer < Code.Count) prism.Wanted = Wanted;
            else Break();
        }

        private void Break()
        {
            int n = GameStats.PrismReward;
            Vector3 pos = prism.Position;
            bool first = GameManager.I.PrismCoresEarned == 0;
            Clear();
            DayManager.I.AwardPrismCores(n);
            Juice.Hitstop(0.12f);
            Juice.Shake(0.3f, 0.45f);
            foreach (BlobColor c in OpenColors()) VFXPlayer.Pop(pos, Palette.ForBlob(c), 40);
            VFXPlayer.Confetti(pos, 120);
            VFXPlayer.Shockwave(pos, 5f, Color.white);
            AudioManager.Play("prism_core");
            Juice.FloatText(pos + Vector3.up * 0.8f, "+" + n + " PRISM CORE" + (n == 1 ? "" : "S"), Color.white, 2.2f);
            if (HUD.I != null) HUD.I.PrismWon(n, first);
        }

        private void Leave()
        {
            VFXPlayer.Sparkle(prism.Position, 20, Color.white);
            AudioManager.Play("whoosh", 0.7f, 0.6f);
            Clear();
            if (HUD.I != null) HUD.I.Toast("THE PRISM LEFT", Palette.TextSoft);
        }

        /// <summary>The color code floats over the crystal: one gem per layer still to crack, the next one biggest.</summary>
        private void PlaceGems()
        {
            Camera cam = GameManager.I.Cam;
            if (cam == null) return;
            while (gems.Count < Code.Count) gems.Add(MakeGem());
            Vector3 right = cam.transform.right;
            Vector3 top = prism.Position + Vector3.up * (prism.Radius * 2.6f + 0.35f);
            for (int i = 0; i < gems.Count; i++)
            {
                bool show = i < Code.Count && i >= Layer;
                if (gems[i].gameObject.activeSelf != show) gems[i].gameObject.SetActive(show);
                if (!show) continue;
                bool now = i == Layer;
                gems[i].position = top + right * ((i - (Code.Count - 1) * 0.5f) * 0.55f);
                gems[i].localScale = Vector3.one * (now ? 0.36f + 0.05f * Mathf.Sin(Time.time * 7f) : 0.22f);
                Renderer r = gems[i].GetComponent<Renderer>();
                r.GetPropertyBlock(mpb);
                mpb.SetColor("_BaseColor", Palette.ForBlob(Code[i]));
                mpb.SetFloat("_Mode", 1f);
                mpb.SetFloat("_Phase", i);
                mpb.SetFloat("_EmissionStrength", now ? 4.5f : 1.6f);
                r.SetPropertyBlock(mpb);
            }
        }

        private Transform MakeGem()
        {
            GameObject g = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            g.name = "PrismGem";
            Destroy(g.GetComponent<Collider>());
            g.transform.SetParent(transform, false);
            Renderer r = g.GetComponent<Renderer>();
            r.sharedMaterial = GameManager.I.Assets.blobMaterial;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return g.transform;
        }
    }
}
