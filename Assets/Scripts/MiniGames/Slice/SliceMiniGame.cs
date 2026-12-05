using System.Collections;
using System.Collections.Generic;
using ImCooked.Core;
using ImCooked.Scoring;
using UnityEngine;

namespace ImCooked.MiniGames
{
    /// <summary>
    /// Slice: ingredients come to the board one at a time. Each cut is a swipe across the ingredient, scored by how far
    /// the swipe's midpoint lands from the guide line. Every cut lands, so the player is never stuck; bad cuts leave
    /// uneven pieces and lopsided slices that carry into the Arrange step.
    /// </summary>
    public class SliceMiniGame : DragMiniGame
    {
        private const float CutGap = 0.035f;
        private const float MinPiece = 0.05f;
        private const float TrayZ = -1.42f;
        private const float TraySliceDiameter = 0.3f;
        private const float TraySpacing = 0.36f;
        private const float SlideDistance = 4.5f;

        private static readonly Color BoardColor = new Color(0.86f, 0.7f, 0.48f);
        private static readonly Color TrayColor = new Color(0.72f, 0.74f, 0.78f);
        private static readonly Color GuideColor = new Color(1f, 0.92f, 0.2f);
        private static readonly Color FutureGuideColor = new Color(0.5f, 0.47f, 0.36f);
        private static readonly Color TrailColor = new Color(0.95f, 0.3f, 0.25f);
        private static readonly Color BladeColor = new Color(0.82f, 0.84f, 0.88f);
        private static readonly Color HandleColor = new Color(0.25f, 0.15f, 0.1f);

        private readonly List<IngredientDefinition> _queue = new List<IngredientDefinition>();
        private readonly List<float> _cuts = new List<float>();
        private readonly List<GameObject> _guides = new List<GameObject>();
        private readonly List<GameObject> _pieces = new List<GameObject>();
        private Transform _ingredientRoot;
        private Transform _knife;
        private Transform _trail;
        private int _ingredientIndex;
        private int _cutIndex;
        private int _traySliceCount;
        private float _length;
        private float _thickness;
        private float _displayScale;
        private bool _isSwiping;

        public bool IsAcceptingInput { get; private set; }

        /// <summary>World position of the current guide line on top of the ingredient.</summary>
        public Vector3 CurrentGuidePoint => _ingredientRoot != null
            ? _ingredientRoot.TransformPoint(new Vector3(IdealCutX(_cutIndex), _thickness, 0f))
            : transform.position;

        public float CurrentThickness => _thickness;

        private SliceStepConfig Config => (SliceStepConfig)Step.Config;
        private IngredientDefinition CurrentIngredient => _queue[_ingredientIndex];

        protected override void OnDragGameBegin()
        {
            BuildStation();
            BuildQueue();
            if (_queue.Count == 0)
            {
                Debug.LogWarning($"{Config.name} has nothing to slice; skipping.", Config);
                Complete();
                return;
            }

            StartCoroutine(BringInRoutine());
        }

        private void Update()
        {
            if (_knife == null || !PointerInput.TryGetPosition(out var screenPosition))
            {
                return;
            }

            var height = _thickness + (_isSwiping ? 0.06f : 0.45f);
            if (TryProjectToHeight(screenPosition, height, out var point))
            {
                _knife.position = point;
            }
        }

        private void BuildStation()
        {
            Greybox.Create(PrimitiveType.Cube, "Counter", transform, new Vector3(0f, -0.62f, -0.3f), new Vector3(8f, 1f, 4f),
                new Color(0.85f, 0.83f, 0.78f));
            Greybox.Create(PrimitiveType.Cube, "Cutting Board", transform, new Vector3(0f, -0.06f, 0f), new Vector3(3.6f, 0.12f, 1.75f), BoardColor);
            Greybox.Create(PrimitiveType.Cube, "Slice Tray", transform, new Vector3(0f, 0.02f, TrayZ), new Vector3(4.7f, 0.04f, 0.42f), TrayColor);

            _knife = new GameObject("Knife").transform;
            _knife.SetParent(transform, false);
            Greybox.Create(PrimitiveType.Cube, "Blade", _knife, new Vector3(0f, 0f, 0.1f), new Vector3(0.04f, 0.02f, 0.75f), BladeColor);
            Greybox.Create(PrimitiveType.Cube, "Handle", _knife, new Vector3(0f, 0.01f, 0.68f), new Vector3(0.07f, 0.05f, 0.42f), HandleColor);

            _trail = Greybox.Create(PrimitiveType.Cube, "Swipe", transform, Vector3.zero, Vector3.one, TrailColor).transform;
            _trail.gameObject.SetActive(false);
        }

        private void BuildQueue()
        {
            foreach (var ingredient in Config.Ingredients)
            {
                if (ingredient != null)
                {
                    _queue.Add(ingredient);
                }
            }

            if (_queue.Count > 0)
            {
                return;
            }

            foreach (var picked in Context.PickedIngredients)
            {
                if (!_queue.Contains(picked))
                {
                    _queue.Add(picked);
                }
            }
        }

