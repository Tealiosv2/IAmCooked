using System.Collections;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using ImCooked.Core;
using ImCooked.Scoring;
using UnityEngine;

namespace ImCooked.MiniGames
{
    /// <summary>
    /// Arrange: the recipe's assembly model waits on the table with its slot slices see-through. Drag a slice from the
    /// tray onto a see-through slice of the same ingredient, in any order; matching spots glow while a slice is held.
    /// Each drop is scored by how close on screen it lands to the spot's aiming point (the middle of the part of the
    /// slice that shows). Wrong ingredients and drops too far away go back to the tray for another try.
    /// </summary>
    public class ArrangeMiniGame : DragMiniGame
    {
        private const float CarryHeight = 0.9f;
        private const float TrayTop = 0.06f;
        private const float PileSpacing = 1f;
        private const float PileStep = 0.045f;

        // How empty spots show: faintly when nothing is held, glowing if they match the held slice, fainter if not.
        private const float GhostAlpha = 0.35f;
        private const float OtherGhostAlpha = 0.12f;
        private const float MatchAlphaMin = 0.55f;
        private const float MatchAlphaMax = 0.9f;
        private const float GlowSpeed = 6f;

        // Spots smaller than this (world units, from the centre) are scored as if they were this big.
        private const float MinSpotRadius = 0.15f;

        private static readonly Color GlowColor = new Color(1f, 0.88f, 0.3f);
        private static readonly Color TableColor = new Color(0.62f, 0.45f, 0.3f);
        private static readonly Color TrayColor = new Color(0.72f, 0.74f, 0.78f);
        private static readonly Color FallbackSliceColor = new Color(0.9f, 0.85f, 0.7f);

        // One entry per tray slice.
        private readonly List<GameObject> _trayObjects = new List<GameObject>();
        private readonly List<string> _trayIngredients = new List<string>();
        private readonly List<Vector3> _trayPositions = new List<Vector3>();
        private readonly List<bool> _placed = new List<bool>();
        private readonly Dictionary<Collider, int> _sliceByCollider = new Dictionary<Collider, int>();
        private readonly Dictionary<int, Coroutine> _motions = new Dictionary<int, Coroutine>();
        private readonly Dictionary<string, string> _displayNames = new Dictionary<string, string>();
        private PlatedDishView _dish;
        private int _filled;
        private int _held = -1;
        private bool _isFinishing;

        public bool IsAcceptingInput => !_isFinishing && _dish != null && _filled < _dish.Slots.Count;

        private ArrangeStepConfig Config => (ArrangeStepConfig)Step.Config;

        protected override void OnDragGameBegin()
        {
            Drag.SetPlaneHeight(CarryHeight);
            Context.Dish.PlacedSlices.Clear();
            Greybox.Create(PrimitiveType.Cube, "Table", transform, new Vector3(0.5f, -0.1f, 0.4f), new Vector3(14f, 0.2f, 9f), TableColor);

            var model = Context.Recipe != null ? Context.Recipe.AssemblyModel : null;
            if (model == null)
            {
                Debug.LogWarning($"{Config.name}: the recipe has no assembly or plated model to arrange; skipping.", Config);
                Complete();
                return;
            }

            _dish = PlatedDishView.Create(model, transform, Config.DishPosition, Config.DishYaw, Config.DishScale);
            if (_dish.Slots.Count == 0)
            {
                Debug.LogWarning($"{model.name} has no {PlatedDishView.SlotPrefix}* parts to arrange; skipping.", model);
                Complete();
                return;
            }

            CollectDisplayNames();
            foreach (var slot in _dish.Slots)
            {
                _dish.SetGhost(slot, GhostAlpha);
            }

            BuildTray();
            UpdateStatus();
        }

        private void Update()
        {
            if (_dish == null || _isFinishing)
            {
                return;
            }

            var held = _held >= 0 ? _trayIngredients[_held] : null;
            var pulse = 0.5f + 0.5f * Mathf.Sin(Time.time * GlowSpeed);
            foreach (var slot in _dish.Slots)
            {
                if (!slot.IsGhost)
                {
                    continue;
                }

                if (held == null)
                {
                    _dish.SetGhost(slot, GhostAlpha);
                }
                else if (slot.IngredientName == held)
                {
                    _dish.SetGhost(slot, Mathf.Lerp(MatchAlphaMin, MatchAlphaMax, pulse), GlowColor, Mathf.Lerp(0.25f, 0.6f, pulse));
                }
                else
                {
                    _dish.SetGhost(slot, OtherGhostAlpha);
                }
            }
        }

        private void CollectDisplayNames()
        {
            foreach (var prepared in Context.Dish.PreparedSlices)
            {
                if (prepared.Ingredient != null)
                {
                    _displayNames[prepared.Ingredient.name] = prepared.Ingredient.DisplayName;
                }
            }

            foreach (var picked in Context.PickedIngredients)
            {
                if (picked != null)
                {
                    _displayNames[picked.name] = picked.DisplayName;
                }
            }
        }

