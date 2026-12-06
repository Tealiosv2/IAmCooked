using System;
using ImCooked.Core;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace ImCooked.UI
{
    /// <summary>
    /// The Options menu (GDD 11.5): Master, Music, SFX and Ambient volume, the window mode, and Reset Cookbook behind a
    /// confirmation. Changes apply at once and are saved when the menu closes. The level map and the pause menu each
    /// open their own; Back, the close button, a click outside the card or Escape closes it.
    /// </summary>
    public class OptionsScreen : MonoBehaviour
    {
        private const float HandleSize = 40f;
        private const float BarHeight = 18f;
        private const string AutoSaveNote = "Auto-save is on: progress saves after every recipe.";

        private static readonly string[] ChannelNames = { "Master", "Music", "SFX", "Ambient" };

        private static readonly Color TitleColor = new Color(0.95f, 0.58f, 0.2f);
        private static readonly Color TrackColor = new Color(0.87f, 0.8f, 0.7f);
        private static readonly Color AccentColor = new Color(0.95f, 0.58f, 0.2f);
        private static readonly Color HandleRimColor = new Color(0.45f, 0.28f, 0.16f);
        private static readonly Color BackColor = new Color(0.34f, 0.68f, 0.28f);
        private static readonly Color EraseColor = new Color(0.86f, 0.27f, 0.22f);
        private static readonly Color CancelColor = new Color(0.58f, 0.54f, 0.5f);

        private readonly Slider[] _sliders = new Slider[ChannelNames.Length];
        private readonly Text[] _values = new Text[ChannelNames.Length];

        private ModalCard _menu;
        private ModalCard _confirm;
        private Text _windowMode;
        private Text _note;
        private bool _changed;

        /// <summary>Raised after the menu closes and its changes are saved.</summary>
        public event Action Closed;

        /// <summary>Raised when Reset Cookbook has erased the saved progress.</summary>
        public event Action CookbookReset;

        public bool IsOpen => _menu.IsOpen;

        private void Awake()
        {
            _menu = ModalCard.Create("Options", transform, new Vector2(760f, 740f), "Options", TitleColor, Hide);
            for (var i = 0; i < ChannelNames.Length; i++)
            {
                AddVolumeRow((VolumeChannel)i, 150f + i * 72f);
            }

            AddWindowRow(450f);
            _note = _menu.AddText("Save Note", 540f, 40f, 26, ModalCard.SoftInkColor);
            _menu.AddButton("Reset Cookbook", EraseColor, -165f, 40f, 300f, AskToReset);
            _menu.AddButton("Back", BackColor, 165f, 40f, 300f, Hide);

            // Created second, so it draws over the menu.
            _confirm = ModalCard.Create("Reset Confirmation", transform, new Vector2(720f, 420f), "Reset Cookbook?",
                EraseColor, CloseConfirmation);
            _confirm.AddText("Warning", 146f, 110f, 28, ModalCard.InkColor).text =
                "Every rank, star and unlock will be erased.\nYour options stay. This can't be undone.";
            _confirm.AddButton("Cancel", CancelColor, -160f, 40f, 280f, CloseConfirmation);
            _confirm.AddButton("Erase", EraseColor, 160f, 40f, 280f, ResetCookbook);
        }

        private void Update()
        {
            if (!IsOpen || Keyboard.current == null || !Keyboard.current.escapeKey.wasPressedThisFrame)
            {
                return;
            }

            if (_confirm.IsOpen)
            {
                CloseConfirmation();
            }
            else
            {
                Hide();
            }
        }

        public void Show()
        {
            var options = SaveService.Current.Options;
            for (var i = 0; i < _sliders.Length; i++)
            {
                var volume = options.GetVolume((VolumeChannel)i);
                _sliders[i].SetValueWithoutNotify(volume);
                _values[i].text = volume.ToString();
            }

            ShowWindowMode();
            _note.text = AutoSaveNote;
            _menu.Show();
            StartCoroutine(_menu.PopIn());
        }

        public void Hide()
        {
            if (!IsOpen)
            {
                return;
            }

            _confirm.Hide();
            _menu.Hide();
            if (_changed)
            {
                _changed = false;
                SaveService.Save();
            }

            Closed?.Invoke();
        }

        private void AddVolumeRow(VolumeChannel channel, float top)
        {
            var index = (int)channel;
            var row = UiFactory.CreateRect($"{ChannelNames[index]} Row", _menu.Card);
            UiFactory.PlaceRow(row, top, 60f, 56f);

            var label = UiFactory.CreateText("Label", row, 32, TextAnchor.MiddleLeft, ModalCard.InkColor, FontStyle.Bold);
            SetColumn(label.rectTransform, 0f, 0.26f);
            label.text = ChannelNames[index];

            var slider = CreateSlider(row);
            SetColumn((RectTransform)slider.transform, 0.27f, 0.86f);
            slider.onValueChanged.AddListener(value => SetVolume(channel, Mathf.RoundToInt(value)));
            _sliders[index] = slider;

            _values[index] = UiFactory.CreateText("Value", row, 32, TextAnchor.MiddleRight, ModalCard.InkColor,
                FontStyle.Bold);
            SetColumn(_values[index].rectTransform, 0.86f, 1f);
        }

        private void SetVolume(VolumeChannel channel, int volume)
        {
            SaveService.Current.Options.SetVolume(channel, volume);
            _values[(int)channel].text = volume.ToString();
            _changed = true;
            GameEvents.RaiseOptionsChanged();
        }

        // A 0-100 slider: a thin rounded track, an orange fill up to a ringed handle, and a clear hit area the full
        // height of the row so the track is easy to click.
        private static Slider CreateSlider(Transform parent)
        {
            var hitArea = UiFactory.CreatePanel("Slider", parent, Color.clear);
            hitArea.raycastTarget = true;
            var root = hitArea.rectTransform;

            var track = UiFactory.CreateRoundedPanel("Track", root, TrackColor);
            track.pixelsPerUnitMultiplier = 2.5f;
            PlaceBar(track.rectTransform, 0f, BarHeight);

            // The slider moves the fill's right anchor; reaching back half a handle ends it under the handle's center.
            var fillArea = UiFactory.CreateRect("Fill Area", root);
            PlaceBar(fillArea, HandleSize * 0.5f, BarHeight);
            var fill = UiFactory.CreateRoundedPanel("Fill", fillArea, AccentColor);
            fill.pixelsPerUnitMultiplier = 2.5f;
            UiFactory.Stretch(fill.rectTransform);
            fill.rectTransform.offsetMin = new Vector2(-HandleSize * 0.5f, 0f);

            var handleArea = UiFactory.CreateRect("Handle Area", root);
            PlaceBar(handleArea, HandleSize * 0.5f, HandleSize);
            var handle = UiFactory.CreateSprite("Handle", handleArea, ProceduralSprites.Circle, HandleRimColor,
                Vector2.zero, new Vector2(HandleSize, 0f));
            UiFactory.CreateSprite("Face", handle.transform, ProceduralSprites.Circle, Color.white, Vector2.zero,
                new Vector2(HandleSize - 12f, HandleSize - 12f));

            var slider = root.gameObject.AddComponent<Slider>();
            slider.fillRect = fill.rectTransform;
            slider.handleRect = handle.rectTransform;
            slider.targetGraphic = handle;
            slider.direction = Slider.Direction.LeftToRight;
            slider.minValue = 0f;
            slider.maxValue = 100f;
            slider.wholeNumbers = true;
            return slider;
        }

        // Full width less an inset at each end, a fixed height, centered vertically.
        private static void PlaceBar(RectTransform rect, float inset, float height)
        {
            rect.anchorMin = new Vector2(0f, 0.5f);
            rect.anchorMax = new Vector2(1f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = Vector2.zero;
            rect.sizeDelta = new Vector2(-2f * inset, height);
        }

        private void AddWindowRow(float top)
        {
            var row = UiFactory.CreateRect("Window Row", _menu.Card);
            UiFactory.PlaceRow(row, top, 64f, 56f);

            var label = UiFactory.CreateText("Label", row, 32, TextAnchor.MiddleLeft, ModalCard.InkColor, FontStyle.Bold);
            SetColumn(label.rectTransform, 0f, 0.26f);
            label.text = "Window";

            var picker = UiFactory.CreateRect("Picker", row);
            SetColumn(picker, 0.27f, 1f);
            AddArrow(picker, "Previous", "‹", 0f, -1);
            AddArrow(picker, "Next", "›", 1f, 1);

            _windowMode = UiFactory.CreateText("Mode", picker, 32, TextAnchor.MiddleCenter, ModalCard.InkColor,
                FontStyle.Bold);
            UiFactory.Stretch(_windowMode.rectTransform);
        }

        private void AddArrow(RectTransform picker, string name, string glyph, float side, int step)
        {
            var button = UiFactory.CreateButton(name, picker, glyph, AccentColor);
            ((Image)button.targetGraphic).sprite = ProceduralSprites.Circle;
            UiFactory.Place((RectTransform)button.transform, new Vector2(side, 0.5f), new Vector2(side, 0.5f),
                Vector2.zero, new Vector2(60f, 60f));
            var text = button.GetComponentInChildren<Text>();
            text.fontSize = 48;
            UiFactory.AddOutline(text);
            button.onClick.AddListener(() => StepWindowMode(step));
        }

        private void StepWindowMode(int step)
        {
            var options = SaveService.Current.Options;
            var count = Enum.GetValues(typeof(WindowMode)).Length;
            options.WindowMode = (WindowMode)(((int)options.WindowMode + step + count) % count);
            DisplaySettings.Apply(options.WindowMode);
            _changed = true;
            ShowWindowMode();
            GameEvents.RaiseOptionsChanged();
        }

        private void ShowWindowMode()
        {
            _windowMode.text = SaveService.Current.Options.WindowMode.ToString();
        }

        private void AskToReset()
        {
            _confirm.Show();
            StartCoroutine(_confirm.PopIn());
        }

        private void CloseConfirmation()
        {
            _confirm.Hide();
        }

        private void ResetCookbook()
        {
            SaveService.ResetProgress();
            _confirm.Hide();
            _note.text = "Cookbook reset: every recipe starts fresh.";
            CookbookReset?.Invoke();
        }

        private static void SetColumn(RectTransform rect, float from, float to)
        {
            rect.anchorMin = new Vector2(from, 0f);
            rect.anchorMax = new Vector2(to, 1f);
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }
    }
}
