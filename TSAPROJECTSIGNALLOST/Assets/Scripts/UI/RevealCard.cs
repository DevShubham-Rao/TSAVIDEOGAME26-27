using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SignalLost
{
    /// <summary>
    /// The big moments (a new tier, the Prism, the first Prism Core, Deep Signal): one plate stamps in at the
    /// center, holds for two seconds and leaves by itself. It never blocks a click. Several wait their turn.
    /// </summary>
    public class RevealCard : MonoBehaviour
    {
        private struct Item { public string Icon, Kicker, Title, Line, Sound; public Color Color; }

        private static RevealCard current;
        private static readonly Queue<Item> Waiting = new Queue<Item>();

        public static bool Showing { get { return current != null; } }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() { current = null; Waiting.Clear(); }

        public static void Show(string icon, string kicker, string title, string line, Color color, string sound = "tier_up")
        {
            Waiting.Enqueue(new Item { Icon = icon, Kicker = kicker, Title = title, Line = line, Color = color, Sound = sound });
            if (current == null) Next();
        }

        private static void Next()
        {
            current = null;
            if (Waiting.Count == 0 || UIManager.I == null) return;
            RectTransform rt = UIFactory.Place(UIFactory.Rect("RevealCard", UIManager.I.transform), UIFactory.Center, UIFactory.Center, new Vector2(0f, 60f), new Vector2(760f, 250f));
            current = rt.gameObject.AddComponent<RevealCard>();
            current.StartCoroutine(current.Play(Waiting.Dequeue()));
        }

        private IEnumerator Play(Item it)
        {
            RectTransform rt = (RectTransform)transform;
            CanvasGroup group = UIFactory.Group(gameObject);
            group.blocksRaycasts = false;
            group.interactable = false;
            Image panel = UIFactory.Panel(rt, "Panel", Palette.Panel, it.Color, false);
            UIFactory.Stretch(panel.rectTransform);
            UIFactory.Tape(panel.transform).color = it.Color;
            Image icon = UIFactory.Icon(rt, it.Icon, it.Color, 170f);
            UIFactory.Place(icon.rectTransform, UIFactory.MidLeft, UIFactory.MidLeft, new Vector2(28f, -4f), new Vector2(170f, 170f));
            TextMeshProUGUI k = UIFactory.Text(rt, "Kicker", it.Kicker, 22f, Palette.TextSoft, TextAlignmentOptions.Left);
            UIFactory.Place(k.rectTransform, UIFactory.TopLeft, UIFactory.TopLeft, new Vector2(224f, -44f), new Vector2(510f, 30f));
            TextMeshProUGUI t = UIFactory.Heading(rt, "Title", it.Title, 56f, it.Color, TextAlignmentOptions.Left);
            UIFactory.Place(t.rectTransform, UIFactory.TopLeft, UIFactory.TopLeft, new Vector2(224f, -76f), new Vector2(510f, 70f));
            t.enableAutoSizing = true;
            t.fontSizeMin = 32f;
            t.fontSizeMax = 56f;
            TextMeshProUGUI l = UIFactory.Text(rt, "Line", it.Line, 26f, Color.white, TextAlignmentOptions.TopLeft);
            UIFactory.Place(l.rectTransform, UIFactory.TopLeft, UIFactory.TopLeft, new Vector2(224f, -152f), new Vector2(510f, 70f));
            l.enableWordWrapping = true;

            AudioManager.Play(it.Sound);
            Juice.StampIn(rt, 0.35f);
            Juice.PunchScale(icon.transform, 1.3f, 0.5f);
            UIFactory.Burst(icon.rectTransform, it.Color, 26);
            yield return new WaitForSecondsRealtime(Waiting.Count > 0 ? 1.8f : 2.6f);
            for (float a = 0f; a < 0.25f; a += Time.unscaledDeltaTime)
            {
                group.alpha = 1f - a / 0.25f;
                yield return null;
            }
            Destroy(gameObject);
            Next();
        }

        private void OnDestroy() { if (current == this) current = null; }
    }
}