        private string DisplayName(string ingredientName)
        {
            return _displayNames.TryGetValue(ingredientName, out var display)
                ? display
                : Regex.Replace(ingredientName, "(?<=[a-z])(?=[A-Z])", " ");
        }

        /// <summary>
        /// One pile per ingredient in a column beside the dish, with a slice for each of its spots, each a copy of the
        /// dish's own slice.
        /// </summary>
        private void BuildTray()
        {
            var piles = new List<string>();
            foreach (var slot in _dish.Slots)
            {
                if (!piles.Contains(slot.IngredientName))
                {
                    piles.Add(slot.IngredientName);
                }
            }

            var tray = Config.TrayPosition;
            Greybox.Create(PrimitiveType.Cube, "Slice Tray", transform, tray + new Vector3(0f, TrayTop * 0.5f, 0f),
                new Vector3(Config.SliceDiameter + 0.4f, TrayTop, PileSpacing * piles.Count + 0.1f), TrayColor);

            for (var p = 0; p < piles.Count; p++)
            {
                var height = 0;
                foreach (var slot in _dish.Slots)
                {
                    if (slot.IngredientName != piles[p])
                    {
                        continue;
                    }

                    var slice = CreateTraySlice(piles[p]);
                    var index = _trayObjects.Count;
                    slice.transform.localPosition = tray + new Vector3(0f, TrayTop + height * PileStep,
                        ((piles.Count - 1) * 0.5f - p) * PileSpacing);
                    slice.transform.localRotation = Quaternion.Euler(0f, height * 37f, 0f);
                    height++;

                    _trayObjects.Add(slice);
                    _trayIngredients.Add(piles[p]);
                    _trayPositions.Add(slice.transform.position);
                    _placed.Add(false);
                    foreach (var sliceCollider in slice.GetComponentsInChildren<Collider>())
                    {
                        _sliceByCollider[sliceCollider] = index;
                    }
                }
            }
        }

        private GameObject CreateTraySlice(string ingredientName)
        {
            var slice = _dish.CreateTemplateSlice(ingredientName, transform, Config.SliceDiameter);
            if (slice != null)
            {
                return slice;
            }

            // The model has no template for this ingredient: a plain disc still lets the step be played.
            Debug.LogWarning($"No {PlatedDishView.TemplatePrefix}{ingredientName} in the assembly model; using a plain slice.");
            slice = new GameObject(ingredientName + " Slice");
            slice.transform.SetParent(transform, false);
            Greybox.Create(PrimitiveType.Cylinder, "Disc", slice.transform, new Vector3(0f, 0.03f, 0f),
                new Vector3(Config.SliceDiameter, 0.03f, Config.SliceDiameter), FallbackSliceColor, true);
            return slice;
        }

        protected override void OnDragStarted(DragInfo drag)
        {
            if (!IsAcceptingInput || drag.Grabbed == null ||
                !_sliceByCollider.TryGetValue(drag.Grabbed, out var grabbed) || _placed[grabbed])
            {
                return;
            }

            // Slices in a pile are interchangeable; always lift the one on top.
            var index = TopOfPile(_trayIngredients[grabbed]);
            if (_motions.TryGetValue(index, out var motion) && motion != null)
            {
                StopCoroutine(motion);
            }

            _held = index;
            _trayObjects[index].transform.position = drag.CurrentPoint;
            ReportActionStart(drag.CurrentPoint);
            SetStatus($"Find a see-through {DisplayName(_trayIngredients[index])} slice!");
        }

        private int TopOfPile(string ingredientName)
        {
            for (var i = _trayObjects.Count - 1; i >= 0; i--)
            {
                if (!_placed[i] && _trayIngredients[i] == ingredientName)
                {
                    return i;
                }
            }

            return -1;
        }

        protected override void OnDragged(DragInfo drag)
        {
            if (_held >= 0)
            {
                _trayObjects[_held].transform.position = drag.CurrentPoint;
            }
        }

        protected override void OnDragEnded(DragInfo drag)
        {
            if (_held < 0)
            {
                return;
            }

            var index = _held;
            _held = -1;
            Drop(index, drag.ScreenPosition);
        }