        private IEnumerator BringInRoutine()
        {
            IsAcceptingInput = false;
            SpawnIngredient(CurrentIngredient);
            Drag.SetPlaneHeight(_thickness);
            yield return Tween.MoveTo(_ingredientRoot, transform.position, 0.45f);
            IsAcceptingInput = true;
            UpdateStatus();
        }

        private void SpawnIngredient(IngredientDefinition ingredient)
        {
            _cuts.Clear();
            _guides.Clear();
            _pieces.Clear();
            _cutIndex = 0;

            // A model is measured as it lies on the board, so the guides sit on top of it.
            var sliceable = SliceableMesh.For(ingredient);
            var size = sliceable != null ? sliceable.Bounds.size : ingredient.Size;
            _displayScale = Mathf.Min(Config.DisplayLength / size.x, Config.MaxDisplayThickness / size.y);
            _length = size.x * _displayScale;
            _thickness = size.y * _displayScale;

            _ingredientRoot = new GameObject(ingredient.DisplayName).transform;
            _ingredientRoot.SetParent(transform, false);
            _ingredientRoot.localPosition = new Vector3(-SlideDistance, 0f, 0f);
            RebuildPieces();

            var guideLength = Mathf.Max(_thickness * 1.6f, 0.6f);
            for (var i = 0; i < Config.CutsPerIngredient; i++)
            {
                _guides.Add(Greybox.Create(PrimitiveType.Cube, $"Guide {i + 1}", _ingredientRoot,
                    new Vector3(IdealCutX(i), _thickness + 0.02f, 0f), new Vector3(0.03f, 0.01f, guideLength), FutureGuideColor));
            }

            UpdateGuides();
        }

        private float IdealCutX(int cutIndex)
        {
            var cuts = Config.CutsPerIngredient;
            var index = Mathf.Clamp(cutIndex, 0, cuts - 1);
            return -_length * 0.5f + _length * (index + 1f) / (cuts + 1f);
        }

        private void RebuildPieces()
        {
            foreach (var piece in _pieces)
            {
                Destroy(piece);
            }

            _pieces.Clear();
            var bounds = new List<float> { -_length * 0.5f };
            bounds.AddRange(_cuts);
            bounds.Add(_length * 0.5f);

            for (var i = 0; i < bounds.Count - 1; i++)
            {
                // The knife takes a thin sliver at each cut, which opens a gap between the pieces.
                var isFirst = i == 0;
                var isLast = i == bounds.Count - 2;
                var start = bounds[i] + (isFirst ? 0f : CutGap * 0.5f);
                var end = bounds[i + 1] - (isLast ? 0f : CutGap * 0.5f);
                var length = end - start;
                if (length < 0.01f)
                {
                    continue;
                }

                var modelPiece = IngredientVisuals.CreatePiece(CurrentIngredient, _ingredientRoot,
                    isFirst ? float.NegativeInfinity : start / _displayScale,
                    isLast ? float.PositiveInfinity : end / _displayScale);
                if (modelPiece != null)
                {
                    modelPiece.transform.localScale = Vector3.one * _displayScale;
                    _pieces.Add(modelPiece);
                    continue;
                }

                var center = (start + end) * 0.5f;
                var diameter = PieceDiameter(center);
                var piece = Greybox.Create(PrimitiveType.Cylinder, "Piece", _ingredientRoot, new Vector3(center, diameter * 0.5f, 0f),
                    new Vector3(diameter, length * 0.5f, diameter), CurrentIngredient.WashedColor);
                piece.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
                _pieces.Add(piece);
            }
        }

        // Without a model, round ingredients are drawn as discs that follow a sphere's profile.
        private float PieceDiameter(float center)
        {
            if (CurrentIngredient.Shape != IngredientShape.Round)
            {
                return _thickness;
            }

            var t = center / (_length * 0.5f);
            return _thickness * Mathf.Sqrt(Mathf.Max(0.12f, 1f - t * t));
        }

        private void UpdateGuides()
        {
            for (var i = 0; i < _guides.Count; i++)
            {
                _guides[i].SetActive(i >= _cutIndex);
                Greybox.SetColor(_guides[i].GetComponent<Renderer>(), i == _cutIndex ? GuideColor : FutureGuideColor);
            }
        }

        protected override void OnDragStarted(DragInfo drag)
        {
            if (!IsAcceptingInput)
            {
                return;
            }

            _isSwiping = true;
            ReportActionStart(drag.StartPoint);
            UpdateTrail(drag);
        }

        protected override void OnDragged(DragInfo drag)
        {
            if (_isSwiping)
            {
                UpdateTrail(drag);
            }
        }

