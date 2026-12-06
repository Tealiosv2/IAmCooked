using System;
using ImCooked.Core;
using UnityEngine;
using UnityEngine.UI;

namespace ImCooked.UI
{
    /// <summary>
    /// One round level button on the map: its number, the stars earned on it, and a bouncing chef's hat on the level
    /// the player is up to.
    /// </summary>
    public class LevelNodeView : MonoBehaviour
    {
        public const float Size = 112f;

        private const float HatHeight = Size * 0.5f + 44f;

        private static readonly Color LockedFill = new Color(0.31f, 0.25f, 0.37f);
        private static readonly Color LockedRim = new Color(0.76f, 0.72f, 0.79f);
        private static readonly Color StarEarned = new Color(1f, 0.8f, 0.16f);
        private static readonly Color StarEmpty = new Color(0.6f, 0.55f, 0.52f, 0.8f);

        private LevelSlot _slot;
        private Action<LevelSlot> _onClick;
        private RectTransform _body;
        private RectTransform _hat;

        public static LevelNodeView Create(Transform parent, LevelSlot slot, Vector2 position, bool isCurrent,
            Action<LevelSlot> onClick)
        {
            var rect = UiFactory.CreateRect($"Level {slot.Number}", parent);
            UiFactory.Place(rect, new Vector2(0.5f, 0f), new Vector2(0.5f, 0.5f), position, new Vector2(Size, Size));
            var view = rect.gameObject.AddComponent<LevelNodeView>();
            view.Build(slot, isCurrent, onClick);
            return view;
        }

        private void Build(LevelSlot slot, bool isCurrent, Action<LevelSlot> onClick)
        {
            _slot = slot;
            _onClick = onClick;

            _body = UiFactory.CreateRect("Body", transform);
            UiFactory.Stretch(_body);

            var playable = slot.CanPlay;
            UiFactory.CreateSprite("Shadow", _body, ProceduralSprites.Circle, new Color(0f, 0f, 0f, 0.25f),
                new Vector2(0f, -7f), new Vector2(Size, Size));
            var rim = UiFactory.CreateSprite("Rim", _body, ProceduralSprites.Circle, playable ? Color.white : LockedRim,
                Vector2.zero, new Vector2(Size, Size));
            rim.raycastTarget = true;
            var fill = UiFactory.CreateSprite("Fill", _body, ProceduralSprites.Circle,
                playable ? slot.Chapter.Color : LockedFill, Vector2.zero, new Vector2(Size - 18f, Size - 18f));
            UiFactory.CreateSprite("Gloss", _body, ProceduralSprites.Circle, new Color(1f, 1f, 1f, 0.35f),
                new Vector2(0f, 22f), new Vector2(58f, 28f));

            // Locked and coming-soon levels stay blank, so the open ones stand out.
            if (playable)
            {
                var number = UiFactory.CreateText("Number", _body, 46, TextAnchor.MiddleCenter, Color.white, FontStyle.Bold);
                UiFactory.Stretch(number.rectTransform);
                number.text = slot.Number.ToString();
                UiFactory.AddOutline(number);
            }

            if (slot.Status == LevelStatus.Completed)
            {
                AddStars(slot.Stars);
            }

            if (isCurrent)
            {
                _hat = UiFactory.CreateSprite("Chef Hat", transform, ProceduralSprites.ChefHat, Color.white,
                    new Vector2(0f, HatHeight), new Vector2(96f, 96f)).rectTransform;
            }

            var button = gameObject.AddComponent<Button>();
            button.targetGraphic = fill;
            button.onClick.AddListener(HandleClick);
        }

        private void AddStars(int earned)
        {
            for (var i = 0; i < 3; i++)
            {
                var side = i - 1;
                var size = side == 0 ? 46f : 40f;
                var star = UiFactory.CreateSprite($"Star {i + 1}", transform, ProceduralSprites.Star,
                    i < earned ? StarEarned : StarEmpty, new Vector2(side * 38f, -Size * 0.5f - (side == 0 ? 12f : 4f)),
                    new Vector2(size, size));
                star.rectTransform.localRotation = Quaternion.Euler(0f, 0f, -side * 14f);
            }
        }

        private void Update()
        {
            if (_hat == null)
            {
                return;
            }

            var time = Time.unscaledTime;
            _body.localScale = Vector3.one * (1f + 0.05f * Mathf.Sin(time * 4f));
            _hat.anchoredPosition = new Vector2(0f, HatHeight + Mathf.Abs(Mathf.Sin(time * 3f)) * 14f);
        }

        private void HandleClick()
        {
            _onClick?.Invoke(_slot);
        }
    }
}
