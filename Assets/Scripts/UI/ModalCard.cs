using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace ImCooked.UI
{
    /// <summary>
    /// A cream, wood-rimmed card with a colored title bar over a dimmed screen: the look of the level card, shared by
    /// the options, pause and confirmation menus. The dim layer swallows every click behind the card.
    /// </summary>
    public sealed class ModalCard
    {
        public static readonly Color InkColor = new Color(0.36f, 0.2f, 0.12f);
        public static readonly Color SoftInkColor = new Color(0.52f, 0.38f, 0.28f);

        private const float PopSeconds = 0.18f;

        private static readonly Color PanelColor = new Color(1f, 0.97f, 0.9f);
        private static readonly Color BorderColor = new Color(0.45f, 0.28f, 0.16f);
        private static readonly Color CloseColor = new Color(0.86f, 0.27f, 0.22f);

        private ModalCard(GameObject root, RectTransform card, Text title)
        {
            Root = root;
            Card = card;
            Title = title;
        }

        public GameObject Root { get; }

        /// <summary>The card itself; lay the content out in it, below the 128-unit title bar.</summary>
        public RectTransform Card { get; }

        public Text Title { get; }
        public bool IsOpen => Root.activeSelf;

        /// <summary>Builds the card, hidden, stretched over <paramref name="parent"/>.</summary>
        /// <param name="dismiss">Called by a click outside the card or on its close button. Null for a card that has
        /// neither, so it can only be left through its own buttons.</param>
        public static ModalCard Create(string name, Transform parent, Vector2 size, string title, Color titleColor,
            Action dismiss)
        {
            var root = UiFactory.CreateRect(name, parent);
            UiFactory.Stretch(root);

            var dim = UiFactory.CreatePanel("Dim", root, new Color(0f, 0f, 0f, 0.55f));
            UiFactory.Stretch(dim.rectTransform);
            dim.raycastTarget = true;
            if (dismiss != null)
            {
                var outside = dim.gameObject.AddComponent<Button>();
                outside.transition = Selectable.Transition.None;
                outside.onClick.AddListener(() => dismiss());
            }

            var card = UiFactory.CreateRect("Card", root);
            UiFactory.Place(card, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, size);

            var border = UiFactory.CreateRoundedPanel("Border", card, BorderColor);
            UiFactory.Stretch(border.rectTransform);
            border.rectTransform.offsetMin = new Vector2(-8f, -8f);
            border.rectTransform.offsetMax = new Vector2(8f, 8f);

            // Catches clicks on the card so they don't reach the dim layer and dismiss it.
            var panel = UiFactory.CreateRoundedPanel("Panel", card, PanelColor);
            UiFactory.Stretch(panel.rectTransform);
            panel.raycastTarget = true;

            var bar = UiFactory.CreateRoundedPanel("Title Bar", card, titleColor);
            UiFactory.PlaceRow(bar.rectTransform, 24f, 96f, 24f);
            var text = UiFactory.CreateText("Title", bar.transform, 50, TextAnchor.MiddleCenter, Color.white, FontStyle.Bold);
            UiFactory.Stretch(text.rectTransform);
            text.text = title;
            UiFactory.AddOutline(text);

            if (dismiss != null)
            {
                AddCloseButton(card, dismiss);
            }

            root.gameObject.SetActive(false);
            return new ModalCard(root.gameObject, card, text);
        }

        /// <summary>A line of text across the card, <paramref name="top"/> units below its top edge.</summary>
        public Text AddText(string name, float top, float height, int fontSize, Color color, FontStyle style = FontStyle.Normal)
        {
            var text = UiFactory.CreateText(name, Card, fontSize, TextAnchor.MiddleCenter, color, style);
            UiFactory.PlaceRow(text.rectTransform, top, height, 40f);
            return text;
        }

        /// <summary>A rounded button centered on <paramref name="x"/>, its bottom edge <paramref name="bottom"/> units above
        /// the card's bottom.</summary>
        public Button AddButton(string label, Color color, float x, float bottom, float width, Action onClick)
        {
            var button = UiFactory.CreateRoundedButton(label, Card, label, color);
            UiFactory.Place((RectTransform)button.transform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                new Vector2(x, bottom), new Vector2(width, 88f));
            button.onClick.AddListener(() => onClick());
            return button;
        }

        public void Show()
        {
            Root.SetActive(true);
        }

        public void Hide()
        {
            Root.SetActive(false);
        }

        /// <summary>A quick scale-up as the card opens. Unscaled, so it plays while the game is paused.</summary>
        public IEnumerator PopIn()
        {
            for (var t = 0f; t < PopSeconds; t += Time.unscaledDeltaTime)
            {
                var eased = 1f - Mathf.Pow(1f - t / PopSeconds, 3f);
                Card.localScale = Vector3.one * Mathf.Lerp(0.85f, 1f, eased);
                yield return null;
            }

            Card.localScale = Vector3.one;
        }

        private static void AddCloseButton(RectTransform card, Action dismiss)
        {
            var rim = UiFactory.CreateSprite("Close", card, ProceduralSprites.Circle, Color.white, Vector2.zero, Vector2.zero);
            UiFactory.Place(rim.rectTransform, new Vector2(1f, 1f), new Vector2(0.5f, 0.5f), new Vector2(-12f, -12f),
                new Vector2(80f, 80f));
            var close = UiFactory.CreateButton("Button", rim.transform, "×", CloseColor);
            ((Image)close.targetGraphic).sprite = ProceduralSprites.Circle;
            UiFactory.Place((RectTransform)close.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero,
                new Vector2(66f, 66f));
            close.GetComponentInChildren<Text>().fontSize = 48;
            close.onClick.AddListener(() => dismiss());
        }
    }
}
