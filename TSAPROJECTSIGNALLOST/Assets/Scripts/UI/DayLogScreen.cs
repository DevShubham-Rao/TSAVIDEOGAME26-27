using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace SignalLost
{
    /// <summary>
    /// The Day Log on screen: a small card beside the shift report (the last days as bars), and the full
    /// history over it (every day, money in and out, what was bought, unlocked and reached) with an export
    /// button. Everything shown comes from <see cref="DayLog"/>.
    /// </summary>
    public class DayLogScreen : MonoBehaviour
    {
        private const int PerPage = 10;
        private static readonly float[] Columns = { 110f, 250f, 390f, 530f, 670f, 810f };
        private static DayLogScreen current;

        public static bool IsOpen { get { return current != null; } }

        private RectTransform panel, table, detail;
        private TextMeshProUGUI pageText, exportText;
        private List<DayRecord> days;
        private int page;
        private DayRecord selected;
        private GameObject returnTo;

        /// <summary>Newest first.</summary>
        private static List<DayRecord> Days()
        {
            List<DayRecord> all = DayLog.All();
            all.Reverse();
            return all;
        }

        private static string DayName(DayRecord r, bool runs) { return runs ? "R" + r.run + "  DAY " + r.day : "DAY " + r.day; }

        private static bool SeveralRuns(List<DayRecord> l) { return l.Count > 0 && (l[0].run != l[l.Count - 1].run || l[0].run > 1); }

        // ---------------- the small card ----------------

        public static void FillCard(RectTransform card)
        {
            foreach (Transform c in card) if (c.name != "Border") Destroy(c.gameObject);
            TextMeshProUGUI head = UIFactory.Heading(card, "Head", "DAY LOG", 32f, Color.white, TextAlignmentOptions.Left);
            UIFactory.Place(head.rectTransform, UIFactory.TopLeft, UIFactory.TopLeft, new Vector2(28f, -22f), new Vector2(300f, 42f));
            TextMeshProUGUI sub = UIFactory.Text(card, "Sub", "Data earned", 18f, Palette.TextSoft, TextAlignmentOptions.Right);
            UIFactory.Place(sub.rectTransform, UIFactory.TopRight, UIFactory.TopRight, new Vector2(-28f, -32f), new Vector2(200f, 26f));
            List<DayRecord> list = Days();
            bool runs = SeveralRuns(list);
            int n = Mathf.Min(8, list.Count);
            double best = 1d;
            for (int i = 0; i < n; i++) best = System.Math.Max(best, list[i].earned);
            for (int i = 0; i < n; i++)
            {
                DayRecord r = list[i];
                float y = -86f - i * 50f;
                TextMeshProUGUI d = UIFactory.Text(card, "Day", DayName(r, runs), 22f, i == 0 ? Color.white : Palette.TextSoft, TextAlignmentOptions.Left);
                UIFactory.Place(d.rectTransform, UIFactory.TopLeft, UIFactory.TopLeft, new Vector2(28f, y), new Vector2(130f, 34f));
                Image bar = UIFactory.Bar(card, "Bar", i == 0 ? Palette.Accent : Palette.WithAlpha(Palette.Accent, 0.55f), out Image fill);
                UIFactory.Place(bar.rectTransform, UIFactory.TopLeft, UIFactory.TopLeft, new Vector2(160f, y - 6f), new Vector2(190f, 22f));
                fill.fillAmount = (float)(r.earned / best);
                TextMeshProUGUI v = UIFactory.Text(card, "Earned", "+" + NumberFormat.Format(r.earned), 22f, i == 0 ? Palette.Accent : Palette.TextSoft, TextAlignmentOptions.Right);
                UIFactory.Place(v.rectTransform, UIFactory.TopRight, UIFactory.TopRight, new Vector2(-28f, y), new Vector2(116f, 34f));
            }
            Button open = UIFactory.MenuButton(card, "OpenLog", "ALL DAYS", 24f, Open, new Vector2(280f, 60f));
            UIFactory.Place((RectTransform)open.transform, UIFactory.BottomCenter, UIFactory.BottomCenter, new Vector2(0f, 26f), new Vector2(280f, 60f));
        }

        // ---------------- the full log ----------------

        public static void Open()
        {
            if (current != null || UIManager.I == null) return;
            RectTransform rt = UIFactory.Stretch(UIFactory.Rect("DayLogScreen", UIManager.I.transform));
            current = rt.gameObject.AddComponent<DayLogScreen>();
            current.returnTo = EventSystem.current != null ? EventSystem.current.currentSelectedGameObject : null;
            current.Build();
            AudioManager.Play("whoosh", 0.9f, 0.4f);
        }

        public static void CloseIfOpen()
        {
            if (current == null) return;
            GameObject back = current.returnTo;
            Destroy(current.gameObject);
            current = null;
            if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(back);
        }

        private void OnDestroy() { if (current == this) current = null; }

        private void Build()
        {
            days = Days();
            Image dim = UIFactory.Image(transform, "Dim", UISprites.Square, Palette.WithAlpha(Palette.Ink, 0.92f), true);
            UIFactory.Stretch(dim.rectTransform);
            UIContrast.Tag(dim, UIContrast.Role.Backdrop);
            Image p = UIFactory.Panel(transform, "Panel", Palette.Panel, null, true);
            panel = p.rectTransform;
            UIFactory.Place(panel, UIFactory.Center, UIFactory.Center, Vector2.zero, new Vector2(1500f, 860f));
            UIFactory.Tape(panel);
            TextMeshProUGUI head = UIFactory.Heading(panel, "Title", "DAY LOG", 56f, Color.white, TextAlignmentOptions.Left);
            UIFactory.Place(head.rectTransform, UIFactory.TopLeft, UIFactory.TopLeft, new Vector2(40f, -30f), new Vector2(600f, 70f));

            table = UIFactory.Place(UIFactory.Rect("Table", panel), UIFactory.TopLeft, UIFactory.TopLeft, new Vector2(40f, -120f), new Vector2(900f, 600f));
            Image side = UIFactory.Image(panel, "Detail", UISprites.PlateFill, Palette.Well, false);
            detail = side.rectTransform;
            UIFactory.Place(detail, UIFactory.TopRight, UIFactory.TopRight, new Vector2(-40f, -120f), new Vector2(490f, 600f));

            Button export = UIFactory.MenuButton(panel, "Export", "EXPORT", 26f, () => { exportText.text = DayLog.Export(); AudioManager.Play("solved", 1.1f, 0.5f); }, new Vector2(240f, 66f));
            UIFactory.Place((RectTransform)export.transform, UIFactory.BottomLeft, UIFactory.BottomLeft, new Vector2(40f, 34f), new Vector2(240f, 66f));
            exportText = UIFactory.Text(panel, "ExportText", "Saves every day as a spreadsheet.", 18f, Palette.TextSoft, TextAlignmentOptions.Left);
            UIFactory.Place(exportText.rectTransform, UIFactory.BottomLeft, UIFactory.BottomLeft, new Vector2(300f, 34f), new Vector2(560f, 66f));
            exportText.enableWordWrapping = true;
            exportText.enableAutoSizing = true;
            exportText.fontSizeMin = 13f;
            exportText.fontSizeMax = 18f;
            Button back = UIFactory.MenuButton(panel, "Back", "BACK", 28f, CloseIfOpen, new Vector2(260f, 66f));
            UIFactory.Place((RectTransform)back.transform, UIFactory.BottomRight, UIFactory.BottomRight, new Vector2(-40f, 34f), new Vector2(260f, 66f));
            UIFactory.Primary(back);
            if (days.Count > PerPage)
            {
                Button newer = UIFactory.Button(panel, "Newer", "<", 28f, () => Turn(-1), Palette.Raised, null);
                UIFactory.Place((RectTransform)newer.transform, UIFactory.TopLeft, UIFactory.TopLeft, new Vector2(700f, -40f), new Vector2(60f, 54f));
                Button older = UIFactory.Button(panel, "Older", ">", 28f, () => Turn(1), Palette.Raised, null);
                UIFactory.Place((RectTransform)older.transform, UIFactory.TopLeft, UIFactory.TopLeft, new Vector2(880f, -40f), new Vector2(60f, 54f));
                pageText = UIFactory.Text(panel, "Page", "", 22f, Palette.TextSoft);
                UIFactory.Place(pageText.rectTransform, UIFactory.TopLeft, UIFactory.TopLeft, new Vector2(764f, -40f), new Vector2(112f, 54f));
            }
            selected = days.Count > 0 ? days[0] : null;
            FillTable();
            if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(back.gameObject);
        }

        private void Turn(int by)
        {
            int last = (days.Count - 1) / PerPage;
            page = Mathf.Clamp(page + by, 0, last);
            FillTable();
        }

        private static void Cell(Transform row, string text, float x, Color color, bool head)
        {
            TextMeshProUGUI t = UIFactory.Text(row, "Cell", text, head ? 18f : 26f, color, TextAlignmentOptions.Right);
            UIFactory.Place(t.rectTransform, UIFactory.MidLeft, UIFactory.MidRight, new Vector2(x + 60f, 0f), new Vector2(138f, 40f));
            t.enableWordWrapping = false;
        }

        private void FillTable()
        {
            foreach (Transform c in table) Destroy(c.gameObject);
            if (pageText != null) pageText.text = (page + 1) + " / " + ((days.Count - 1) / PerPage + 1);
            RectTransform head = UIFactory.Place(UIFactory.Rect("Head", table), UIFactory.TopLeft, UIFactory.TopLeft, Vector2.zero, new Vector2(900f, 40f));
            string[] names = { "START", "EARNED", "SPENT", "NET", "END" };
            for (int i = 0; i < names.Length; i++) Cell(head, names[i], Columns[i + 1], Palette.TextSoft, true);
            if (days.Count == 0)
            {
                TextMeshProUGUI none = UIFactory.Text(table, "None", "Finish a day to start the log.", 26f, Palette.TextSoft);
                UIFactory.Stretch(none.rectTransform);
            }
            bool runs = SeveralRuns(days);
            for (int i = 0; i < PerPage && page * PerPage + i < days.Count; i++)
            {
                DayRecord r = days[page * PerPage + i];
                bool on = r == selected;
                Button row = UIFactory.Button(table, "Row" + i, null, 0f, () => { selected = r; FillTable(); }, on ? Palette.Raised : Palette.Panel, on ? Palette.Accent : Palette.WithAlpha(Palette.Line, 0.5f));
                UIFactory.Place((RectTransform)row.transform, UIFactory.TopLeft, UIFactory.TopLeft, new Vector2(0f, -44f - i * 55f), new Vector2(900f, 50f));
                TextMeshProUGUI name = UIFactory.Heading(row.transform, "Day", DayName(r, runs), 26f, on ? Palette.Accent : Color.white, TextAlignmentOptions.Left);
                UIFactory.Place(name.rectTransform, UIFactory.MidLeft, UIFactory.MidLeft, new Vector2(18f, 0f), new Vector2(170f, 40f));
                name.enableWordWrapping = false;
                Cell(row.transform, NumberFormat.Format(r.start), Columns[1], Palette.TextSoft, false);
                Cell(row.transform, "+" + NumberFormat.Format(r.earned), Columns[2], Palette.Good, false);
                Cell(row.transform, r.spent > 0d ? "-" + NumberFormat.Format(r.spent) : "0", Columns[3], r.spent > 0d ? Palette.Bad : Palette.TextSoft, false);
                Cell(row.transform, (r.Net() >= 0d ? "+" : "") + NumberFormat.Format(r.Net()), Columns[4], Color.white, false);
                Cell(row.transform, NumberFormat.Format(r.end), Columns[5], Palette.Accent, false);
            }
            FillDetail();
        }

        private void FillDetail()
        {
            foreach (Transform c in detail) Destroy(c.gameObject);
            if (selected == null) return;
            DayRecord r = selected;
            TextMeshProUGUI h = UIFactory.Heading(detail, "Day", "DAY " + r.day + (r.tier > 0 ? "   <size=60%><color=#" + ColorUtility.ToHtmlStringRGB(Palette.Tier(r.tier)) + ">TIER " + r.tier + "</color></size>" : ""), 40f, Color.white, TextAlignmentOptions.Left);
            UIFactory.Place(h.rectTransform, UIFactory.TopLeft, UIFactory.TopLeft, new Vector2(26f, -18f), new Vector2(440f, 50f));
            List<string> got = new List<string>();
            if (r.cores > 0) got.Add("<color=#3BF0FF>+" + r.cores + " Core" + (r.cores == 1 ? "" : "s") + "</color>");
            if (r.echoes > 0) got.Add("<color=#B9A2FF>+" + r.echoes + " Echo" + (r.echoes == 1 ? "" : "es") + "</color>");
            if (r.prismCores > 0) got.Add("+" + r.prismCores + " Prism Core" + (r.prismCores == 1 ? "" : "s"));
            string s = "Popped " + r.popped + "    Sorted " + r.sorted + "    Best combo " + r.bestCombo + "    Signal " + r.signal + "%";
            s += Block("REWARDS", got) + Block("BOUGHT", r.bought) + Block("UNLOCKED", r.unlocks) + Block("MILESTONES", r.milestones);
            TextMeshProUGUI t = UIFactory.Text(detail, "Text", s, 22f, Color.white, TextAlignmentOptions.TopLeft, FontStyles.Normal);
            UIFactory.Place(t.rectTransform, UIFactory.TopLeft, UIFactory.TopLeft, new Vector2(26f, -78f), new Vector2(440f, 506f));
            t.enableWordWrapping = true;
            t.enableAutoSizing = true;
            t.fontSizeMin = 14f;
            t.fontSizeMax = 22f;
        }

        private static string Block(string title, List<string> lines)
        {
            return lines.Count == 0 ? "" : "\n\n<size=80%><color=#7C89A8>" + title + "</color></size>\n" + string.Join(",  ", lines);
        }
    }
}
