using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace SignalLost
{
    /// <summary>
    /// The two big cards behind every A-or-B upgrade. Buying means choosing a side; opening an owned one
    /// again swaps sides for free, or fuses both with Prism Cores. Free picks (new kinds of Static) have no close button.
    /// </summary>
    public class PickCards : MonoBehaviour
    {
        private UpgradeDef def;
        private TreeView tree;

        public bool IsOpen { get { return gameObject.activeSelf; } }
        /// <summary>True while the cards cover the screen (the tutorial hides its arrow then).</summary>
        public static bool Showing { get { return current != null && current.gameObject.activeInHierarchy; } }
        private static PickCards current;
        public UpgradeDef Def { get { return def; } }

        public static PickCards Create(Transform parent, TreeView owner)
        {
            RectTransform rt = UIFactory.Stretch(UIFactory.Rect("PickCards", parent));
            PickCards p = rt.gameObject.AddComponent<PickCards>();
            p.tree = owner;
            rt.gameObject.SetActive(false);
            current = p;
            return p;
        }

        public void Open(UpgradeDef u)
        {
            def = u;
            foreach (Transform c in transform) Destroy(c.gameObject);
            gameObject.SetActive(true);
            transform.SetAsLastSibling();
            bool owned = SkillTree.I.Owns(u.id);
            Color color = TreeView.NodeColor(u);
            bool fuse = owned && SkillTree.I.CanFuse(u) && TreeView.ShowFuse;

            Image dim = UIFactory.Image(transform, "Dim", UISprites.Square, Palette.Ink, true);
            UIFactory.Stretch(dim.rectTransform);
            UIContrast.Tag(dim, UIContrast.Role.Backdrop);

            TextMeshProUGUI title = UIFactory.Heading(transform, "Title", fuse ? "SWAP OR FUSE" : owned ? "SWAP FOR FREE" : (u.IsFreePick ? "NEW STATIC: PICK ONE" : "PICK ONE"), 60f, Color.white);
            UIFactory.Place(title.rectTransform, UIFactory.Center, UIFactory.Center, new Vector2(0f, 390f), new Vector2(1200f, 76f));
            string sub = owned ? "" : (u.IsFreePick ? "FREE" : TreeView.CostLong(u));
            TextMeshProUGUI cost = UIFactory.OutlineText(transform, "Cost", sub, 34f, Palette.Gold);
            UIFactory.Place(cost.rectTransform, UIFactory.Center, UIFactory.Center, new Vector2(0f, 328f), new Vector2(900f, 44f));

            Button first = null;
            for (int i = 0; i < u.options.Count; i++)
            {
                Button b = Card(u.options[i], i, owned && SkillTree.I.Pick(u) == i, color, new Vector2(i == 0 ? -300f : 300f, 40f));
                if (first == null) first = b;
            }
            TextMeshProUGUI or = UIFactory.Heading(transform, "Or", fuse ? "+" : "OR", 44f, fuse ? Color.white : Palette.TextSoft);
            UIFactory.Place(or.rectTransform, UIFactory.Center, UIFactory.Center, new Vector2(0f, 40f), new Vector2(90f, 60f));
            if (!string.IsNullOrEmpty(u.note))
            {
                TextMeshProUGUI note = UIFactory.Text(transform, "Note", u.note, 26f, Palette.TextSoft);
                UIFactory.Place(note.rectTransform, UIFactory.Center, UIFactory.Center, new Vector2(0f, -240f), new Vector2(1000f, 36f));
            }
            if (fuse)
            {
                int price = SkillTree.FuseCost(u), have = GameManager.I.PrismCores;
                Button f = UIFactory.MenuButton(transform, "Fuse", "FUSE: GET BOTH", 32f, Fuse, new Vector2(520f, 84f), Color.white);
                UIFactory.Place((RectTransform)f.transform, UIFactory.Center, UIFactory.Center, new Vector2(0f, -286f), new Vector2(520f, 84f));
                f.interactable = have >= price;
                f.transform.Find("Label").GetComponent<TextMeshProUGUI>().alpha = have >= price ? 1f : 0.4f;
                Image coreIcon = UIFactory.Icon(f.transform, "prism_core", Color.white, 60f);
                UIFactory.Place(coreIcon.rectTransform, UIFactory.MidLeft, UIFactory.MidLeft, new Vector2(16f, 0f), new Vector2(60f, 60f));
                TextMeshProUGUI need = UIFactory.Text(transform, "FuseCost", price + " PRISM CORE" + (price == 1 ? "" : "S") + "   (you have " + have + ")", 26f, have >= price ? Color.white : Palette.TextSoft);
                UIFactory.Place(need.rectTransform, UIFactory.Center, UIFactory.Center, new Vector2(0f, -350f), new Vector2(900f, 34f));
            }
            if (!u.IsFreePick)
            {
                Button back = UIFactory.MenuButton(transform, "Back", "BACK", 28f, Close, new Vector2(260f, 70f));
                UIFactory.Place((RectTransform)back.transform, UIFactory.Center, UIFactory.Center, new Vector2(0f, fuse ? -416f : -300f), new Vector2(260f, 70f));
            }
            AudioManager.Play("boop", 1.3f, 0.6f);
            if (EventSystem.current != null && first != null) EventSystem.current.SetSelectedGameObject(first.gameObject);
        }

        private Button Card(UpgradeOption o, int index, bool current, Color color, Vector2 pos)
        {
            Color tint = string.IsNullOrEmpty(o.tint) ? color : Palette.Hex(o.tint);
            Button b = UIFactory.Button(transform, "Card" + index, null, 0f, () => Choose(index), Palette.Raised, current ? Palette.Good : tint);
            RectTransform rt = (RectTransform)b.transform;
            UIFactory.Place(rt, UIFactory.Center, UIFactory.Center, pos, new Vector2(470f, 500f));
            Image glow = UIFactory.Image(rt, "Glow", UISprites.Glow, Palette.WithAlpha(tint, 0.35f), false);
            UIFactory.Place(glow.rectTransform, UIFactory.TopCenter, UIFactory.TopCenter, new Vector2(0f, 0f), new Vector2(380f, 300f));
            Image icon = UIFactory.Image(rt, "Icon", UISprites.Icon(o.icon), string.IsNullOrEmpty(o.tint) ? UISprites.IconTint(o.icon, color) : tint, false);
            UIFactory.Place(icon.rectTransform, UIFactory.TopCenter, UIFactory.TopCenter, new Vector2(0f, -40f), new Vector2(200f, 200f));
            icon.preserveAspect = true;
            TextMeshProUGUI name = UIFactory.OutlineText(rt, "Name", o.name, 40f, Color.white);
            UIFactory.Place(name.rectTransform, UIFactory.TopCenter, UIFactory.TopCenter, new Vector2(0f, -262f), new Vector2(440f, 50f));
            name.enableAutoSizing = true;
            name.fontSizeMin = 26f;
            name.fontSizeMax = 40f;
            TextMeshProUGUI desc = UIFactory.Text(rt, "Desc", o.desc, 30f, Palette.TextSoft, TextAlignmentOptions.Top);
            UIFactory.Place(desc.rectTransform, UIFactory.TopCenter, UIFactory.TopCenter, new Vector2(0f, -322f), new Vector2(410f, 110f));
            desc.enableWordWrapping = true;
            if (current)
            {
                TextMeshProUGUI on = UIFactory.OutlineText(rt, "On", "ON", 30f, Palette.Good);
                UIFactory.Place(on.rectTransform, UIFactory.BottomCenter, UIFactory.BottomCenter, new Vector2(0f, 18f), new Vector2(200f, 40f));
            }
            Juice.StampIn(rt, 0.2f + 0.08f * index);
            return b;
        }

        private void Choose(int index)
        {
            UpgradeDef u = def;
            if (SkillTree.I.Owns(u.id))
            {
                SkillTree.I.Swap(u, index);
                Close();
                return;
            }
            if (!SkillTree.I.TryBuy(u, index)) return;
            AudioManager.Play("level_up", 1.1f, 0.6f);
            Close();
            tree.Celebrate(u);
        }

        private void Fuse()
        {
            UpgradeDef u = def;
            if (!SkillTree.I.Fuse(u)) return;
            Close();
            Juice.Shake(0.15f, 0.35f);
            RevealCard.Show("prism_core", "FUSED", "BOTH SIDES", SkillTree.I.DisplayName(u), Color.white, "prism_core");
        }

        public void Close()
        {
            if (!IsOpen) return;
            gameObject.SetActive(false);
            tree.AfterPick();
        }
    }
}
