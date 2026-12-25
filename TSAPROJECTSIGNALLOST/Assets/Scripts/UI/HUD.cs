using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SignalLost
{
    /// <summary>
    /// Edge HUD: Data counter (with today's earnings) top center, Day badge + shift clock + Signal top left,
    /// pause + buffs top right, combo meter on the left edge, Compressor gauge in the world. Mail and the
    /// skill tree live on the end-of-day screen, so they have no HUD buttons (mail shows only in the finale).
    /// </summary>
    public class HUD : MonoBehaviour
    {
        public static HUD I { get; private set; }

        private RectTransform root;
        private RectTransform counterBlock;
        private TextMeshProUGUI dataText;
        private TextMeshProUGUI perSecText;
        private RectTransform coinIcon;
        private Image coinSparkle;
        private TextMeshProUGUI levelText;
        private Image levelBadge;
        private Image xpFill;
        private TextMeshProUGUI xpLabel;
        private Image signalFill;
        private TextMeshProUGUI signalLabel;
        private RectTransform comboBlock;
        private Image comboFill;
        private Image comboBg;
        private TextMeshProUGUI comboMultText;
        private TextMeshProUGUI comboCountText;
        private Button pauseButton;
        private RectTransform topLeft;
        private CanvasGroup hudGroup;
        private readonly List<SlideItem> slideItems = new List<SlideItem>();
        private bool hudShown = true;
        private Coroutine slideRoutine;

        private class SlideItem
        {
            public RectTransform Rect;
            public Vector2 Base;
            public Vector2 HiddenOffset;
        }

        /// <summary>Screen-space targets for the tutorial spotlight.</summary>
        public RectTransform MailButtonRect { get { return mailButton != null ? (RectTransform)mailButton.transform : null; } }
        public RectTransform GoalRect { get { return goalCard; } }
        public RectTransform ClockRect { get { return xpFill != null ? (RectTransform)xpFill.transform.parent : null; } }
        public RectTransform PauseButtonRect { get { return pauseButton != null ? (RectTransform)pauseButton.transform : null; } }
        private Button mailButton;
        private Image mailBadge;
        private TextMeshProUGUI mailBadgeText;
        private RectTransform buffRow;
        private RectTransform compressorGauge;
        private Image compressorFill;
        private TextMeshProUGUI compressorText;
        private TextMeshProUGUI milestoneText;
        private Image screenTint;
        private bool wasCapped;
        private int lastQuarter;
        private TextMeshProUGUI toastText;
        private RectTransform goalCard;
        private TextMeshProUGUI goalText, goalCount, nextText;
        private Image goalFill;
        private bool goalWasMet;
        private int shownCores = -1;
        private readonly Image[] spectrumDots = new Image[3];
        private static readonly BlobColor[] SpectrumColors = { BlobColor.Red, BlobColor.Blue, BlobColor.Green };
        private TextMeshProUGUI finaleHint;
        private RectTransform prismCard;
        private CanvasGroup prismGroup;
        private TextMeshProUGUI prismText, prismCount;
        private Image prismTimer;
        private readonly Image[] prismLayers = new Image[5];

        private double displayed;
        private double tweenFrom;
        private double tweenTo;
        private float tweenT = 1f;
        private float perSecTimer;
        private float lastBump;
        private readonly List<BuffIconView> buffViews = new List<BuffIconView>();
        private Coroutine toastRoutine;
        private Coroutine milestoneRoutine;

        private class BuffIconView
        {
            public RectTransform Root;
            public Image Ring;
            public Image Icon;
            public TextMeshProUGUI Label;
            public ActiveBuff Buff;
        }

        public Vector2 CoinTargetScreen
        {
            get
            {
                if (coinIcon == null) return new Vector2(Screen.width * 0.5f, Screen.height * 0.92f);
                return RectTransformUtility.WorldToScreenPoint(null, coinIcon.position);
            }
        }

        private void Awake()
        {
            I = this;
            root = (RectTransform)transform;
            hudGroup = UIFactory.Group(gameObject);
            Build();
            RegisterSlides();
            SetShown(false, true);
        }

        private void OnEnable()
        {
            EventBus.CoinLanded += OnCoinLanded;
            EventBus.DataSpent += OnDataSpent;
            EventBus.ComboMilestone += OnMilestone;
            EventBus.Crunched += OnCrunchFlash;
            EventBus.BuffsChanged += RebuildBuffs;
            EventBus.MailReceived += OnMail;
            EventBus.InboxChanged += RefreshMail;
            EventBus.GoldenPopped += OnGolden;
            EventBus.DayStarted += OnDayStarted;
            EventBus.GameReady += OnReady;
            EventBus.GameplayStarted += OnGameplayStarted;
            EventBus.ReturnedToMenu += OnReturnedToMenu;
        }

        private void OnDisable()
        {
            EventBus.CoinLanded -= OnCoinLanded;
            EventBus.DataSpent -= OnDataSpent;
            EventBus.ComboMilestone -= OnMilestone;
            EventBus.Crunched -= OnCrunchFlash;
            EventBus.BuffsChanged -= RebuildBuffs;
            EventBus.MailReceived -= OnMail;
            EventBus.InboxChanged -= RefreshMail;
            EventBus.GoldenPopped -= OnGolden;
            EventBus.DayStarted -= OnDayStarted;
            EventBus.GameReady -= OnReady;
            EventBus.GameplayStarted -= OnGameplayStarted;
            EventBus.ReturnedToMenu -= OnReturnedToMenu;
        }

        private void OnGameplayStarted()
        {
            // The intro cutscene (or a resumed end-of-day screen) keeps the HUD hidden.
            if ((CutscenePlayer.I != null && CutscenePlayer.I.IsPlaying) || (EndOfDayScreen.I != null && EndOfDayScreen.I.IsOpen)) return;
            SetShown(true, false);
        }

        private void OnReturnedToMenu()
        {
            SetShown(false, false);
        }

        private void RegisterSlides()
        {
            AddSlide(counterBlock, new Vector2(0f, 320f));
            AddSlide(prismCard, new Vector2(0f, 420f));
            AddSlide(topLeft, new Vector2(-760f, 0f));
            AddSlide(goalCard, new Vector2(760f, 0f));
            AddSlide((RectTransform)pauseButton.transform, new Vector2(0f, 240f));
            AddSlide((RectTransform)mailButton.transform, new Vector2(0f, 240f));
            AddSlide(buffRow, new Vector2(760f, 0f));
            AddSlide(comboBlock, new Vector2(-320f, 0f));
        }

        private void AddSlide(RectTransform rt, Vector2 offset)
        {
            if (rt == null) return;
            slideItems.Add(new SlideItem { Rect = rt, Base = rt.anchoredPosition, HiddenOffset = offset });
        }

        /// <summary>Slides the HUD in from (or out to) the screen edges. Hidden behind the main menu.</summary>
        public void SetShown(bool show, bool instant)
        {
            if (hudShown == show && !instant) return;
            hudShown = show;
            hudGroup.blocksRaycasts = show;
            hudGroup.interactable = show;
            if (slideRoutine != null) Juice.Stop(slideRoutine);
            if (instant)
            {
                foreach (SlideItem s in slideItems) s.Rect.anchoredPosition = s.Base + (show ? Vector2.zero : s.HiddenOffset);
                hudGroup.alpha = show ? 1f : 0f;
                return;
            }
            slideRoutine = Juice.Run(Slide(show));
        }

        private System.Collections.IEnumerator Slide(bool show)
        {
            float d = Balance.B != null ? Balance.B.menu.hudSlideSeconds : 0.5f;
            float t = 0f;
            if (show) hudGroup.alpha = 1f;
            while (t < d)
            {
                t += Time.unscaledDeltaTime;
                for (int i = 0; i < slideItems.Count; i++)
                {
                    SlideItem s = slideItems[i];
                    float k = Mathf.Clamp01((t - i * 0.03f) / Mathf.Max(0.05f, d - 0.18f));
                    float e = show ? 1f - Juice.EaseOutBack(k) : k * k;
                    s.Rect.anchoredPosition = s.Base + s.HiddenOffset * e;
                }
                yield return null;
            }
            foreach (SlideItem s in slideItems) s.Rect.anchoredPosition = s.Base + (show ? Vector2.zero : s.HiddenOffset);
            if (!show) hudGroup.alpha = 0f;
        }

        // ---------------- build ----------------

        private void Build()
        {
            // Screen tint for combo milestones / golden flashes (never blocks clicks).
            screenTint = UIFactory.Image(root, "ScreenTint", UISprites.Vignette, new Color(1f, 1f, 1f, 0f), false);
            UIFactory.Stretch(screenTint.rectTransform);

            // Top center: Data counter.
            counterBlock = UIFactory.Place(UIFactory.Rect("DataCounter", root), UIFactory.TopCenter, UIFactory.TopCenter, new Vector2(0f, -10f), new Vector2(900f, 170f));
            // Soft shade, so the big number stays readable over bright Static.
            Image glow = UIFactory.Image(counterBlock, "Shade", UISprites.Glow, Palette.WithAlpha(Palette.Ink, 0.7f), false);
            UIFactory.Place(glow.rectTransform, UIFactory.Center, UIFactory.Center, new Vector2(0f, 10f), new Vector2(900f, 240f));
            Image coin = UIFactory.Icon(counterBlock, "coin", Palette.Gold, 78f);
            coinIcon = coin.rectTransform;
            UIFactory.Place(coinIcon, UIFactory.TopCenter, UIFactory.Center, new Vector2(-330f, -62f), new Vector2(78f, 78f));
            coinSparkle = UIFactory.Image(coinIcon, "Sparkle", UISprites.Star, new Color(1f, 1f, 1f, 0f), false);
            UIFactory.Place(coinSparkle.rectTransform, UIFactory.Center, UIFactory.Center, new Vector2(22f, 22f), new Vector2(34f, 34f));
            dataText = UIFactory.Heading(counterBlock, "Data", "0", 96f, Color.white);
            UIFactory.Place(dataText.rectTransform, UIFactory.TopCenter, UIFactory.TopCenter, new Vector2(20f, -4f), new Vector2(700f, 120f));
            dataText.enableWordWrapping = false;
            perSecText = UIFactory.Text(counterBlock, "PerSec", "0 / sec", 30f, Palette.TextSoft);
            UIFactory.Place(perSecText.rectTransform, UIFactory.TopCenter, UIFactory.TopCenter, new Vector2(20f, -116f), new Vector2(600f, 44f));

            // Top left: Day badge, shift clock, Signal bar.
            RectTransform tl = UIFactory.Place(UIFactory.Rect("TopLeft", root), UIFactory.TopLeft, UIFactory.TopLeft, new Vector2(24f, -20f), new Vector2(620f, 150f));
            topLeft = tl;
            // Glass card behind the day badge and bars so they stay readable over the planet.
            Image tlCard = UIFactory.Panel(tl, "Card", CardFill, null, false);
            UIFactory.Place(tlCard.rectTransform, UIFactory.TopLeft, UIFactory.TopLeft, new Vector2(-12f, 12f), new Vector2(518f, 148f));
            levelBadge = UIFactory.Image(tl, "LevelBadge", UISprites.HexFill, Palette.Raised, false);
            UIFactory.Place(levelBadge.rectTransform, UIFactory.TopLeft, UIFactory.TopLeft, Vector2.zero, new Vector2(124f, 124f));
            Image badgeRim = UIFactory.Image(levelBadge.transform, "Rim", UISprites.HexOutline, Palette.Accent, false);
            UIFactory.Stretch(badgeRim.rectTransform);
            TextMeshProUGUI lvSmall = UIFactory.Text(levelBadge.transform, "Lv", "DAY", 18f, Palette.TextSoft);
            UIFactory.Place(lvSmall.rectTransform, UIFactory.Center, UIFactory.Center, new Vector2(0f, 26f), new Vector2(110f, 26f));
            levelText = UIFactory.Heading(levelBadge.transform, "Level", "1", 54f, Color.white);
            UIFactory.Place(levelText.rectTransform, UIFactory.Center, UIFactory.Center, new Vector2(0f, -10f), new Vector2(110f, 64f));

            Image xpBar = UIFactory.Bar(tl, "ShiftClock", Palette.Accent, out xpFill);
            UIFactory.Place(xpBar.rectTransform, UIFactory.TopLeft, UIFactory.TopLeft, new Vector2(140f, -22f), new Vector2(340f, 24f));
            xpLabel = UIFactory.Text(tl, "ShiftLabel", "SHIFT", 22f, Color.white, TextAlignmentOptions.Left);
            UIFactory.Place(xpLabel.rectTransform, UIFactory.TopLeft, UIFactory.TopLeft, new Vector2(142f, 6f), new Vector2(340f, 26f));
            Image sigBar = UIFactory.Bar(tl, "SignalBar", Palette.Cyan, out signalFill);
            UIFactory.Place(sigBar.rectTransform, UIFactory.TopLeft, UIFactory.TopLeft, new Vector2(140f, -84f), new Vector2(340f, 24f));
            signalLabel = UIFactory.Text(tl, "SignalLabel", "SIGNAL STRENGTH 0%", 22f, Color.white, TextAlignmentOptions.Left);
            UIFactory.Place(signalLabel.rectTransform, UIFactory.TopLeft, UIFactory.TopLeft, new Vector2(142f, -56f), new Vector2(340f, 26f));

            // Right side, clear of Hale's comms box: today's goal, and the next step toward winning.
            goalCard = UIFactory.Place(UIFactory.Rect("Goal", root), UIFactory.TopRight, UIFactory.TopRight, new Vector2(-24f, -132f), new Vector2(518f, 130f));
            Image gCard = UIFactory.Panel(goalCard, "Card", CardFill, null, false);
            UIFactory.Stretch(gCard.rectTransform);
            goalText = UIFactory.Text(goalCard, "Goal", "", 24f, Color.white, TextAlignmentOptions.Left);
            UIFactory.Place(goalText.rectTransform, UIFactory.TopLeft, UIFactory.TopLeft, new Vector2(16f, -8f), new Vector2(272f, 32f));
            FitLine(goalText);
            goalCount = UIFactory.Text(goalCard, "Count", "", 24f, Color.white, TextAlignmentOptions.Right);
            UIFactory.Place(goalCount.rectTransform, UIFactory.TopRight, UIFactory.TopRight, new Vector2(-16f, -8f), new Vector2(206f, 32f));
            FitLine(goalCount);
            Image gBar = UIFactory.Bar(goalCard, "Bar", Palette.Accent, out goalFill);
            UIFactory.Place(gBar.rectTransform, UIFactory.TopLeft, UIFactory.TopLeft, new Vector2(16f, -44f), new Vector2(486f, 14f));
            nextText = UIFactory.Text(goalCard, "Next", "", 21f, Palette.TextSoft, TextAlignmentOptions.TopLeft);
            UIFactory.Place(nextText.rectTransform, UIFactory.TopLeft, UIFactory.TopLeft, new Vector2(16f, -68f), new Vector2(490f, 48f));
            nextText.enableWordWrapping = false;

            // Under the Data counter: what the Prism wants next, and how long it stays.
            prismCard = UIFactory.Place(UIFactory.Rect("PrismCard", root), UIFactory.TopCenter, UIFactory.TopCenter, new Vector2(0f, -178f), new Vector2(480f, 96f));
            prismGroup = UIFactory.Group(prismCard.gameObject);
            prismGroup.alpha = 0f;
            prismGroup.blocksRaycasts = false;
            UIFactory.Stretch(UIFactory.Panel(prismCard, "Card", Palette.Ink, Color.white, false).rectTransform);
            Image prismIcon = UIFactory.Icon(prismCard, "prism", Color.white, 76f);
            UIFactory.Place(prismIcon.rectTransform, UIFactory.MidLeft, UIFactory.MidLeft, new Vector2(10f, 0f), new Vector2(76f, 76f));
            prismText = UIFactory.Heading(prismCard, "Want", "", 32f, Color.white, TextAlignmentOptions.Left);
            UIFactory.Place(prismText.rectTransform, UIFactory.TopLeft, UIFactory.TopLeft, new Vector2(96f, -8f), new Vector2(260f, 40f));
            prismCount = UIFactory.Heading(prismCard, "Count", "", 32f, Color.white, TextAlignmentOptions.Right);
            UIFactory.Place(prismCount.rectTransform, UIFactory.TopRight, UIFactory.TopRight, new Vector2(-18f, -8f), new Vector2(140f, 40f));
            for (int i = 0; i < prismLayers.Length; i++)
            {
                prismLayers[i] = UIFactory.Image(prismCard, "Layer" + i, UISprites.HexFill, Color.white, false);
                UIFactory.Place(prismLayers[i].rectTransform, UIFactory.TopLeft, UIFactory.Center, new Vector2(108f + i * 30f, -62f), new Vector2(24f, 24f));
            }
            Image pBar = UIFactory.Bar(prismCard, "Timer", Palette.Paper, out prismTimer);
            UIFactory.Place(pBar.rectTransform, UIFactory.BottomRight, UIFactory.BottomRight, new Vector2(-18f, 26f), new Vector2(190f, 14f));

            // Top right: pause button (Settings live in the pause menu), mail, buffs.
            pauseButton = UIFactory.IconButton(root, "Pause", "pause", 76f, () => { if (PauseMenu.I != null) PauseMenu.I.Open(); }, Palette.TextSoft);
            UIFactory.Place((RectTransform)pauseButton.transform, UIFactory.TopRight, UIFactory.TopRight, new Vector2(-24f, -24f), new Vector2(76f, 76f));
            TextMeshProUGUI pauseKey = UIFactory.Text(pauseButton.transform, "Key", "P", 18f, Palette.TextSoft);
            UIFactory.Place(pauseKey.rectTransform, UIFactory.BottomCenter, UIFactory.TopCenter, new Vector2(0f, -2f), new Vector2(60f, 24f));
            mailButton = UIFactory.IconButton(root, "Mail", "mail", 92f, () => { if (MailUI.I != null) MailUI.I.Toggle(); }, Palette.Line);
            UIFactory.Place((RectTransform)mailButton.transform, UIFactory.TopRight, UIFactory.TopRight, new Vector2(-116f, -18f), new Vector2(92f, 88f));
            TextMeshProUGUI mailKey = UIFactory.Text(mailButton.transform, "Key", "M", 18f, Palette.TextSoft);
            UIFactory.Place(mailKey.rectTransform, UIFactory.BottomCenter, UIFactory.TopCenter, new Vector2(0f, -2f), new Vector2(60f, 24f));
            mailBadge = UIFactory.Image(mailButton.transform, "Badge", UISprites.Circle, Palette.Red, false);
            UIFactory.Place(mailBadge.rectTransform, UIFactory.TopRight, UIFactory.Center, new Vector2(-6f, -6f), new Vector2(38f, 38f));
            mailBadgeText = UIFactory.Text(mailBadge.transform, "Count", "1", 24f, Color.white);
            UIFactory.Stretch(mailBadgeText.rectTransform);
            mailBadge.gameObject.SetActive(false);
            mailButton.gameObject.SetActive(false);

            buffRow = UIFactory.Place(UIFactory.Rect("Buffs", root), UIFactory.TopRight, UIFactory.TopRight, new Vector2(-24f, -274f), new Vector2(560f, 110f));
            HorizontalLayoutGroup h = buffRow.gameObject.AddComponent<HorizontalLayoutGroup>();
            h.childAlignment = TextAnchor.UpperRight;
            h.spacing = 10f;
            h.childControlWidth = false;
            h.childControlHeight = false;
            h.childForceExpandWidth = false;
            h.childForceExpandHeight = false;
            h.reverseArrangement = true;

            // Left edge: combo meter.
            comboBlock = UIFactory.Place(UIFactory.Rect("Combo", root), UIFactory.MidLeft, UIFactory.MidLeft, new Vector2(30f, -66f), new Vector2(150f, 440f)); // below Hale's box
            Image comboCard = UIFactory.Panel(comboBlock, "Card", CardFill, null, false);
            UIFactory.Place(comboCard.rectTransform, UIFactory.Center, UIFactory.Center, new Vector2(-10f, 0f), new Vector2(170f, 500f));
            comboBg = UIFactory.Bar(comboBlock, "ComboBar", Color.white, out comboFill, true);
            UIFactory.Place(comboBg.rectTransform, UIFactory.Center, UIFactory.Center, new Vector2(-40f, 0f), new Vector2(38f, 340f));
            comboMultText = UIFactory.OutlineText(comboBlock, "Mult", "x1", 40f, Color.white);
            UIFactory.Place(comboMultText.rectTransform, UIFactory.TopCenter, UIFactory.BottomCenter, new Vector2(-10f, -44f), new Vector2(170f, 50f));
            comboCountText = UIFactory.Text(comboBlock, "Count", "COMBO 0", 22f, Color.white);
            UIFactory.Place(comboCountText.rectTransform, UIFactory.BottomCenter, UIFactory.TopCenter, new Vector2(-10f, 44f), new Vector2(170f, 30f));

            // World-anchored Compressor gauge.
            compressorGauge = UIFactory.Place(UIFactory.Rect("CompressorGauge", root), UIFactory.BottomLeft, UIFactory.Center, Vector2.zero, new Vector2(170f, 56f));
            Image cbar = UIFactory.Bar(compressorGauge, "Fill", Palette.Cyan, out compressorFill);
            UIFactory.Place(cbar.rectTransform, UIFactory.BottomCenter, UIFactory.BottomCenter, Vector2.zero, new Vector2(150f, 16f));
            compressorText = UIFactory.OutlineText(compressorGauge, "Text", "0 / 10", 26f, Color.white);
            UIFactory.Place(compressorText.rectTransform, UIFactory.TopCenter, UIFactory.TopCenter, new Vector2(0f, 6f), new Vector2(200f, 36f));

            // Three lights: which colors are inside. Mixed crunches pay more.
            for (int i = 0; i < 3; i++)
            {
                spectrumDots[i] = UIFactory.Image(compressorGauge, "Dot" + i, UISprites.Circle, Color.white, false);
                UIFactory.Place(spectrumDots[i].rectTransform, UIFactory.TopCenter, UIFactory.BottomCenter, new Vector2((i - 1) * 32f, 10f), new Vector2(22f, 22f));
            }

            // Center: combo milestone + toast + finale hint.
            milestoneText = UIFactory.OutlineText(root, "Milestone", "", 120f, Palette.Gold);
            UIFactory.Place(milestoneText.rectTransform, UIFactory.Center, UIFactory.Center, new Vector2(0f, 50f), new Vector2(1400f, 180f)); // clear of the toast above it
            milestoneText.enableWordWrapping = false;
            milestoneText.gameObject.SetActive(false);
            toastText = UIFactory.OutlineText(root, "Toast", "", 56f, Color.white);
            UIFactory.Place(toastText.rectTransform, UIFactory.TopCenter, UIFactory.Center, new Vector2(0f, -372f), new Vector2(1400f, 80f));
            toastText.gameObject.SetActive(false);
            finaleHint = UIFactory.Heading(root, "FinaleHint", "A STRANGE SIGNAL... CHECK YOUR MAIL  [M]", 42f, Palette.Magenta);
            UIFactory.Place(finaleHint.rectTransform, UIFactory.BottomCenter, UIFactory.BottomCenter, new Vector2(0f, 190f), new Vector2(1400f, 70f));
            finaleHint.gameObject.SetActive(false);
        }

        /// <summary>HUD cards: the panel color, slightly see-through so the world stays in view.</summary>
        private static Color CardFill { get { return Palette.WithAlpha(Palette.Ink, 0.8f); } }

        // ---------------- Prism ----------------

        public void ShowPrism()
        {
            Juice.PunchScale(prismCard, 1.2f, 0.4f);
            Toast("A PRISM!  MATCH ITS COLORS", Color.white);
        }

        public void PrismWon(int n, bool first)
        {
            if (first) RevealCard.Show("prism_core", "NEW", "PRISM CORE", "Fuse an upgrade tonight. Get both sides.", Color.white);
            else Toast("+" + n + " PRISM CORE" + (n == 1 ? "" : "S"), Color.white);
        }

        private void UpdatePrismCard(float dt)
        {
            PrismDirector p = PrismDirector.I;
            bool on = p != null && p.Active && p.Layer < p.Code.Count && (EventDirector.I == null || !EventDirector.I.Running);
            prismGroup.alpha = Mathf.MoveTowards(prismGroup.alpha, on ? 1f : 0f, dt * 5f);
            if (!on) return;
            Color c = Palette.ForBlob(p.Wanted);
            prismText.text = "SORT " + p.Wanted.ToString().ToUpperInvariant();
            prismText.color = c;
            prismCount.text = p.Got + " / " + p.Need;
            prismTimer.fillAmount = p.TimeTotal > 0f ? p.TimeLeft / p.TimeTotal : 0f;
            prismTimer.color = p.TimeLeft < 8f ? Palette.Bad : Palette.Paper;
            for (int i = 0; i < prismLayers.Length; i++)
            {
                bool shown = i < p.Code.Count;
                prismLayers[i].gameObject.SetActive(shown);
                if (!shown) continue;
                prismLayers[i].color = i < p.Layer ? Palette.Line : Palette.ForBlob(p.Code[i]);
                prismLayers[i].rectTransform.localScale = Vector3.one * (i == p.Layer ? 1.25f : 0.9f);
            }
        }

        // ---------------- events ----------------

        private void OnReady()
        {
            displayed = GameManager.I.DisplayData;
            tweenFrom = tweenTo = displayed;
            tweenT = 1f;
            RebuildBuffs();
            RefreshMail();
        }

        private void OnCoinLanded(double amount)
        {
            RetargetCounter();
            // Tiny bump per landing, rate-limited so a 40-coin shower stays readable.
            if (Time.unscaledTime - lastBump < 0.06f) return;
            lastBump = Time.unscaledTime;
            Juice.PunchScale(dataText.transform, 1.05f, 0.12f);
            coinIcon.localRotation = Quaternion.Euler(0f, 0f, Random.Range(-15f, 15f));
        }

        private void OnDataSpent()
        {
            RetargetCounter();
        }

        private void RetargetCounter()
        {
            double target = GameManager.I.DisplayData;
            if (System.Math.Abs(target - tweenTo) < 1e-9) return;
            tweenFrom = displayed;
            tweenTo = target;
            tweenT = 0f;
        }

        private void OnMilestone(int combo)
        {
            AudioManager.Play("arpeggio");
            if (EventDirector.I != null && EventDirector.I.Running) return; // never over a puzzle
            if (milestoneRoutine != null) Juice.Stop(milestoneRoutine);
            milestoneRoutine = Juice.Run(MilestoneRoutine(combo));
        }

        private System.Collections.IEnumerator MilestoneRoutine(int combo)
        {
            milestoneText.gameObject.SetActive(true);
            Color c = ComboColor(combo);
            bool max = combo < 0;
            if (max) c = Palette.Gold;
            bool top = GameStats.ComboCap >= 4.99f;
            milestoneText.text = max ? (top ? "MAX  \u00d75!" : "CAP  \u00d7" + GameStats.ComboCap.ToString("0.#")) : combo + " STREAK  \u00d7" + ComboTracker.I.Mult.ToString("0.00");
            milestoneText.color = c;
            if (max)
            {
                if (top && !GameSettings.ReduceFlashing) VFXPlayer.ConfettiScreen(40);
                Juice.Shake(0.12f, 0.25f);
                Juice.PunchScale(comboMultText.transform, 1.5f, 0.35f);
            }
            float tint = GameSettings.ReduceFlashing ? 0f : 0.3f;
            screenTint.color = new Color(c.r, c.g, c.b, tint);
            Juice.StampIn(milestoneText.transform, 0.35f);
            float t = 0f;
            while (t < 1.1f)
            {
                t += Time.unscaledDeltaTime;
                screenTint.color = new Color(c.r, c.g, c.b, Mathf.Lerp(tint, 0f, t / 0.6f));
                if (t > 0.8f) milestoneText.color = new Color(c.r, c.g, c.b, 1f - (t - 0.8f) / 0.3f);
                yield return null;
            }
            milestoneText.gameObject.SetActive(false);
            screenTint.color = Color.clear;
        }

        private void OnCrunchFlash(double payout)
        {
            if (GameSettings.ReduceFlashing || milestoneRoutine != null && milestoneText.gameObject.activeSelf) return;
            Juice.Run(Juice.Tween(0.25f, k => screenTint.color = new Color(0.8f, 0.97f, 1f, 0.18f * (1f - k))));
        }

        private void OnGolden()
        {
            Juice.PunchScale(coinIcon, 1.5f, 0.3f);
            if (GameSettings.ReduceFlashing) return;
            Juice.Run(Juice.Tween(0.4f, k => screenTint.color = new Color(1f, 0.82f, 0.23f, 0.22f * (1f - k))));
        }

        private void OnDayStarted(int day)
        {
            Juice.PunchScale(levelBadge.transform, 1.35f, 0.35f);
        }

        private void OnMail(MailEntry e)
        {
            BalanceData b = Balance.B;
            Juice.Bounce((RectTransform)mailButton.transform, b.juice.mailBounces, b.juice.mailBounceTime);
            RefreshMail();
        }

        private void RefreshMail()
        {
            if (MailDirector.I == null) return;
            int n = MailDirector.I.UnreadCount;
            mailBadge.gameObject.SetActive(n > 0);
            mailBadgeText.text = n > 9 ? "9+" : n.ToString();
        }

        public void Toast(string text, Color color)
        {
            if (toastRoutine != null) Juice.Stop(toastRoutine);
            toastRoutine = Juice.Run(ToastRoutine(text, color));
        }

        private static void FitLine(TextMeshProUGUI t)
        {
            t.enableWordWrapping = false;
            t.enableAutoSizing = true;
            t.fontSizeMax = t.fontSize;
            t.fontSizeMin = 16f;
        }

        private System.Collections.IEnumerator ToastRoutine(string text, Color color)
        {
            toastText.gameObject.SetActive(true);
            toastText.text = text;
            toastText.color = color;
            Juice.StampIn(toastText.transform, 0.3f);
            yield return new WaitForSecondsRealtime(1.8f);
            float t = 0f;
            while (t < 0.4f)
            {
                t += Time.unscaledDeltaTime;
                toastText.color = new Color(color.r, color.g, color.b, 1f - t / 0.4f);
                yield return null;
            }
            toastText.gameObject.SetActive(false);
        }

        private void RebuildBuffs()
        {
            if (BuffSystem.I == null) return;
            List<ActiveBuff> active = BuffSystem.I.Active;
            while (buffViews.Count < active.Count) buffViews.Add(MakeBuffView());
            for (int i = 0; i < buffViews.Count; i++)
            {
                bool on = i < active.Count;
                buffViews[i].Root.gameObject.SetActive(on);
                if (!on) continue;
                ActiveBuff b = active[i];
                bool isNew = buffViews[i].Buff != b;
                buffViews[i].Buff = b;
                buffViews[i].Icon.sprite = UISprites.Icon(b.id);
                buffViews[i].Icon.color = UISprites.IconTint(b.id, BuffColor(b.id));
                buffViews[i].Ring.color = BuffColor(b.id);
                buffViews[i].Label.text = b.label;
                if (isNew) Juice.PunchScale(buffViews[i].Root, 1.4f, 0.35f);
            }
        }

        private BuffIconView MakeBuffView()
        {
            BuffIconView v = new BuffIconView();
            v.Root = UIFactory.Rect("Buff", buffRow);
            v.Root.sizeDelta = new Vector2(100f, 112f);
            Image bg = UIFactory.Image(v.Root, "Bg", UISprites.Circle, CardFill, false);
            UIFactory.Place(bg.rectTransform, UIFactory.TopCenter, UIFactory.TopCenter, Vector2.zero, new Vector2(70f, 70f));
            v.Ring = UIFactory.Image(bg.transform, "Ring", UISprites.Ring, Palette.Cyan, false);
            UIFactory.Stretch(v.Ring.rectTransform);
            v.Ring.type = Image.Type.Filled;
            v.Ring.fillMethod = Image.FillMethod.Radial360;
            v.Ring.fillOrigin = (int)Image.Origin360.Top;
            v.Ring.fillClockwise = false;
            v.Icon = UIFactory.Image(bg.transform, "Icon", UISprites.Icon("all_data"), Color.white, false);
            UIFactory.Place(v.Icon.rectTransform, UIFactory.Center, UIFactory.Center, Vector2.zero, new Vector2(38f, 38f));
            v.Label = UIFactory.Text(v.Root, "Label", "", 15f, Palette.TextSoft);
            UIFactory.Place(v.Label.rectTransform, UIFactory.BottomCenter, UIFactory.BottomCenter, new Vector2(0f, -6f), new Vector2(98f, 40f));
            v.Label.enableWordWrapping = true;
            v.Label.enableAutoSizing = true;
            v.Label.fontSizeMin = 10f;
            v.Label.fontSizeMax = 15f;
            v.Label.alignment = TextAlignmentOptions.Top;
            return v;
        }

        public static Color BuffColor(string id)
        {
            switch (id)
            {
                case "all_data": return Palette.Gold;
                case "click_data": return Palette.Red;
                case "crunch_payout": return Palette.Cyan;
                case "drone_speed": return Palette.Blue;
                case "extra_drones": return Palette.Blue;
                case "sort_mult": return Palette.Green;
                case "xp_mult": return Palette.Magenta;
                case "combo_window": return Palette.Magenta;
                case "luck": return Palette.Green;
                case "golden_chance": return Palette.Gold;
                case "golden_hour": return Palette.Gold;
                default: return Palette.Cyan;
            }
        }

        public static Color ComboColor(int combo)
        {
            if (combo >= 50) return Palette.Orange;
            if (combo >= 25) return Palette.Accent;
            if (combo >= 10) return Palette.Hex("#FFE08A");
            return Palette.Text;
        }

        // ---------------- per frame ----------------

        private void Update()
        {
            GameManager gm = GameManager.I;
            if (gm == null || !gm.IsReady) return;
            float dt = Time.unscaledDeltaTime;

            // Data counter tweens to the new value over 0.3 s, never jumping.
            if (tweenT < 1f)
            {
                tweenT = Mathf.Min(1f, tweenT + dt / Mathf.Max(0.01f, Balance.B.juice.counterTween));
                float e = Juice.EaseOutCubic(tweenT);
                displayed = tweenFrom + (tweenTo - tweenFrom) * e;
            }
            else if (System.Math.Abs(displayed - gm.DisplayData) > 0.5d)
            {
                RetargetCounter();
            }
            dataText.text = "<mspace=0.6em>" + NumberFormat.Format(displayed).Replace(".", "</mspace>.<mspace=0.6em>") + "</mspace>";

            perSecTimer -= dt;
            if (perSecTimer <= 0f)
            {
                perSecTimer = 0.25f;
                double today = DayManager.I != null ? DayManager.I.Report.dataEarned : 0d;
                int cores = gm.Cores;
                perSecText.text = "TODAY  +" + NumberFormat.Format(today) + "     <color=#3BF0FF>" + cores + " CORE" + (cores == 1 ? "" : "S") + "</color>" + (GameStats.PrismUnlocked ? "     " + gm.PrismCores + " PRISM" : "");
                if (shownCores >= 0 && cores > shownCores) Juice.PunchScale(perSecText.transform, 1.35f, 0.4f);
                shownCores = cores;
                RefreshGoalCard();
            }
            // Keep the coin icon snug against the left edge of the number.
            float coinX = 20f - dataText.preferredWidth * 0.5f - 52f;
            Vector2 cp = coinIcon.anchoredPosition;
            coinIcon.anchoredPosition = new Vector2(Mathf.Lerp(cp.x, coinX, 1f - Mathf.Exp(-12f * dt)), cp.y);

            // Gold Detector: the coin icon sparkles more with each level.
            int gold = SkillTree.I.TierCount("golden_chance");
            float sparkle = gold > 0 ? Mathf.Clamp01(0.25f + gold * 0.05f) * Mathf.Max(0f, Mathf.Sin(Time.unscaledTime * (2f + gold * 0.2f))) : 0f;
            coinSparkle.color = new Color(1f, 1f, 1f, sparkle);
            coinSparkle.rectTransform.localRotation = Quaternion.Euler(0f, 0f, Time.unscaledTime * 90f);
            coinIcon.localRotation = Quaternion.Slerp(coinIcon.localRotation, Quaternion.identity, dt * 8f);

            // Day / shift clock / Signal.
            DayManager dm = DayManager.I;
            if (dm != null)
            {
                levelText.text = dm.Day.ToString();
                float left = dm.Phase == DayPhase.Shift ? dm.TimeLeft : (dm.Phase == DayPhase.TitleCard || dm.Phase == DayPhase.Cutscene ? dm.ShiftLength : 0f);
                float frac = dm.ShiftLength > 0f ? Mathf.Clamp01(left / dm.ShiftLength) : 0f;
                xpFill.fillAmount = Mathf.Lerp(xpFill.fillAmount, frac, dt * 10f);
                bool urgent = dm.Phase == DayPhase.LastCall || (dm.Phase == DayPhase.Shift && left <= 10f);
                xpFill.color = urgent ? Color.Lerp(Palette.Orange, Palette.Red, 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 8f)) : Palette.Accent;
                int secs = Mathf.CeilToInt(left);
                string clock = (secs / 60) + ":" + (secs % 60).ToString("00");
                xpLabel.text = dm.Phase == DayPhase.LastCall ? "LAST CALL!" : (dm.Phase == DayPhase.Night ? "SHIFT OVER" : "SHIFT  " + clock + (dm.Lucky ? "   LUCKY SHIFT" : ""));
                xpLabel.color = urgent ? Palette.Orange : Palette.TextSoft;
            }
            float sig = (float)GameStats.SignalStrength;
            signalFill.fillAmount = Mathf.Lerp(signalFill.fillAmount, sig, dt * 4f);
            signalLabel.text = "SIGNAL " + Mathf.RoundToInt(sig * 100f) + "%  <color=#A9B6D3><size=85%>WIN AT 100%</size></color>";

            UpdatePrismCard(dt);

            // Combo meter: fills with the remaining window and changes color by tier.
            ComboTracker ct = ComboTracker.I;
            int combo = ct.Combo;
            Color cc = ComboColor(combo);
            // Coyote time: once the bar is empty the combo lives on for a moment; show a flickering sliver.
            comboFill.fillAmount = ct.InGrace ? 0.04f + 0.04f * Mathf.Sin(Time.unscaledTime * 20f) : ct.TimeLeft01;
            comboFill.color = ct.InGrace ? new Color(cc.r, cc.g, cc.b, 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 20f)) : cc;
            bool capped = combo > 0 && ct.Mult >= GameStats.ComboCap - 0.001f;
            if (capped && !wasCapped)
            {
                AudioManager.Play(GameStats.ComboCap >= 4.99f ? "level_up" : "arpeggio", 1.2f, 0.7f);
                if (milestoneRoutine != null) Juice.Stop(milestoneRoutine);
                milestoneRoutine = Juice.Run(MilestoneRoutine(-1));
            }
            wasCapped = capped;
            // Every +0.25 on the multiplier gets a little punch so the climb is felt.
            int quarter = Mathf.FloorToInt((ct.Mult - 1f) * 4f + 0.001f);
            if (quarter > lastQuarter && combo > 0) Juice.PunchScale(comboMultText.transform, 1.18f, 0.15f);
            lastQuarter = combo > 0 ? quarter : 0;
            comboMultText.text = "\u00d7" + ct.Mult.ToString("0.00") + (capped ? (GameStats.ComboCap >= 4.99f ? " <size=50%>MAX</size>" : " <size=50%>CAP</size>") : "");
            comboMultText.color = capped ? Palette.Gold : cc;
            comboCountText.text = "COMBO " + combo;
            float width = 38f + 3f * SkillTree.I.TierCount("combo_window");
            comboBg.rectTransform.sizeDelta = new Vector2(width, 340f);

            // Mail only has a HUD button during the finale (it lives on the end-of-day screen otherwise).
            bool finale = gm.State == GameState.Finale;
            if (mailButton.gameObject.activeSelf != finale) mailButton.gameObject.SetActive(finale);

            // Buff countdown rings.
            foreach (BuffIconView v in buffViews)
            {
                if (v.Buff == null || !v.Root.gameObject.activeSelf) continue;
                v.Ring.fillAmount = v.Buff.total > 0f ? Mathf.Clamp01(v.Buff.remaining / v.Buff.total) : 0f;
            }

            UpdateCompressorGauge();
            finaleHint.gameObject.SetActive(gm.State == GameState.Finale);
            if (gm.State == GameState.Finale) finaleHint.alpha = 0.6f + 0.4f * Mathf.Sin(Time.unscaledTime * 3f);
        }

        private void RefreshGoalCard()
        {
            DayManager dm = DayManager.I;
            bool finale = GameManager.I.State == GameState.Finale;
            goalCard.gameObject.SetActive(!finale && dm != null && dm.GoalTarget > 0);
            if (finale || dm == null || dm.GoalTarget <= 0) return;
            bool met = dm.Report.goalMet;
            goalText.text = met ? "<color=#6FE08A>GOAL DONE!</color>" : "GOAL:  " + dm.GoalText;
            goalCount.text = met ? "<color=#6FE08A>+1 CORE</color>" : dm.GoalProgress + " / " + dm.GoalTarget + "  <color=#3BF0FF>+1 CORE</color>";
            goalFill.fillAmount = met ? 1f : dm.GoalProgress / (float)dm.GoalTarget;
            goalFill.color = met ? Palette.Good : Palette.Accent;
            if (met && !goalWasMet) Juice.PunchScale(goalCard, 1.12f, 0.4f);
            goalWasMet = met;
            UpgradeDef next = SkillTree.I.NextGoal();
            goalCard.sizeDelta = new Vector2(518f, next == null ? 70f : 130f);
            nextText.text = next == null ? "" : "TO WIN:  <color=#FFC42E>" + ShortName(next) + "</color>\n" + Need("Data", GameManager.I.Data, SkillTree.I.NextCost(next)) + "     " + Need("Cores", GameManager.I.Cores, next.cores);
        }

        private static string ShortName(UpgradeDef u)
        {
            int colon = u.name.IndexOf(':');
            return colon > 0 ? u.name.Substring(0, colon) : u.name;
        }

        private static string Need(string what, double have, double cost)
        {
            return (have + 1e-9 >= cost ? "<color=#6FE08A>" : "<color=#A9B6D3>") + NumberFormat.Format(System.Math.Min(have, cost)) + " / " + NumberFormat.Format(cost) + " " + what + "</color>";
        }

        private void UpdateCompressorGauge()
        {
            Compressor c = Compressor.I;
            Camera cam = GameManager.I.Cam;
            if (c == null || cam == null)
            {
                compressorGauge.gameObject.SetActive(false);
                return;
            }
            Vector3 sp = cam.WorldToScreenPoint(c.transform.position + Vector3.up * 2.6f * c.transform.localScale.y);
            GameState st = GameManager.I.State;
            bool inDay = DayManager.I == null || DayManager.I.InShiftOrLastCall;
            bool show = sp.z > 0f && hudShown && inDay && (st == GameState.Playing || st == GameState.Finale);
            compressorGauge.gameObject.SetActive(show);
            if (!show) return;
            RectTransformUtility.ScreenPointToLocalPointInRectangle(root, sp, null, out Vector2 local);
            compressorGauge.anchorMin = compressorGauge.anchorMax = UIFactory.Center;
            compressorGauge.anchoredPosition = local;
            compressorFill.fillAmount = c.Fill01;
            compressorFill.color = Color.Lerp(Palette.Paper, Palette.Accent, c.Fill01);
            for (int i = 0; i < 3; i++)
            {
                Color dc = Palette.ForBlob(SpectrumColors[i]);
                spectrumDots[i].gameObject.SetActive(GameStats.ColorUnlocked(SpectrumColors[i]));
                bool lit = c.HasColor(SpectrumColors[i]);
                spectrumDots[i].color = lit ? dc : new Color(dc.r * 0.3f, dc.g * 0.3f, dc.b * 0.3f, 0.75f);
                spectrumDots[i].rectTransform.localScale = Vector3.one * (lit ? 1.15f : 0.85f);
            }
            compressorText.text = c.Crunching ? "CRUNCH!" : c.Count + " / " + c.Capacity + "  <color=#FFC42E><size=80%>x" + (c.Pressure * GameStats.SpectrumMult(c.ColorCount)).ToString("0.00", System.Globalization.CultureInfo.InvariantCulture) + "</size></color>";
        }
    }
}
