using UnityEngine;
using UnityEngine.UI;

namespace ImCooked.UI
{
    /// <summary>Helpers for building placeholder uGUI at runtime with the built-in font (no TMP import needed).</summary>
    public static class UiFactory
    {
        private static Font _font;

        public static Font Font
        {
            get
            {
                if (_font == null)
                {
                    _font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                }

                return _font;
            }
        }

        public static RectTransform CreateRect(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            return (RectTransform)go.transform;
        }

        public static void Stretch(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }

        public static void Place(RectTransform rect, Vector2 anchor, Vector2 pivot, Vector2 position, Vector2 size)
        {
            rect.anchorMin = anchor;
            rect.anchorMax = anchor;
            rect.pivot = pivot;
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
        }

        /// <summary>Stretches horizontally inside the parent with padding, at a fixed distance from the parent's top.</summary>
        public static void PlaceRow(RectTransform rect, float top, float height, float padding)
        {
            rect.anchorMin = new Vector2(0f, 1f);
            rect.anchorMax = new Vector2(1f, 1f);
            rect.pivot = new Vector2(0.5f, 1f);
            rect.offsetMin = new Vector2(padding, -top - height);
            rect.offsetMax = new Vector2(-padding, -top);
        }

        public static Image CreatePanel(string name, Transform parent, Color color)
        {
            var image = CreateRect(name, parent).gameObject.AddComponent<Image>();
            image.color = color;
            image.raycastTarget = false;
            return image;
        }

        /// <summary>A sprite image centered on its parent's center, ignoring raycasts.</summary>
        public static Image CreateSprite(string name, Transform parent, Sprite sprite, Color color, Vector2 position,
            Vector2 size)
        {
            var image = CreatePanel(name, parent, color);
            image.sprite = sprite;
            Place(image.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), position, size);
            return image;
        }

        /// <summary>A panel with rounded corners (nine-sliced, so any size keeps the same corners).</summary>
        public static Image CreateRoundedPanel(string name, Transform parent, Color color)
        {
            var image = CreatePanel(name, parent, color);
            image.sprite = ProceduralSprites.RoundedRect;
            image.type = Image.Type.Sliced;
            return image;
        }

        public static Text CreateText(string name, Transform parent, int fontSize, TextAnchor alignment, Color color,
            FontStyle style = FontStyle.Normal)
        {
            var text = CreateRect(name, parent).gameObject.AddComponent<Text>();
            text.font = Font;
            text.fontSize = fontSize;
            text.fontStyle = style;
            text.alignment = alignment;
            text.color = color;
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            text.raycastTarget = false;
            return text;
        }

        public static Button CreateButton(string name, Transform parent, string label, Color color)
        {
            var image = CreatePanel(name, parent, color);
            image.raycastTarget = true;
            var button = image.gameObject.AddComponent<Button>();
            button.targetGraphic = image;

            var text = CreateText("Label", image.transform, 30, TextAnchor.MiddleCenter, Color.white, FontStyle.Bold);
            Stretch(text.rectTransform);
            text.text = label;
            return button;
        }

        /// <summary>A rounded button with a big outlined label, like the menu cards' main buttons.</summary>
        public static Button CreateRoundedButton(string name, Transform parent, string label, Color color, int fontSize = 36)
        {
            var button = CreateButton(name, parent, label, color);
            var image = (Image)button.targetGraphic;
            image.sprite = ProceduralSprites.RoundedRect;
            image.type = Image.Type.Sliced;
            var text = button.GetComponentInChildren<Text>();
            text.fontSize = fontSize;
            AddOutline(text);
            return button;
        }

        public static void AddOutline(Graphic graphic)
        {
            var outline = graphic.gameObject.AddComponent<Outline>();
            outline.effectColor = new Color(0f, 0f, 0f, 0.85f);
            outline.effectDistance = new Vector2(2f, -2f);
        }
    }
}