        protected override void OnDragEnded(DragInfo drag)
        {
            if (!_isSwiping)
            {
                return;
            }

            _isSwiping = false;
            _trail.gameObject.SetActive(false);
            if (IsAcceptingInput)
            {
                ResolveCut(drag.StartPoint, drag.CurrentPoint);
            }
        }

        private void UpdateTrail(DragInfo drag)
        {
            var start = drag.StartPoint;
            var end = drag.CurrentPoint;
            start.y = end.y = _thickness + 0.05f;
            var delta = end - start;
            var length = delta.magnitude;
            if (length < 0.01f)
            {
                _trail.gameObject.SetActive(false);
                return;
            }

            _trail.gameObject.SetActive(true);
            _trail.SetPositionAndRotation((start + end) * 0.5f, Quaternion.LookRotation(delta / length, Vector3.up));
            _trail.localScale = new Vector3(0.03f, 0.01f, length);
        }

        private void ResolveCut(Vector3 worldStart, Vector3 worldEnd)
        {
            var start = _ingredientRoot.InverseTransformPoint(worldStart);
            var end = _ingredientRoot.InverseTransformPoint(worldEnd);
            var half = _length * 0.5f;
            var radius = _thickness * 0.5f;

            // The swipe has to actually cross the ingredient; anything else is ignored with a hint.
            var covered = Mathf.Min(Mathf.Max(start.z, end.z), radius) - Mathf.Max(Mathf.Min(start.z, end.z), -radius);
            var midpoint = (start + end) * 0.5f;
            if (covered < Config.MinSwipeCoverage * _thickness || Mathf.Abs(midpoint.x) > half + 0.1f)
            {
                SetStatus("Swipe straight across the vegetable, along the yellow line!");
                return;
            }

            var deviation = Mathf.Abs(midpoint.x - IdealCutX(_cutIndex)) / _length;
            var tier = Config.Tiers.Evaluate(deviation);
            var cutX = Mathf.Clamp(midpoint.x, -half + MinPiece, half - MinPiece);

            _cuts.Add(cutX);
            _cuts.Sort();
            RebuildPieces();

            ReportAction(ActionResult.FromTier(tier, _ingredientRoot.TransformPoint(new Vector3(cutX, _thickness + 0.25f, 0f))));
            Context.Dish.PreparedSlices.Add(new SliceData(CurrentIngredient, UnevennessFor(tier.Quality), cutX / half));

            _cutIndex++;
            UpdateGuides();
            if (_cutIndex >= Config.CutsPerIngredient)
            {
                StartCoroutine(FinishIngredientRoutine());
            }
            else
            {
                UpdateStatus();
            }
        }

        private IEnumerator FinishIngredientRoutine()
        {
            IsAcceptingInput = false;
            yield return new WaitForSeconds(0.35f);

            // This ingredient's slices hop into the tray, then what's left slides off the board.
            var totalSlices = _queue.Count * Config.CutsPerIngredient;
            var firstSlice = Context.Dish.PreparedSlices.Count - Config.CutsPerIngredient;
            for (var i = 0; i < Config.CutsPerIngredient; i++)
            {
                var slice = IngredientVisuals.CreateSlice(Context.Dish.PreparedSlices[firstSlice + i], transform, TraySliceDiameter, false);
                slice.transform.position = _ingredientRoot.TransformPoint(new Vector3(_cuts[Mathf.Min(i, _cuts.Count - 1)], _thickness * 0.5f, 0f));
                var slot = new Vector3((_traySliceCount++ - (totalSlices - 1) * 0.5f) * TraySpacing, 0.05f, TrayZ);
                StartCoroutine(Tween.MoveTo(slice.transform, transform.TransformPoint(slot), 0.4f));
            }

            StartCoroutine(SlideOutRoutine(_ingredientRoot));
            yield return new WaitForSeconds(0.5f);

            _ingredientIndex++;
            if (_ingredientIndex < _queue.Count)
            {
                yield return BringInRoutine();
                yield break;
            }

            SetStatus("All sliced! Time to arrange...");
            yield return new WaitForSeconds(0.7f);
            Complete();
        }

        private static IEnumerator SlideOutRoutine(Transform root)
        {
            yield return Tween.MoveTo(root, root.position + Vector3.right * SlideDistance, 0.4f);
            if (root != null)
            {
                Destroy(root.gameObject);
            }
        }

        private static float UnevennessFor(ActionQuality quality)
        {
            switch (quality)
            {
                case ActionQuality.Perfect:
                    return 0f;
                case ActionQuality.Good:
                    return 0.25f;
                case ActionQuality.Ok:
                    return 0.6f;
                default:
                    return 1f;
            }
        }

        private void UpdateStatus()
        {
            SetStatus($"{CurrentIngredient.DisplayName} ({_ingredientIndex + 1}/{_queue.Count})  ·  Cut {_cutIndex + 1}/{Config.CutsPerIngredient}");
        }
    }
}
