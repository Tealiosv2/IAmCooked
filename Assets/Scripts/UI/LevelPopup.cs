using System;
using System.Collections;
using System.Collections.Generic;
using ImCooked.Core;
using ImCooked.Scoring;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace ImCooked.UI
{
    /// <summary>
    /// The card a level opens: recipe name, best stars and score, the steps, and a Cook button. Click outside it, the
    /// close button or Escape to dismiss it.
    /// </summary>
    public class LevelPopup : MonoBehaviour
    {
        private const float PopSeconds = 0.18f;

        private static readonly Color PanelColor = new Color(1f, 0.97f, 0.9f);
        private static readonly Color BorderColor = new Color(0.45f, 0.28f, 0.16f);
        private static readonly Color InkColor = new Color(0.36f, 0.2f, 0.12f);
        private static readonly Color SoftInkColor = new Color(0.52f, 0.38f, 0.28f);
        private static readonly Color LockedColor = new Color(0.42f, 0.36f, 0.48f);
        private static readonly Color CookColor = new Color(0.34f, 0.68f, 0.28f);
        private static readonly Color DismissColor = new Color(0.58f, 0.54f, 0.5f);
        private static readonly Color CloseColor = new Color(0.86f, 0.27f, 0.22f);
        private static readonly Color StarEarned = new Color(1f, 0.8f, 0.16f);
        private static readonly Color StarEmpty = new Color(0.88f, 0.82f, 0.72f);

        private readonly Image[] _stars = new Image[3];

        private GameObject _root;
        private RectTransform _card;
        private Image _header;
        private Text _levelTitle;
        private Text _recipeName;
        private Text _best;
        private Text _steps;
        private Image _primary;
        private Text _primaryLabel;
        private LevelSlot _slot;
        private Coroutine _pop;

        /// <summary>Raised when Cook is clicked on a playable level.</summary>
        public event Action<LevelSlot> PlayRequested;

        public bool IsOpen => _root.activeSelf;

        private void Awake()
        {
            _root = UiFactory.CreateRect("Popup", transform).gameObject;
            UiFactory.Stretch((RectTransform)_root.transform);

            var dim = UiFactory.CreatePanel("Dim", _root.transform, new Color(0f, 0f, 0f, 0.55f));
            UiFactory.Stretch(dim.rectTransform);
            dim.raycastTarget = true;
            var dismiss = dim.gameObject.AddComponent<Button>();
            dismiss.transition = Selectable.Transition.None;
            dismiss.onClick.AddListener(Hide);

            _card = UiFactory.CreateRect("Card", _root.transform);
            UiFactory.Place(_card, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(680f, 640f));

            var border = UiFactory.CreateRoundedPanel("Border", _card, BorderColor);
            UiFactory.Stretch(border.rectTransform);
            border.rectTransform.offsetMin = new Vector2(-8f, -8f);
            border.rectTransform.offsetMax = new Vector2(8f, 8f);

            // Catches clicks on the card so they don't reach the dim layer and close it.
            var panel = UiFactory.CreateRoundedPanel("Panel", _card, PanelColor);
            UiFactory.Stretch(panel.rectTransform);
            panel.raycastTarget = true;

            _header = UiFactory.CreateRoundedPanel("Header", _card, Color.white);
            UiFactory.PlaceRow(_header.rectTransform, 24f, 104f, 24f);
            _levelTitle = UiFactory.CreateText("Level", _header.transform, 54, TextAnchor.MiddleCenter, Color.white,
                FontStyle.Bold);
            UiFactory.Stretch(_levelTitle.rectTransform);
            UiFactory.AddOutline(_levelTitle);

            _recipeName = UiFactory.CreateText("Recipe", _card, 46, TextAnchor.MiddleCenter, InkColor, FontStyle.Bold);
            UiFactory.PlaceRow(_recipeName.rectTransform, 148f, 64f, 30f);

            for (var i = 0; i < _stars.Length; i++)
            {
                var side = i - 1;
                var size = side == 0 ? 104f : 86f;
                _stars[i] = UiFactory.CreateSprite($"Star {i + 1}", _card, ProceduralSprites.Star, StarEmpty,
                    Vector2.zero, new Vector2(size, size));
                UiFactory.Place(_stars[i].rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 0.5f),
                    new Vector2(side * 124f, side == 0 ? -282f : -296f), new Vector2(size, size));
                _stars[i].rectTransform.localRotation = Quaternion.Euler(0f, 0f, -side * 12f);
            }

            _best = UiFactory.CreateText("Best", _card, 30, TextAnchor.MiddleCenter, InkColor);
            UiFactory.PlaceRow(_best.rectTransform, 364f, 44f, 40f);

            _steps = UiFactory.CreateText("Steps", _card, 24, TextAnchor.UpperCenter, SoftInkColor);
            UiFactory.PlaceRow(_steps.rectTransform, 420f, 70f, 50f);

            var primary = UiFactory.CreateButton("Cook", _card, "Cook!", CookColor);
            _primary = (Image)primary.targetGraphic;
            _primary.sprite = ProceduralSprites.RoundedRect;
            _primary.type = Image.Type.Sliced;
            _primaryLabel = primary.GetComponentInChildren<Text>();
            _primaryLabel.fontSize = 44;
            UiFactory.AddOutline(_primaryLabel);
            UiFactory.Place((RectTransform)primary.transform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                new Vector2(0f, 40f), new Vector2(320f, 96f));
            primary.onClick.AddListener(HandlePrimary);

            var closeRim = UiFactory.CreateSprite("Close", _card, ProceduralSprites.Circle, Color.white, Vector2.zero,
                Vector2.zero);
            UiFactory.Place(closeRim.rectTransform, new Vector2(1f, 1f), new Vector2(0.5f, 0.5f), new Vector2(-12f, -12f),
                new Vector2(80f, 80f));
            var close = UiFactory.CreateButton("Button", closeRim.transform, "×", CloseColor);
            ((Image)close.targetGraphic).sprite = ProceduralSprites.Circle;
            UiFactory.Place((RectTransform)close.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero,
                new Vector2(66f, 66f));
            close.GetComponentInChildren<Text>().fontSize = 48;
            close.onClick.AddListener(Hide);

            _root.SetActive(false);
        }

        private void Update()
        {
            if (IsOpen && Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
            {
                Hide();
            }
        }

        public void Show(LevelSlot slot)
        {
            _slot = slot;
            _root.SetActive(true);

            var recipe = slot.Entry.Recipe;
            _header.color = slot.CanPlay ? slot.Chapter.Color : LockedColor;
            _levelTitle.text = $"Level {slot.Number}";
            _recipeName.text = recipe != null ? recipe.DisplayName : "Coming Soon";
            for (var i = 0; i < _stars.Length; i++)
            {
                _stars[i].color = i < slot.Stars ? StarEarned : StarEmpty;
            }

            _best.text = BestLine(slot);
            _steps.text = recipe != null ? StepsLine(recipe) : "";
            _primaryLabel.text = slot.CanPlay ? "Cook!" : "OK";
            _primary.color = slot.CanPlay ? CookColor : DismissColor;

            if (_pop != null)
            {
                StopCoroutine(_pop);
            }

            _pop = StartCoroutine(PopIn());
        }

        public void Hide()
        {
            _root.SetActive(false);
        }

        private void HandlePrimary()
        {
            if (_slot != null && _slot.CanPlay)
            {
                PlayRequested?.Invoke(_slot);
                return;
            }

            Hide();
        }

        private IEnumerator PopIn()
        {
            for (var t = 0f; t < PopSeconds; t += Time.unscaledDeltaTime)
            {
                var eased = 1f - Mathf.Pow(1f - t / PopSeconds, 3f);
                _card.localScale = Vector3.one * Mathf.Lerp(0.85f, 1f, eased);
                yield return null;
            }

            _card.localScale = Vector3.one;
            _pop = null;
        }

        private static string BestLine(LevelSlot slot)
        {
            switch (slot.Status)
            {
                case LevelStatus.ComingSoon:
                    return "This recipe is still being written.";
                case LevelStatus.Locked:
                    return $"Earn Bronze on Level {slot.Number - 1} to unlock.";
            }

            var bronze = slot.Entry.Recipe.RankThresholds.Bronze;
            if (!slot.HasBest)
            {
                return $"Not cooked yet  ·  Bronze at {bronze:0}";
            }

            return slot.BestRank == Rank.None
                ? $"Best: {slot.BestTotal:0.##}  ·  Bronze at {bronze:0}"
                : $"Best: {slot.BestTotal:0.##}  ·  {slot.BestRank}";
        }

        private static string StepsLine(RecipeDefinition recipe)
        {
            var names = new List<string>();
            foreach (var step in recipe.Steps)
            {
                if (step != null)
                {
                    names.Add(step.DisplayName);
                }
            }

            return string.Join("  ›  ", names);
        }
    }
}