        private void Drop(int index, Vector2 screenPosition)
        {
            var ingredient = _trayIngredients[index];
            PlatedSlot match = null;
            PlatedSlot other = null;
            var matchDeviation = float.MaxValue;
            var otherDeviation = float.MaxValue;
            foreach (var slot in _dish.Slots)
            {
                if (!slot.IsGhost)
                {
                    continue;
                }

                var deviation = ScreenDeviation(slot, screenPosition);
                if (slot.IngredientName == ingredient && deviation < matchDeviation)
                {
                    match = slot;
                    matchDeviation = deviation;
                }
                else if (slot.IngredientName != ingredient && deviation < otherDeviation)
                {
                    other = slot;
                    otherDeviation = deviation;
                }
            }

            var tier = Config.Tiers.Evaluate(matchDeviation);
            var target = match != null ? match.Anchor : _trayPositions[index];
            var result = ActionResult.FromTier(tier, target + Vector3.up * 0.5f);
            if (match == null || !result.IsScored)
            {
                // Dropped on a spot for something else: say so rather than "too far".
                if (other != null && otherDeviation < matchDeviation &&
                    Config.Tiers.Evaluate(otherDeviation).Quality != ActionQuality.Rejected)
                {
                    ReportAction(ActionResult.Feedback("Not there!", ActionQuality.Rejected, other.Anchor + Vector3.up * 0.5f));
                    SetStatus($"That spot needs {DisplayName(other.IngredientName)}. Look for a see-through {DisplayName(ingredient)}!");
                }
                else
                {
                    ReportAction(result);
                    SetStatus($"Too far! Drop it on a glowing {DisplayName(ingredient)}.");
                }

                ReturnToTray(index);
                return;
            }

            ReportAction(result);
            _placed[index] = true;
            Destroy(_trayObjects[index]);
            Place(match, screenPosition);
            UpdateStatus();
            if (_filled >= _dish.Slots.Count)
            {
                StartCoroutine(FinishRoutine());
            }
        }

        /// <summary>Distance on screen from the spot's aiming point, as a fraction of the spot's width on screen.</summary>
        private float ScreenDeviation(PlatedSlot slot, Vector2 screenPosition)
        {
            var bounds = slot.WorldBounds;
            var anchor = slot.Anchor;
            var radius = Mathf.Max(bounds.extents.x, bounds.extents.z, MinSpotRadius);
            Vector2 center = Camera.WorldToScreenPoint(anchor);
            Vector2 edge = Camera.WorldToScreenPoint(anchor + Camera.transform.right * radius);
            var screenRadius = Mathf.Max(Vector2.Distance(center, edge), 1f);
            return Vector2.Distance(center, screenPosition) / (screenRadius * 2f);
        }

        private void Place(PlatedSlot slot, Vector2 screenPosition)
        {
            // Snap into the spot, keeping part of the miss so a sloppy drop stays visible.
            var bounds = slot.WorldBounds;
            var anchor = slot.Anchor;
            var offset = Vector3.zero;
            if (TryProjectToHeight(screenPosition, anchor.y, out var dropPoint))
            {
                offset = dropPoint - anchor;
                offset.y = 0f;
                offset = Vector3.ClampMagnitude(offset * Config.ResidualOffset, Mathf.Max(bounds.extents.x, bounds.extents.z) * 0.35f);
            }

            var localOffset = _dish.transform.InverseTransformVector(offset);
            _dish.Fill(slot);
            _dish.SetOffset(slot, localOffset);
            Context.Dish.PlacedSlices.Add(new PlacedSlice(slot.Index, localOffset));
            _filled++;
            StartCoroutine(FlashRoutine(slot));
        }

        private IEnumerator FlashRoutine(PlatedSlot slot)
        {
            const float seconds = 0.3f;
            for (var t = 0f; t < seconds; t += Time.deltaTime)
            {
                if (slot.IsGhost)
                {
                    yield break;
                }

                _dish.SetHighlight(slot, 0.6f * (1f - t / seconds));
                yield return null;
            }

            _dish.SetHighlight(slot, 0f);
        }

        private void ReturnToTray(int index)
        {
            _motions[index] = StartCoroutine(Tween.MoveTo(_trayObjects[index].transform, _trayPositions[index], 0.3f));
        }

        private IEnumerator FinishRoutine()
        {
            _isFinishing = true;
            yield return new WaitForSeconds(0.4f);

            var dishCenter = _dish.transform.position + Vector3.up * 0.4f;
            ReportAction(ActionResult.Feedback("Beautiful!", ActionQuality.Perfect, dishCenter + Vector3.up * 0.6f));
            SetStatus("Beautiful! Just like the picture.");

            // Hero shot: push the camera in on the finished dish.
            var cameraTransform = Camera.transform;
            yield return Tween.MoveTo(cameraTransform, Vector3.Lerp(cameraTransform.position, dishCenter, 0.35f), 0.6f);
            yield return new WaitForSeconds(0.9f);
            yield return Tween.MoveTo(_dish.transform, _dish.transform.position + Vector3.right * 9f, 0.6f);
            Complete();
        }

        private void UpdateStatus()
        {
            SetStatus($"Placed {_filled}/{_dish.Slots.Count}  ·  Drag each slice onto a see-through slice of the same kind");
        }
    }
}
