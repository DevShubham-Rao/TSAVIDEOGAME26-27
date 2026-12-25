using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace SignalLost
{
    /// <summary>
    /// Draws the skill tree inside a pannable, zoomable viewport: drag to pan, mouse wheel (or the + / -
    /// buttons) to zoom. Fog of war: a node and its connector only appear once you own a node next to it,
    /// so you cannot see how big the tree is. Every node is a single purchase; former "ranks" are separate
    /// nodes further down the branch. A node's color is its tier (<see cref="Palette.Tier"/>); the way to win
    /// is cyan, and Deep Signal is the Echo color.
    /// </summary>
    public class TreeView : MonoBehaviour
    {
        private const float MinZoom = 0.3f;
        private const float MaxZoom = 1.8f;

        private class NodeView
        {
            public UpgradeDef Def;
            public RectTransform Root;
            public Image Fill;
            public Image Border;
            public Image Glow;
            public Image Icon;
            public Image IconB;
            public TextMeshProUGUI Cost;
            public Button Button;
            public Color Color;
            public Vector2 Pos;
            public bool Visible;
            public bool Seen;
        }

        private class LineView
        {
            public Image Img;
            public string From;
            public string To;
        }

        private RectTransform viewport;
        private RectTransform content;
        private RectTransform details;
        private TextMeshProUGUI dName;
        private TextMeshProUGUI dBranch;
        private TextMeshProUGUI dDesc;
        private TextMeshProUGUI dCost;
        private TextMeshProUGUI dState;
        private Image dIcon;
        private readonly List<NodeView> nodes = new List<NodeView>();
        private readonly List<LineView> lines = new List<LineView>();
        private bool deep;
        private UpgradeDef focus;
        private PickCards cards;
        private RectTransform goalBar;
        private Image goalFill;
        private TextMeshProUGUI goalTitle, goalText;
        private UpgradeDef goalNode;
        private readonly List<KeyValuePair<string, TextMeshProUGUI>> branchHeads = new List<KeyValuePair<string, TextMeshProUGUI>>();
        private float zoom = 1f;
        private Vector2 pan;
        private Canvas canvas;
        private bool viewFitted;
        private bool userMoved; // once you pan or zoom, the view stops re-framing itself

        public bool Deep { get { return deep; } }
        public float Zoom { get { return zoom; } }
        public int VisibleNodeCount
        {
            get
            {
                int n = 0;
                foreach (NodeView v in nodes) if (v.Visible) n++;
                return n;
            }
        }
        public int TotalNodeCount { get { return nodes.Count; } }

        public static Color NodeColor(UpgradeDef u)
        {
            if (u.deep) return u.id.StartsWith("prism_") ? Color.white : Palette.Echo;
            if (u.id == SkillTree.CenterId || u.IsFreePick) return Palette.Paper;
            if (u.id == "signal_beacon") return Palette.Echo;
            if (u.id.StartsWith("antenna_") || u.id.StartsWith("signal_lock")) return Palette.Cyan;
            return Palette.Tier(u.tier);
        }

        private static string Where(UpgradeDef u)
        {
            if (u.id == SkillTree.CenterId) return "CENTER";
            if (u.deep) return "DEEP SIGNAL";
            return BranchTitle(u.branch) + (u.tier > 0 ? "   TIER " + u.tier : "");
        }

        public static string BranchTitle(string branch)
        {
            switch (branch)
            {
                case "pop": return "POP";
                case "sweep": return "SWEEP";
                case "station": return "STATION";
                case "signal": return "SIGNAL";
                case "deep": return "DEEP SIGNAL";
                default: return "";
            }
        }

        public static string BranchTheme(string branch)
        {
            switch (branch)
            {
                case "pop": return "Your clicks";
                case "sweep": return "Your vacuum";
                case "station": return "Your machines";
                case "signal": return "How you win";
                default: return "";
            }
        }

        private static string BranchHead(string branch)
        {
            return BranchTitle(branch) + "  <color=#FFC42E>SKILL " + GameStats.SkillLevel(branch) + "</color>";
        }

        // The tree runs left to right, one row per branch, so the long road to 100% fits a wide screen at a readable size.
        private const float FirstNodeX = 380f, LaneGap = 112f;
        private static readonly string[] BranchOrder = { "signal", "pop", "sweep", "station" }; // signal sits next to the "To win" bar

        /// <summary>Gives room only to the lanes that show something, so the first nights are not tiny. The road to 100% stretches to the width that is left.</summary>
        private void Layout()
        {
            TreeConfig cfg = Balance.B.tree;
            Dictionary<string, Vector2> pos = new Dictionary<string, Vector2>();
            if (deep)
            {
                foreach (NodeView v in nodes) pos[v.Def.id] = new Vector2(v.Def.col * cfg.laneSpacing * 1.4f, -(60f + v.Def.row * cfg.rowSpacing * 1.35f));
            }
            else
            {
                Dictionary<string, float> middle = new Dictionary<string, float>();
                float y = 0f, lanes = 0f, lastRow = 1f;
                foreach (string br in BranchOrder)
                {
                    bool up = br == "pop", down = br == "pop"; // Pop always has two lanes
                    foreach (NodeView v in nodes)
                    {
                        if (!v.Visible || v.Def.branch != br) continue;
                        up |= v.Def.col > 0.1f;
                        down |= v.Def.col < -0.1f;
                        lastRow = Mathf.Max(lastRow, v.Def.row);
                    }
                    float lane = br == "pop" ? 0.5f : 1f;
                    if (up) y -= LaneGap * lane;
                    middle[br] = y;
                    if (down) y -= LaneGap * lane;
                    y -= LaneGap;
                    lanes += 1f + (up ? lane : 0f) + (down ? lane : 0f);
                }
                Vector2 vp = viewport.rect.size;
                float fitted = vp.y > 1f ? Mathf.Clamp(vp.y / (lanes * LaneGap + 40f), MinZoom, 1.4f) : 1f;
                float step = Mathf.Clamp((vp.x / fitted - FirstNodeX - 180f) / lastRow, cfg.rowSpacing, 190f);
                foreach (NodeView v in nodes)
                {
                    UpgradeDef u = v.Def;
                    if (u.branch == "center") { pos[u.id] = new Vector2(0f, (y + LaneGap) * 0.5f); continue; }
                    float side = Mathf.Abs(u.col) < 0.1f ? 0f : Mathf.Sign(u.col) * (u.branch == "pop" ? 0.5f : 1f);
                    pos[u.id] = new Vector2(FirstNodeX + u.row * step, middle[u.branch] + side * LaneGap);
                }
                foreach (KeyValuePair<string, TextMeshProUGUI> h in branchHeads) ((RectTransform)h.Value.transform.parent).anchoredPosition = new Vector2(185f, middle[h.Key]);
            }
            foreach (NodeView v in nodes)
            {
                v.Pos = pos[v.Def.id];
                v.Root.anchoredPosition = v.Pos;
            }
            foreach (LineView l in lines)
            {
                Vector2 a = pos[l.From], d = pos[l.To] - a;
                RectTransform rt = l.Img.rectTransform;
                rt.anchoredPosition = a;
                rt.sizeDelta = new Vector2(d.magnitude, 5f);
                rt.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg);
            }
        }

        private void OnEnable()
        {
            EventBus.UpgradeBought += OnBought;
            EventBus.DataSpent += Refresh;
            EventBus.CoinLanded += OnCoin;
        }

        private void OnDisable()
        {
            EventBus.UpgradeBought -= OnBought;
            EventBus.DataSpent -= Refresh;
            EventBus.CoinLanded -= OnCoin;
        }

        private void OnCoin(double amount)
        {
            Refresh();
        }

        private void OnBought(string id, int level)
        {
            Refresh();
            if (id == "undo") OpenFreePick();
        }

        // ---------------- build ----------------

        /// <summary>Builds the view for the main tree or the Deep Signal tree.</summary>
        public void Build(bool deepMode)
        {
            deep = deepMode;
            foreach (Transform c in transform) Destroy(c.gameObject);
            nodes.Clear();
            lines.Clear();
            branchHeads.Clear();
            focus = null;
            viewFitted = false;
            canvas = GetComponentInParent<Canvas>();

            RectTransform root = (RectTransform)transform;
            Image vp = UIFactory.Image(root, "Viewport", UISprites.Square, new Color(0f, 0f, 0f, 0.001f), true);
            viewport = vp.rectTransform;
            float goalSpace = !deep && SkillTree.I.NextGoal() != null ? 96f : 0f;
            UIFactory.Stretch(viewport, 0f, goalSpace, 450f, 130f); // bottom strip stays clear for zoom buttons; top for the goal bar
            viewport.gameObject.AddComponent<RectMask2D>();
            viewport.gameObject.AddComponent<TreeDrag>().Init(this);
            content = UIFactory.Rect("Content", viewport);
            content.anchorMin = content.anchorMax = UIFactory.Center;
            content.pivot = UIFactory.Center;
            content.sizeDelta = Vector2.zero;
            RectTransform lineLayer = UIFactory.Rect("Lines", content);
            RectTransform headLayer = UIFactory.Rect("Headers", content);
            RectTransform nodeLayer = UIFactory.Rect("Nodes", content);

            TreeConfig cfg = Balance.B.tree;
            if (!deep)
            {
                foreach (string br in BranchOrder)
                {
                    branchHeads.Add(new KeyValuePair<string, TextMeshProUGUI>(br, MakeHeader(headLayer, BranchHead(br), BranchTheme(br), Palette.Paper, Vector2.zero)));
                }
            }
            else
            {
                MakeHeader(headLayer, "DEEP SIGNAL", "Kept forever. Bought with Echoes.", Palette.Echo, new Vector2(0f, 60f));
            }

            foreach (UpgradeDef u in Balance.I.Upgrades)
            {
                if (u.deep != deep) continue;
                List<string> reqs = u.requires != null && u.requires.Count > 0 ? u.requires : (!deep && u.branch != "center" ? new List<string> { SkillTree.CenterId } : new List<string>());
                foreach (string r in reqs)
                {
                    UpgradeDef from = Balance.I.Upgrade(r);
                    if (from == null || from.deep != deep) continue;
                    lines.Add(new LineView { Img = MakeLine(lineLayer), From = r, To = u.id });
                }
            }
            foreach (UpgradeDef u in Balance.I.Upgrades)
            {
                if (u.deep != deep) continue;
                nodes.Add(MakeNode(nodeLayer, u));
            }

            BuildDetails(root);
            BuildZoomButtons(root);
            if (cards == null) cards = PickCards.Create(transform.parent, this);
            cards.gameObject.SetActive(false);
            if (!deep) BuildGoalBar(root);
            Refresh();
            FitView();
            SelectDefault();
            OpenFreePick();
        }

        private TextMeshProUGUI MakeHeader(RectTransform parent, string title, string theme, Color color, Vector2 p)
        {
            // A solid tag so connector lines pass behind the label instead of through it.
            Image tag = UIFactory.Panel(parent, "HeadTag", Palette.Panel, null, false);
            TextMeshProUGUI h = UIFactory.OutlineText(tag.transform, "Head", title, 24f, color);
            UIFactory.Place(h.rectTransform, UIFactory.TopCenter, UIFactory.TopCenter, new Vector2(0f, -8f), new Vector2(520f, 32f));
            TextMeshProUGUI th = UIFactory.Text(tag.transform, "Theme", theme, 20f, Palette.TextSoft);
            UIFactory.Place(th.rectTransform, UIFactory.TopCenter, UIFactory.TopCenter, new Vector2(0f, -40f), new Vector2(520f, 24f));
            float w = Mathf.Max(h.GetPreferredValues(title).x, th.GetPreferredValues(theme).x) + 44f;
            UIFactory.Place(tag.rectTransform, UIFactory.Center, UIFactory.Center, p + new Vector2(0f, -10f), new Vector2(Mathf.Min(w, 540f), 74f));
            return h;
        }

        private Image MakeLine(RectTransform parent)
        {
            Image img = UIFactory.Image(parent, "Line", UISprites.Square, new Color(1f, 1f, 1f, 0.15f), false);
            RectTransform rt = img.rectTransform;
            rt.anchorMin = rt.anchorMax = UIFactory.Center;
            rt.pivot = new Vector2(0f, 0.5f);
            return img;
        }

        private NodeView MakeNode(RectTransform parent, UpgradeDef u)
        {
            NodeView v = new NodeView { Def = u, Color = NodeColor(u) };
            float size = Balance.B.tree.nodeSize * (u.star ? 1.15f : 1f) * (u.id == SkillTree.CenterId ? 1.3f : 1f);
            v.Root = UIFactory.Place(UIFactory.Rect(u.id, parent), UIFactory.Center, UIFactory.Center, Vector2.zero, new Vector2(size, size));
            v.Glow = UIFactory.Image(v.Root, "Glow", UISprites.Glow, new Color(v.Color.r, v.Color.g, v.Color.b, 0f), false);
            UIFactory.Place(v.Glow.rectTransform, UIFactory.Center, UIFactory.Center, Vector2.zero, new Vector2(size * 2f, size * 2f));
            Sprite fillSprite = u.star ? UISprites.HexFill : UISprites.Circle;
            Sprite rimSprite = u.star ? UISprites.HexOutline : UISprites.Ring;
            v.Fill = UIFactory.Image(v.Root, "Fill", fillSprite, Palette.Raised, true);
            UIFactory.Stretch(v.Fill.rectTransform);
            v.Border = UIFactory.Image(v.Root, "Border", rimSprite, v.Color, false);
            UIFactory.Stretch(v.Border.rectTransform);
            v.Icon = UIFactory.Image(v.Root, "Icon", UISprites.Icon(u.icon), Color.white, false);
            UIFactory.Place(v.Icon.rectTransform, UIFactory.Center, UIFactory.Center, Vector2.zero, new Vector2(size * 0.66f, size * 0.66f));
            if (u.IsPick)
            {
                v.IconB = UIFactory.Image(v.Root, "IconB", UISprites.Icon(u.options[1].icon), Color.white, false);
                UIFactory.Place(v.IconB.rectTransform, UIFactory.Center, UIFactory.Center, new Vector2(size * 0.19f, 0f), new Vector2(size * 0.42f, size * 0.42f));
            }
            v.Cost = UIFactory.OutlineText(v.Root, "Cost", "", 18f, Palette.Gold);
            UIFactory.Place(v.Cost.rectTransform, UIFactory.BottomCenter, UIFactory.TopCenter, new Vector2(0f, -2f), new Vector2(150f, 26f));
            v.Cost.alignment = TextAlignmentOptions.Top;
            v.Cost.lineSpacing = -12f;
            v.Cost.enableWordWrapping = false;

            v.Button = v.Fill.gameObject.AddComponent<Button>();
            v.Button.transition = Selectable.Transition.None;
            v.Button.targetGraphic = v.Fill;
            UIFactory.EnableNav(v.Button);
            UpgradeDef def = u;
            NodeView view = v;
            v.Button.onClick.AddListener(() => Click(def, view));
            NodeHover hover = v.Fill.gameObject.AddComponent<NodeHover>();
            hover.Init(this, def);
            return v;
        }

        private void BuildDetails(RectTransform root)
        {
            Image p = UIFactory.Panel(root, "Details", Palette.Panel, null, false);
            details = p.rectTransform;
            UIFactory.Place(details, UIFactory.MidRight, UIFactory.MidRight, new Vector2(0f, 40f), new Vector2(430f, 500f));
            dIcon = UIFactory.Image(details, "Icon", UISprites.Icon("star"), Color.white, false);
            UIFactory.Place(dIcon.rectTransform, UIFactory.TopLeft, UIFactory.TopLeft, new Vector2(16f, -14f), new Vector2(92f, 92f));
            dName = UIFactory.Text(details, "Name", "", 32f, Color.white, TextAlignmentOptions.Left);
            UIFactory.Place(dName.rectTransform, UIFactory.TopLeft, UIFactory.TopLeft, new Vector2(110f, -22f), new Vector2(300f, 44f));
            dName.enableAutoSizing = true;
            dName.fontSizeMin = 18f;
            dName.fontSizeMax = 32f;
            dBranch = UIFactory.Text(details, "Branch", "", 18f, Palette.Cyan, TextAlignmentOptions.Left);
            UIFactory.Place(dBranch.rectTransform, UIFactory.TopLeft, UIFactory.TopLeft, new Vector2(110f, -66f), new Vector2(300f, 28f));
            dDesc = UIFactory.Text(details, "Desc", "", 28f, Palette.TextSoft, TextAlignmentOptions.TopLeft, FontStyles.Normal);
            UIFactory.Place(dDesc.rectTransform, UIFactory.TopLeft, UIFactory.TopLeft, new Vector2(24f, -124f), new Vector2(382f, 250f));
            dDesc.enableWordWrapping = true;
            dCost = UIFactory.Text(details, "Cost", "", 30f, Palette.Gold, TextAlignmentOptions.Left);
            UIFactory.Place(dCost.rectTransform, UIFactory.TopLeft, UIFactory.TopLeft, new Vector2(24f, -384f), new Vector2(382f, 44f));
            dState = UIFactory.Text(details, "State", "", 24f, Palette.TextSoft, TextAlignmentOptions.TopLeft);
            UIFactory.Place(dState.rectTransform, UIFactory.TopLeft, UIFactory.TopLeft, new Vector2(24f, -434f), new Vector2(382f, 56f));
            dState.enableWordWrapping = true;
        }

        /// <summary>How-to-win bar, on screen from the first night: the next Antenna (then Signal Lock stage), what it costs and what it opens.</summary>
        private void BuildGoalBar(RectTransform root)
        {
            Image p = UIFactory.Panel(root, "GoalBar", Palette.Panel, Palette.Cyan, true);
            goalBar = p.rectTransform;
            goalBar.anchorMin = new Vector2(0f, 1f);
            goalBar.anchorMax = new Vector2(1f, 1f);
            goalBar.pivot = new Vector2(0.5f, 1f);
            goalBar.offsetMin = new Vector2(0f, -86f);
            goalBar.offsetMax = new Vector2(-450f, 0f);
            goalTitle = UIFactory.OutlineText(goalBar, "Title", "", 22f, Palette.Cyan, TextAlignmentOptions.Left);
            UIFactory.Place(goalTitle.rectTransform, UIFactory.TopLeft, UIFactory.TopLeft, new Vector2(18f, -6f), new Vector2(900f, 30f));
            goalTitle.enableWordWrapping = false;
            goalText = UIFactory.Text(goalBar, "Tasks", "", 20f, Color.white, TextAlignmentOptions.Left);
            UIFactory.Place(goalText.rectTransform, UIFactory.TopLeft, UIFactory.TopLeft, new Vector2(18f, -34f), new Vector2(1100f, 28f));
            goalText.enableWordWrapping = false;
            Image bar = UIFactory.Bar(goalBar, "Progress", Palette.Cyan, out goalFill);
            bar.rectTransform.anchorMin = new Vector2(0f, 0f);
            bar.rectTransform.anchorMax = new Vector2(1f, 0f);
            bar.rectTransform.pivot = new Vector2(0.5f, 0f);
            bar.rectTransform.offsetMin = new Vector2(18f, 8f);
            bar.rectTransform.offsetMax = new Vector2(-18f, 20f);
            Button b = p.gameObject.AddComponent<Button>();
            b.transition = Selectable.Transition.None;
            b.onClick.AddListener(FocusGoal);
            RefreshGoal();
        }

        private void RefreshGoal()
        {
            if (goalBar == null) return;
            goalNode = SkillTree.I.NextGoal();
            goalBar.gameObject.SetActive(goalNode != null);
            // Keep the tree below the bar, including the night Antenna IX is bought.
            if (viewport != null) viewport.offsetMax = new Vector2(viewport.offsetMax.x, goalNode != null ? -96f : 0f);
            if (goalNode == null) return;
            goalTitle.text = "TO WIN: "  + Mathf.RoundToInt((float)GameStats.SignalStrength * 100f) + "% / 100%     <color=#FFFFFF>NEXT: " + goalNode.name + "</color>" + (goalNode.echoes > 0 ? "     <color=#B9A2FF>+" + goalNode.echoes + " ECHO</color>" : "");
            List<string> parts = new List<string>();
            float sum = 0f;
            int n = 0;
            if (goalNode.unlock != null && goalNode.unlock.tasks != null)
                foreach (TaskDef t in goalNode.unlock.tasks)
                {
                    int got = SkillTree.I.TaskProgress(goalNode, t);
                    parts.Add(Part(SkillTree.CounterName(t.counter), got + " / " + t.amount, got >= t.amount));
                    sum += Mathf.Clamp01(got / (float)Mathf.Max(1, t.amount));
                    n++;
                }
            double cost = SkillTree.I.NextCost(goalNode);
            double data = GameManager.I.Data;
            parts.Add(Part("Data", NumberFormat.Format(System.Math.Min(data, cost)) + " / " + NumberFormat.Format(cost), data + 1e-9 >= cost));
            sum += (float)System.Math.Min(1d, data / System.Math.Max(1d, cost));
            n++;
            if (goalNode.cores > 0)
            {
                int c = GameManager.I.Cores;
                parts.Add(Part("Cores", Mathf.Min(c, goalNode.cores) + " / " + goalNode.cores, c >= goalNode.cores));
                sum += Mathf.Clamp01(c / (float)goalNode.cores);
                n++;
            }
            goalText.text = string.Join("     ", parts);
            goalFill.fillAmount = n > 0 ? sum / n : 0f;
        }

        /// <summary>Tutorial spotlight: the goal bar itself.</summary>
        public RectTransform GoalNodeRect { get { return goalBar; } }

        /// <summary>Selects the next goal node and scrolls to it. The EventSystem selection moves too, or Update would focus the old node again.</summary>
        public void FocusGoal()
        {
            foreach (NodeView v in nodes)
            {
                if (goalNode == null || v.Def != goalNode || !v.Visible) continue;
                if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(v.Button.gameObject);
                Focus(goalNode);
                EnsureNodeVisible(v);
                Juice.PunchScale(v.Root, 1.4f, 0.4f);
            }
        }

        private static string Part(string label, string value, bool done)
        {
            return done ? "<color=#6FE08A>" + label + "  " + value + "  DONE</color>" : "<color=#A9B6D3>" + label + "</color>  " + value;
        }

        private void BuildZoomButtons(RectTransform root)
        {
            Color fill = Palette.Raised;
            Button plus = UIFactory.Button(root, "ZoomIn", "+", 34f, () => ZoomBy(1.25f), fill, null);
            UIFactory.Place((RectTransform)plus.transform, UIFactory.BottomLeft, UIFactory.BottomLeft, new Vector2(10f, 70f), new Vector2(54f, 54f));
            Button minus = UIFactory.Button(root, "ZoomOut", "-", 38f, () => ZoomBy(0.8f), fill, null);
            UIFactory.Place((RectTransform)minus.transform, UIFactory.BottomLeft, UIFactory.BottomLeft, new Vector2(10f, 10f), new Vector2(54f, 54f));
            Button fit = UIFactory.Button(root, "Recenter", "FIT", 20f, FitView, fill, null);
            UIFactory.Place((RectTransform)fit.transform, UIFactory.BottomLeft, UIFactory.BottomLeft, new Vector2(72f, 10f), new Vector2(70f, 54f));
            if (deep) return;
            string legend = "TIER";
            for (int t = 1; t <= 6; t++) legend += "   <color=#" + ColorUtility.ToHtmlStringRGB(Palette.Tier(t)) + ">" + t + "</color>";
            TextMeshProUGUI hint = UIFactory.Heading(root, "TierLegend", legend, 22f, Palette.TextSoft, TextAlignmentOptions.Left);
            UIFactory.Place(hint.rectTransform, UIFactory.BottomLeft, UIFactory.BottomLeft, new Vector2(160f, 22f), new Vector2(420f, 30f));
        }

        // ---------------- pan / zoom ----------------

        private float CanvasScale { get { return canvas != null ? canvas.scaleFactor : 1f; } }

        public void PanBy(Vector2 screenDelta)
        {
            userMoved = true;
            pan += screenDelta / Mathf.Max(0.01f, CanvasScale);
            ApplyView();
        }

        public void ZoomBy(float factor)
        {
            ZoomAt(factor, Vector2.zero);
        }

        /// <summary>Zooms around a point in viewport-local space (the cursor, or zero for the view center).</summary>
        public void ZoomAt(float factor, Vector2 localPoint)
        {
            float newZoom = Mathf.Clamp(zoom * factor, MinZoom, MaxZoom);
            if (Mathf.Approximately(newZoom, zoom)) return;
            Vector2 contentPoint = (localPoint - pan) / zoom;
            userMoved = true;
            zoom = newZoom;
            pan = localPoint - contentPoint * zoom;
            ApplyView();
        }

        public bool ScreenInViewport(Vector2 screen)
        {
            return viewport != null && RectTransformUtility.RectangleContainsScreenPoint(viewport, screen, null);
        }

        public Vector2 ScreenToViewport(Vector2 screen)
        {
            RectTransformUtility.ScreenPointToLocalPointInRectangle(viewport, screen, null, out Vector2 local);
            return local;
        }

        private void GetVisibleBounds(out Vector2 min, out Vector2 max)
        {
            min = new Vector2(float.MaxValue, float.MaxValue);
            max = new Vector2(float.MinValue, float.MinValue);
            bool any = false;
            foreach (NodeView v in nodes)
            {
                if (!v.Visible) continue;
                any = true;
                min = Vector2.Min(min, v.Pos);
                max = Vector2.Max(max, v.Pos);
            }
            if (!any)
            {
                min = Vector2.zero;
                max = Vector2.zero;
            }
            min -= new Vector2(90f, deep ? 80f : 56f);
            max += new Vector2(90f, deep ? 170f : 48f); // Deep Signal has its title above the first row
        }

        /// <summary>Frames every visible node (never reveals nodes that are still hidden by the fog).</summary>
        public void FitView()
        {
            if (viewport == null) return;
            Layout();
            GetVisibleBounds(out Vector2 min, out Vector2 max);
            Vector2 size = max - min;
            Vector2 vp = viewport.rect.size;
            if (!deep) min.y -= 14f; // room for the prices under the last row
            size = max - min;
            float fit = Mathf.Min(vp.x / Mathf.Max(1f, size.x), vp.y / Mathf.Max(1f, size.y));
            zoom = Mathf.Clamp(fit, MinZoom, 1.4f);
            Vector2 mid = (min + max) * 0.5f;
            pan = -mid * zoom;
            viewFitted = true;
            userMoved = false;
            ApplyView();
        }

        private void ApplyView()
        {
            if (content == null) return;
            GetVisibleBounds(out Vector2 min, out Vector2 max);
            Vector2 vp = viewport.rect.size;
            // Keep the visible part of the tree in view: it may drift, but never fully off screen.
            Vector2 mid = (min + max) * 0.5f * zoom;
            Vector2 half = (max - min) * 0.5f * zoom;
            Vector2 limit = vp * 0.5f + half - new Vector2(120f, 120f);
            limit = Vector2.Max(limit, new Vector2(40f, 40f));
            Vector2 wantMid = pan + mid;
            wantMid.x = Mathf.Clamp(wantMid.x, -limit.x, limit.x);
            wantMid.y = Mathf.Clamp(wantMid.y, -limit.y, limit.y);
            pan = wantMid - mid;
            content.anchoredPosition = pan;
            content.localScale = Vector3.one * zoom;
            // Prices stay readable when the whole tree is in view.
            foreach (NodeView v in nodes) v.Cost.rectTransform.localScale = Vector3.one * Mathf.Clamp(0.95f / zoom, 1f, 1.2f);
        }

        /// <summary>Pans the view so a node (keyboard focus) is on screen.</summary>
        private void EnsureNodeVisible(NodeView v)
        {
            Vector2 p = pan + v.Pos * zoom;
            Vector2 half = viewport.rect.size * 0.5f - new Vector2(90f, 44f); // less than the fitted view leaves, so selecting a node never moves it
            Vector2 shift = Vector2.zero;
            if (p.x > half.x) shift.x = half.x - p.x;
            else if (p.x < -half.x) shift.x = -half.x - p.x;
            if (p.y > half.y) shift.y = half.y - p.y;
            else if (p.y < -half.y) shift.y = -half.y - p.y;
            if (shift != Vector2.zero)
            {
                pan += shift;
                ApplyView();
            }
        }

        // ---------------- interaction ----------------

        public void Focus(UpgradeDef u)
        {
            focus = u;
            RefreshDetails();
        }

        private void SelectDefault()
        {
            NodeView best = null;
            foreach (NodeView v in nodes)
            {
                if (!v.Visible || v.Def.id == SkillTree.CenterId) continue;
                if (SkillTree.I.CanBuy(v.Def)) { best = v; break; }
                if (best == null) best = v;
            }
            if (best == null && nodes.Count > 0) best = nodes[0];
            if (best == null) return;
            Focus(best.Def);
            if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(best.Button.gameObject);
        }

        /// <summary>Rect of a node (tutorial spotlight). Null while the node is hidden by the fog.</summary>
        public RectTransform NodeRect(string id)
        {
            foreach (NodeView v in nodes) if (v.Def.id == id && v.Visible) return v.Root;
            return null;
        }

        private void Click(UpgradeDef u, NodeView v)
        {
            Focus(u);
            if (u.id == SkillTree.CenterId) return;
            // A fused upgrade you buy again (after a Rebroadcast) still has both sides: nothing to choose.
            if (u.IsPick && !SkillTree.I.IsFused(u) && (SkillTree.I.CanBuy(u) || SkillTree.I.CanSwap(u)))
            {
                cards.Open(u);
                return;
            }
            if (SkillTree.I.TryBuy(u))
            {
                Celebrate(u);
                OpenFreePick();
            }
            else
            {
                Juice.PunchScale(v.Root, 0.9f, 0.15f);
                AudioManager.Play("boop", 1f, 0.5f);
            }
            RefreshDetails();
        }

        /// <summary>Burst on a node that was just bought. Higher tiers hit harder; the first of a tier gets its own card.</summary>
        public void Celebrate(UpgradeDef u)
        {
            foreach (NodeView v in nodes)
            {
                if (v.Def != u) continue;
                Juice.PunchScale(v.Root, 1.25f, 0.25f);
                UIFactory.Burst(v.Root, v.Color, 8 + 6 * Mathf.Max(1, u.tier) + (u.star ? 8 : 0));
            }
            if (u.tier >= 4) Juice.Shake(0.04f * (u.tier - 2), 0.3f);
            if (u.id == "prism_static") RevealCard.Show("prism", "UNLOCKED", "THE PRISM", "Once a shift. Match its colors for a Prism Core.", Color.white, "prism_core");
            else if (u.tier > 1 && u.tier > GameManager.I.Flag("best_tier"))
            {
                GameManager.I.SetFlag("best_tier", u.tier);
                RevealCard.Show(u.icon, "NEW TIER", "TIER " + u.tier, SkillTree.I.DisplayName(u), Palette.Tier(u.tier));
            }
            else if (u.star && !u.IsPick) AudioManager.Play("level_up", 1.1f, 0.6f);
        }

        /// <summary>The cards closed: back to the tree, or on to the next free pick.</summary>
        public void AfterPick()
        {
            RefreshDetails();
            SelectNode(focus);
            OpenFreePick();
        }

        private void OpenFreePick()
        {
            if (deep || cards == null || cards.IsOpen) return;
            UpgradeDef free = SkillTree.I.WaitingFreePick();
            if (free != null) cards.Open(free);
        }

        private void SelectNode(UpgradeDef u)
        {
            foreach (NodeView v in nodes) if (v.Def == u && v.Visible && EventSystem.current != null) EventSystem.current.SetSelectedGameObject(v.Button.gameObject);
        }

        private static string Option(UpgradeDef u, int i)
        {
            return "<color=#FFFFFF>" + u.options[i].name + "</color>\n" + u.options[i].desc;
        }

        public void Refresh()
        {
            if (SkillTree.I == null || content == null) return;
            bool grew = false;
            foreach (NodeView v in nodes)
            {
                UpgradeDef u = v.Def;
                bool vis = SkillTree.I.IsVisible(u);
                if (vis != v.Root.gameObject.activeSelf) v.Root.gameObject.SetActive(vis);
                bool newlyShown = vis && !v.Visible && viewFitted;
                grew |= newlyShown;
                v.Visible = vis;
                if (!vis) continue;
                if (newlyShown)
                {
                    v.Root.localScale = Vector3.one * 0.2f;
                    Juice.PunchScale(v.Root, 1.3f, 0.35f);
                    UIFactory.Burst(v.Root, v.Color, 8);
                }
                bool owned = SkillTree.I.Level(u.id) > 0;
                bool reach = SkillTree.I.IsReachable(u) && SkillTree.I.MeetsUnlock(u);
                bool open = !SkillTree.I.IsMaxed(u); // still something to buy (repeatable upgrades stay open)
                bool afford = open && reach && SkillTree.I.CanAfford(u);
                bool fused = SkillTree.I.IsFused(u);
                Color c = v.Color;
                if (fused || u.id == "prism_static") c = Palette.Rainbow(Time.unscaledTime * 0.2f);
                float a = reach || owned ? 1f : 0.35f;
                v.Border.color = new Color(c.r, c.g, c.b, owned ? 1f : a * 0.85f);
                v.Fill.color = owned ? Color.Lerp(Palette.Raised, c, 0.55f) : Palette.Panel;
                v.Icon.color = owned || reach ? Color.white : new Color(0.55f, 0.58f, 0.7f, 0.55f);
                if (u.IsPick)
                {
                    // Two small icons until you choose, then the one you chose.
                    UpgradeOption on = u.options[owned ? SkillTree.I.Pick(u) : 0];
                    float size = v.Root.sizeDelta.x;
                    bool one = owned && !fused;
                    if (fused) on = u.options[0];
                    v.Icon.sprite = UISprites.Icon(on.icon);
                    v.Icon.rectTransform.anchoredPosition = one ? Vector2.zero : new Vector2(-size * 0.19f, 0f);
                    v.Icon.rectTransform.sizeDelta = Vector2.one * size * (one ? 0.66f : 0.42f);
                    v.IconB.gameObject.SetActive(!one);
                    Tint(v.Icon, on);
                    Tint(v.IconB, u.options[1]);
                    v.IconB.color = Palette.WithAlpha(v.IconB.color, v.Icon.color.a);
                }
                bool showCost = u.id != SkillTree.CenterId && open;
                string lockLabel = SkillTree.I.LockText(u, true);
                v.Cost.text = !showCost ? "" : (reach ? CostText(u) : (!SkillTree.I.IsReachable(u) ? "LOCKED" : lockLabel ?? "LOCKED"));
                v.Cost.color = afford ? Palette.Gold : Palette.TextSoft;
                v.Glow.color = new Color(c.r, c.g, c.b, afford ? 0.35f : (owned ? 0.15f : 0f));
            }
            foreach (LineView l in lines)
            {
                UpgradeDef to = Balance.I.Upgrade(l.To);
                UpgradeDef from = Balance.I.Upgrade(l.From);
                bool show = to != null && from != null && SkillTree.I.IsVisible(to) && SkillTree.I.IsVisible(from)
                            && (SkillTree.I.Owns(l.From) || SkillTree.I.Owns(l.To) || SkillTree.I.RevealAll);
                if (l.Img.gameObject.activeSelf != show) l.Img.gameObject.SetActive(show);
                if (!show) continue;
                bool lit = SkillTree.I.Owns(l.From) && SkillTree.I.Owns(l.To);
                l.Img.color = lit ? Palette.WithAlpha(NodeColor(to), 0.85f) : Palette.Line;
            }
            if (grew && !userMoved) FitView();
            else if (viewFitted)
            {
                if (grew) Layout();
                ApplyView();
            }
            foreach (KeyValuePair<string, TextMeshProUGUI> h in branchHeads) if (h.Value != null) h.Value.text = BranchHead(h.Key);
            RefreshGoal();
            RefreshDetails();
        }

        private static void Tint(Image icon, UpgradeOption o)
        {
            if (!string.IsNullOrEmpty(o.tint)) icon.color = Palette.WithAlpha(Palette.Hex(o.tint), icon.color.a);
        }

        private static string CostText(UpgradeDef u)
        {
            if (u.IsFreePick) return "FREE";
            double cost = SkillTree.I.NextCost(u);
            if (u.deep) return cost.ToString("0") + " ECHO" + (cost == 1 ? "" : "ES");
            return NumberFormat.Format(cost) + (u.cores > 0 ? "  <color=#3BF0FF>" + u.cores + " CORE" + (u.cores == 1 ? "" : "S") + "</color>" : "");
        }

        /// <summary>Details panel cost: "1.2k Data + 2 Cores".</summary>
        public static string CostLong(UpgradeDef u)
        {
            if (u.deep || u.IsFreePick) return CostText(u);
            string data = NumberFormat.Format(SkillTree.I.NextCost(u)) + " DATA";
            return u.cores <= 0 ? data : data + "  <color=#3BF0FF>+ " + u.cores + " CORE" + (u.cores == 1 ? "" : "S") + "</color>";
        }

        private void RefreshDetails()
        {
            if (details == null) return;
            UpgradeDef u = focus;
            details.gameObject.SetActive(u != null);
            if (u == null) return;
            Color c = NodeColor(u);
            bool fused = SkillTree.I.IsFused(u);
            UpgradeOption picked = u.IsPick && SkillTree.I.Owns(u.id) ? u.options[SkillTree.I.Pick(u)] : null;
            string icon = picked != null ? picked.icon : u.icon;
            dIcon.sprite = UISprites.Icon(icon);
            dIcon.color = UISprites.IconTint(icon, c);
            if (picked != null) Tint(dIcon, picked);
            dName.text = fused ? "FUSED" : (picked != null ? picked.name : (u.IsPick ? "PICK ONE" : u.name));
            dBranch.text = Where(u);
            dBranch.color = c;
            bool owned = SkillTree.I.Level(u.id) > 0;
            dDesc.text = u.IsPick ? (owned && !fused ? u.options[SkillTree.I.Pick(u)].desc : Option(u, 0) + (fused ? "\n<color=#FFC42E>AND</color>\n" : "\n<color=#A9B6D3>OR</color>\n") + Option(u, 1)) : u.desc;
            if (u.echoes > 0) dDesc.text += "\n<color=#B9A2FF>+" + u.echoes + (u.echoes == 1 ? " Echo" : " Echoes") + " at dawn</color>";
            bool reach = SkillTree.I.IsReachable(u);
            bool unlock = SkillTree.I.MeetsUnlock(u);
            if (u.id == SkillTree.CenterId) dCost.text = "";
            else dCost.text = SkillTree.I.IsMaxed(u) ? "OWNED" : CostLong(u);
            string state = "";
            if (u.id == SkillTree.CenterId) { }
            else if (SkillTree.I.IsMaxed(u)) state = SkillTree.I.CanSwap(u) ? (ShowFuse ? "Click to swap or fuse." : "Click to swap. Free.") : "";
            else if (!unlock) state = SkillTree.I.LockText(u, false);
            else if (!reach) state = "Buy the one above first.";
            else if (!u.deep && GameManager.I.Cores < u.cores) state = "Needs " + (u.cores - GameManager.I.Cores) + " more Core" + (u.cores - GameManager.I.Cores == 1 ? "" : "s") + ".";
            else if (!SkillTree.I.CanAfford(u)) state = u.deep ? "Needs more Echoes." : "Needs more Data.";
            dState.text = state;
        }

        /// <summary>Fusing shows up once the Prism is open.</summary>
        public static bool ShowFuse { get { return GameStats.PrismUnlocked || GameManager.I.PrismCores > 0; } }

        private void Update()
        {
            if (nodes.Count == 0 || viewport == null) return;
            InputReader input = InputReader.I;
            if (cards != null && cards.IsOpen) return;
            if (input != null && Mathf.Abs(input.ScrollDelta) > 0.01f && ScreenInViewport(input.PointerPosition))
            {
                ZoomAt(Mathf.Pow(1.18f, input.ScrollDelta), ScreenToViewport(input.PointerPosition));
            }
            // Affordable nodes breathe; the focused one is outlined.
            float pulse = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 4f);
            GameObject sel = EventSystem.current != null ? EventSystem.current.currentSelectedGameObject : null;
            foreach (NodeView v in nodes)
            {
                if (!v.Visible) continue;
                bool afford = SkillTree.I.CanBuy(v.Def);
                float s = afford ? 1f + 0.04f * pulse : 1f;
                bool selected = sel == v.Button.gameObject;
                if (selected) s *= 1.1f;
                v.Root.localScale = Vector3.Lerp(v.Root.localScale, Vector3.one * s, 1f - Mathf.Exp(-12f * Time.unscaledDeltaTime));
                if (selected && focus != v.Def)
                {
                    Focus(v.Def);
                    EnsureNodeVisible(v);
                }
            }
        }
    }

    /// <summary>Drag on the tree background (or any node) to pan.</summary>
    public class TreeDrag : MonoBehaviour, IBeginDragHandler, IDragHandler
    {
        private TreeView view;

        public void Init(TreeView v)
        {
            view = v;
        }

        public void OnBeginDrag(PointerEventData e)
        {
        }

        public void OnDrag(PointerEventData e)
        {
            if (view != null) view.PanBy(e.delta);
        }
    }

    /// <summary>Hovering a node shows its details.</summary>
    public class NodeHover : MonoBehaviour, IPointerEnterHandler
    {
        private TreeView view;
        private UpgradeDef def;

        public void Init(TreeView v, UpgradeDef d)
        {
            view = v;
            def = d;
        }

        public void OnPointerEnter(PointerEventData e)
        {
            if (view != null) view.Focus(def);
            if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(gameObject);
        }
    }
}
