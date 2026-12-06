using System.Collections;
using System.Collections.Generic;
using ImCooked.Core;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace ImCooked.UI
{
    /// <summary>
    /// The level map: a scrolling tablecloth with the recipes as numbered stops along a winding striped path, first
    /// level at the bottom, grouped under chapter banners. Cleared levels show their best rank as stars (Bronze one,
    /// Silver two, Gold three) and a chef's hat marks the level the player is up to. Clicking a level opens its card;
    /// Cook fades out and loads the level's scene. The Options button opens the options menu over the map.
    /// </summary>
    public class LevelSelectScreen : MonoBehaviour
    {
        private const float ColumnWidth = 1100f;
        private const float BottomMargin = 150f;
        private const float TopMargin = 280f;
        private const float BannerGap = 170f;
        private const float RoadWidth = 44f;
        private const float StripeLength = 26f;
        private const int SplineSteps = 24;
        private const float GinghamCell = 90f;

        private static readonly Color TableColor = new Color(0.34f, 0.21f, 0.13f);
        private static readonly Color PlankSeamColor = new Color(0.27f, 0.16f, 0.1f);
        private static readonly Color FrameColor = new Color(0.55f, 0.34f, 0.18f);
        private static readonly Color FrameTrimColor = new Color(0.7f, 0.47f, 0.26f);
        private static readonly Color ClothLight = new Color(1f, 0.96f, 0.84f);
        private static readonly Color ClothDark = new Color(0.98f, 0.84f, 0.66f);
        private static readonly Color RoadOutline = new Color(0.33f, 0.2f, 0.14f);
        private static readonly Color RoadWhite = new Color(1f, 0.99f, 0.95f);
        private static readonly Color CreamColor = new Color(1f, 0.95f, 0.84f);
        private static readonly Color InkColor = new Color(0.36f, 0.2f, 0.12f);

        [SerializeField] private LevelMapDefinition _map;

        [Tooltip("Vertical distance between neighbouring levels.")]
        [SerializeField, Min(120f)] private float _levelSpacing = 180f;

        [Tooltip("How far the path swings either side of the center.")]
        [SerializeField, Range(0f, 400f)] private float _pathSwing = 300f;

        [SerializeField, Min(0f)] private float _fadeSeconds = 0.35f;

        [Tooltip("Debug: open every playable level whatever the saved progress.")]
        [SerializeField] private bool _unlockAll;

        private ScrollRect _scroll;
        private RectTransform _content;
        private LevelPopup _popup;
        private OptionsScreen _options;
        private Text _starCount;
        private Texture2D _gingham;
        private bool _loading;

        private void Awake()
        {
            _gingham = ProceduralSprites.CreateGingham(ClothLight, ClothDark);
            BuildTable();
            BuildMapColumn();
            BuildHeader();

            var popupLayer = UiFactory.CreateRect("Popup Layer", transform);
            UiFactory.Stretch(popupLayer);
            _popup = popupLayer.gameObject.AddComponent<LevelPopup>();
            _popup.PlayRequested += Play;

            var optionsLayer = UiFactory.CreateRect("Options Layer", transform);
            UiFactory.Stretch(optionsLayer);
            _options = optionsLayer.gameObject.AddComponent<OptionsScreen>();
            _options.CookbookReset += BuildMap;
        }

        private void Start()
        {
            if (_map == null)
            {
                Debug.LogError("LevelSelectScreen: no level map assigned.", this);
                return;
            }

            BuildMap();
            GameEvents.RaiseFadeRequested(1f, 0f);
            GameEvents.RaiseFadeRequested(0f, _fadeSeconds);
        }

        private void OnDestroy()
        {
            if (_gingham != null)
            {
                Destroy(_gingham);
            }
        }

        private void BuildTable()
        {
            var table = UiFactory.CreatePanel("Table", transform, TableColor);
            UiFactory.Stretch(table.rectTransform);
            for (var i = -6; i <= 6; i++)
            {
                var seam = UiFactory.CreatePanel("Plank Seam", table.transform, PlankSeamColor);
                seam.rectTransform.anchorMin = new Vector2(0.5f, 0f);
                seam.rectTransform.anchorMax = new Vector2(0.5f, 1f);
                seam.rectTransform.sizeDelta = new Vector2(5f, 0f);
                seam.rectTransform.anchoredPosition = new Vector2(i * 180f + 90f, 0f);
            }
        }

        private void BuildMapColumn()
        {
            var column = UiFactory.CreateRect("Map", transform);
            column.anchorMin = new Vector2(0.5f, 0f);
            column.anchorMax = new Vector2(0.5f, 1f);
            column.sizeDelta = new Vector2(ColumnWidth, 0f);
            column.anchoredPosition = Vector2.zero;

            var viewport = UiFactory.CreateRect("Viewport", column);
            UiFactory.Stretch(viewport);
            viewport.gameObject.AddComponent<RectMask2D>();

            // Bottom-anchored, so the first level starts in view and the map grows upwards.
            _content = UiFactory.CreateRect("Content", viewport);
            _content.anchorMin = Vector2.zero;
            _content.anchorMax = new Vector2(1f, 0f);
            _content.pivot = new Vector2(0.5f, 0f);
            _content.sizeDelta = Vector2.zero;

            _scroll = column.gameObject.AddComponent<ScrollRect>();
            _scroll.viewport = viewport;
            _scroll.content = _content;
            _scroll.horizontal = false;
            _scroll.vertical = true;
            _scroll.movementType = ScrollRect.MovementType.Elastic;
            _scroll.scrollSensitivity = 12f;

            AddFrame(column, 0f);
            AddFrame(column, 1f);
        }

        private static void AddFrame(RectTransform column, float side)
        {
            var frame = UiFactory.CreatePanel("Frame", column, FrameColor);
            frame.rectTransform.anchorMin = new Vector2(side, 0f);
            frame.rectTransform.anchorMax = new Vector2(side, 1f);
            frame.rectTransform.sizeDelta = new Vector2(36f, 0f);
            frame.rectTransform.anchoredPosition = Vector2.zero;

            var trim = UiFactory.CreatePanel("Trim", frame.transform, FrameTrimColor);
            trim.rectTransform.anchorMin = new Vector2(0.5f, 0f);
            trim.rectTransform.anchorMax = new Vector2(0.5f, 1f);
            trim.rectTransform.sizeDelta = new Vector2(8f, 0f);
            trim.rectTransform.anchoredPosition = Vector2.zero;
        }

        private void BuildHeader()
        {
            var title = UiFactory.CreateText("Title", transform, 76, TextAnchor.UpperLeft, CreamColor, FontStyle.Bold);
            UiFactory.Place(title.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(48f, -36f),
                new Vector2(380f, 180f));
            title.text = "I Am\nCooked";
            title.lineSpacing = 0.9f;
            UiFactory.AddOutline(title);

            var pill = UiFactory.CreateRoundedPanel("Stars", transform, CreamColor);
            UiFactory.Place(pill.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(48f, -236f),
                new Vector2(250f, 76f));
            var icon = UiFactory.CreateSprite("Icon", pill.transform, ProceduralSprites.Star, new Color(1f, 0.8f, 0.16f),
                Vector2.zero, Vector2.zero);
            UiFactory.Place(icon.rectTransform, new Vector2(0f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(42f, 2f),
                new Vector2(62f, 62f));
            _starCount = UiFactory.CreateText("Count", pill.transform, 36, TextAnchor.MiddleLeft, InkColor, FontStyle.Bold);
            UiFactory.Stretch(_starCount.rectTransform);
            _starCount.rectTransform.offsetMin = new Vector2(84f, 0f);

            var options = UiFactory.CreateButton("Options", transform, "Options", CreamColor);
            var face = (Image)options.targetGraphic;
            face.sprite = ProceduralSprites.RoundedRect;
            face.type = Image.Type.Sliced;
            UiFactory.Place((RectTransform)options.transform, new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(48f, -332f), new Vector2(250f, 76f));
            var gear = UiFactory.CreateSprite("Icon", options.transform, ProceduralSprites.Gear, InkColor, Vector2.zero,
                Vector2.zero);
            UiFactory.Place(gear.rectTransform, new Vector2(0f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(42f, 0f),
                new Vector2(56f, 56f));
            var label = options.GetComponentInChildren<Text>();
            label.color = InkColor;
            label.fontSize = 36;
            label.alignment = TextAnchor.MiddleLeft;
            label.rectTransform.offsetMin = new Vector2(84f, 0f);
            options.onClick.AddListener(OpenOptions);

            var hint = UiFactory.CreateText("Hint", transform, 24, TextAnchor.LowerLeft, new Color(1f, 0.95f, 0.84f, 0.75f));
            UiFactory.Place(hint.rectTransform, new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(48f, 40f),
                new Vector2(380f, 90f));
            hint.text = "Scroll to explore the map.\nClick a level to cook it.";
        }

        private void BuildMap()
        {
            foreach (Transform child in _content)
            {
                Destroy(child.gameObject);
            }

            var slots = LevelProgression.BuildSlots(_map, _unlockAll);
            var current = LevelProgression.FindCurrent(slots);

            // The save lists what's open (GDD 16.3); not while the debug switch opens everything.
            if (!_unlockAll && LevelProgression.RecordUnlocks(slots, SaveService.Current))
            {
                SaveService.Save();
            }

            // Levels zigzag upwards; a chapter's banner sits in a gap below its first level.
            var positions = new List<Vector2>(slots.Count);
            var banners = new List<(LevelSlot firstLevel, float y)>();
            var y = BottomMargin;
            for (var i = 0; i < slots.Count; i++)
            {
                if (i > 0)
                {
                    y += _levelSpacing;
                }

                if (i == 0 || slots[i].ChapterIndex != slots[i - 1].ChapterIndex)
                {
                    banners.Add((slots[i], y));
                    y += BannerGap;
                }

                positions.Add(new Vector2(Mathf.Sin(i * 0.95f) * _pathSwing, y));
            }

            // Creation order is draw order: cloth, path, banners over the path, then the levels.
            var height = y + TopMargin;
            _content.sizeDelta = new Vector2(0f, height);
            CreateTablecloth(height);
            CreatePath(slots, positions);
            foreach (var (firstLevel, bannerY) in banners)
            {
                CreateBanner(firstLevel, bannerY);
            }

            var stars = 0;
            var maxStars = 0;
            LevelNodeView currentView = null;
            for (var i = 0; i < slots.Count; i++)
            {
                var view = LevelNodeView.Create(_content, slots[i], positions[i], slots[i] == current, _popup.Show);
                if (slots[i] == current)
                {
                    currentView = view;
                }

                stars += slots[i].Stars;
                maxStars += slots[i].Entry.IsPlayable ? 3 : 0;
            }

            // Drawn last so its hat isn't hidden under the next level up.
            if (currentView != null)
            {
                currentView.transform.SetAsLastSibling();
            }

            _starCount.text = $"{stars} / {maxStars}";
            ScrollTo(current != null ? positions[current.Number - 1].y : 0f);
        }

        private void CreateTablecloth(float height)
        {
            var cloth = new GameObject("Tablecloth", typeof(RectTransform), typeof(RawImage)).GetComponent<RawImage>();
            cloth.transform.SetParent(_content, false);
            UiFactory.Stretch(cloth.rectTransform);
            cloth.texture = _gingham;
            cloth.uvRect = new Rect(0f, 0f, ColumnWidth / GinghamCell, height / GinghamCell);

            // Left as a raycast target: dragging anywhere on the cloth scrolls the map.
            cloth.raycastTarget = true;
        }

        private void CreatePath(IReadOnlyList<LevelSlot> slots, IReadOnlyList<Vector2> positions)
        {
            if (positions.Count < 2)
            {
                return;
            }

            // A Catmull-Rom curve through the levels, densely sampled. spans[k] is the level a sample leaves from.
            var curve = new List<Vector2>();
            var spans = new List<int>();
            for (var i = 0; i < positions.Count - 1; i++)
            {
                var p1 = positions[i];
                var p2 = positions[i + 1];
                var p0 = i > 0 ? positions[i - 1] : 2f * p1 - p2;
                var p3 = i + 2 < positions.Count ? positions[i + 2] : 2f * p2 - p1;
                for (var s = 0; s < SplineSteps; s++)
                {
                    curve.Add(CatmullRom(p0, p1, p2, p3, s / (float)SplineSteps));
                    spans.Add(i);
                }
            }

            curve.Add(positions[positions.Count - 1]);
            spans.Add(positions.Count - 2);

            // Resampled at even stripe lengths, alternating white with the color of the chapter it leads into.
            var points = new List<Vector2> { curve[0] };
            var fills = new List<Color>();
            var sinceLast = 0f;
            for (var k = 1; k < curve.Count; k++)
            {
                var from = curve[k - 1];
                var to = curve[k];
                var length = Vector2.Distance(from, to);
                var along = 0f;
                while (length - along >= StripeLength - sinceLast)
                {
                    along += StripeLength - sinceLast;
                    sinceLast = 0f;
                    points.Add(Vector2.Lerp(from, to, along / length));
                    fills.Add(StripeColor(fills.Count, slots[spans[k - 1] + 1]));
                }

                sinceLast += length - along;
            }

            if (sinceLast > 1f)
            {
                points.Add(curve[curve.Count - 1]);
                fills.Add(StripeColor(fills.Count, slots[slots.Count - 1]));
            }

            // Spans the whole content with its origin at the bottom center, the same origin the levels are placed from.
            var rect = UiFactory.CreateRect("Path", _content);
            UiFactory.Stretch(rect);
            rect.pivot = new Vector2(0.5f, 0f);

            // Graphic's RequireComponent doesn't add the renderer to a runtime-added subclass, so add it first.
            rect.gameObject.AddComponent<CanvasRenderer>();
            var path = rect.gameObject.AddComponent<StripedPathGraphic>();
            path.raycastTarget = false;
            path.SetPath(points, fills, RoadWidth, 6f, RoadOutline);
        }

        private static Color StripeColor(int index, LevelSlot leadsTo)
        {
            return index % 2 == 0 ? leadsTo.Chapter.Color : RoadWhite;
        }

        private static Vector2 CatmullRom(Vector2 p0, Vector2 p1, Vector2 p2, Vector2 p3, float t)
        {
            var t2 = t * t;
            var t3 = t2 * t;
            return 0.5f * (2f * p1 + (p2 - p0) * t + (2f * p0 - 5f * p1 + 4f * p2 - p3) * t2 +
                           (3f * p1 - p0 - 3f * p2 + p3) * t3);
        }

        private void CreateBanner(LevelSlot firstLevel, float y)
        {
            var color = firstLevel.Chapter.Color;
            var dark = new Color(color.r * 0.7f, color.g * 0.7f, color.b * 0.7f);

            var banner = UiFactory.CreateRect($"Chapter {firstLevel.ChapterIndex + 1} Banner", _content);
            UiFactory.Place(banner, new Vector2(0.5f, 0f), new Vector2(0.5f, 0.5f), new Vector2(0f, y),
                new Vector2(560f, 84f));

            // Ribbon tails tucked behind the ends.
            for (var side = -1; side <= 1; side += 2)
            {
                var tail = UiFactory.CreateRoundedPanel("Tail", banner, dark);
                UiFactory.Place(tail.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                    new Vector2(side * 282f, -16f), new Vector2(110f, 66f));
            }

            var shadow = UiFactory.CreateRoundedPanel("Shadow", banner, new Color(0f, 0f, 0f, 0.2f));
            UiFactory.Stretch(shadow.rectTransform);
            shadow.rectTransform.anchoredPosition = new Vector2(0f, -7f);
            var body = UiFactory.CreateRoundedPanel("Body", banner, color);
            UiFactory.Stretch(body.rectTransform);

            var label = UiFactory.CreateText("Title", banner, 34, TextAnchor.MiddleCenter, Color.white, FontStyle.Bold);
            UiFactory.Stretch(label.rectTransform);
            label.text = $"Chapter {firstLevel.ChapterIndex + 1}  ·  {firstLevel.Chapter.Title}";
            UiFactory.AddOutline(label);
        }

        private void ScrollTo(float contentY)
        {
            Canvas.ForceUpdateCanvases();
            var viewportHeight = _scroll.viewport.rect.height;
            var scrollable = _content.rect.height - viewportHeight;
            _scroll.StopMovement();
            _scroll.verticalNormalizedPosition =
                scrollable > 0f ? Mathf.Clamp01((contentY - viewportHeight * 0.5f) / scrollable) : 0f;
        }

        private void OpenOptions()
        {
            if (!_loading)
            {
                _options.Show();
            }
        }

        private void Play(LevelSlot slot)
        {
            if (_loading || !slot.CanPlay)
            {
                return;
            }

            var scene = slot.Entry.SceneName;
            if (!Application.CanStreamedLevelBeLoaded(scene))
            {
                Debug.LogError($"LevelSelectScreen: scene '{scene}' for level {slot.Number} is not in the build settings.",
                    this);
                return;
            }

            StartCoroutine(LoadLevel(scene));
        }

        private IEnumerator LoadLevel(string scene)
        {
            _loading = true;
            GameEvents.RaiseFadeRequested(1f, _fadeSeconds);
            yield return new WaitForSecondsRealtime(_fadeSeconds);
            SceneManager.LoadScene(scene);
        }

        // The same as Options > Reset Cookbook: ranks and unlocks go, the options stay.
        [ContextMenu("Clear Saved Progress")]
        private void ClearSavedProgress()
        {
            SaveService.ResetProgress();
            if (Application.isPlaying && _map != null && _content != null)
            {
                BuildMap();
            }
        }
    }
}
