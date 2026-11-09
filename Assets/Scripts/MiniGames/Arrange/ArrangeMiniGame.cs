using System.Collections;
using System.Collections.Generic;
using ImCooked.Core;
using ImCooked.Scoring;
using UnityEngine;

namespace ImCooked.MiniGames
{
    /// <summary>
    /// Arrange: drag slices from the tray onto a spiral of slots in the baking dish, in order. Each drop is scored by
    /// its distance from the glowing slot; drops that land too far go back to the tray for another try.
    /// </summary>
    public class ArrangeMiniGame : DragMiniGame
    {
        private const float CarryHeight = 0.7f;
        private const float TrayZ = -2.25f;
        private const float TraySpacing = 0.68f;
        private const float TrayTop = 0.06f;
        private const float RingLift = 0.07f;
        private const float StackStep = 0.012f;

        private static readonly Vector3 DishCenter = new Vector3(0f, 0f, 0.5f);
        private static readonly Color TableColor = new Color(0.62f, 0.45f, 0.3f);
        private static readonly Color TrayColor = new Color(0.72f, 0.74f, 0.78f);
        private static readonly Color RingColor = new Color(1f, 0.9f, 0.25f);
        private static readonly Color RingInnerColor = new Color(0.68f, 0.17f, 0.1f);
        private static readonly Color DotColor = new Color(0.95f, 0.85f, 0.7f);

        private readonly List<SliceData> _slices = new List<SliceData>();
        private readonly List<GameObject> _trayObjects = new List<GameObject>();
        private readonly List<Vector3> _trayPositions = new List<Vector3>();
        private readonly List<bool> _placed = new List<bool>();
        private readonly Dictionary<Collider, int> _sliceByCollider = new Dictionary<Collider, int>();
        private readonly Dictionary<int, Coroutine> _motions = new Dictionary<int, Coroutine>();
        private readonly List<GameObject> _slotDots = new List<GameObject>();
        private DishView _dish;
        private Transform _ring;
        private int _slotCount;
        private int _nextSlot;
        private int _held = -1;
        private bool _isFinishing;

        public bool IsAcceptingInput => !_isFinishing && _nextSlot < _slotCount;

        /// <summary>Centre of the glowing slot on the sauce surface.</summary>
        public Vector3 NextSlotWorldPosition => SlotWorldPosition(_nextSlot);

        /// <summary>Index of the first slice still in the tray, or -1 when none are left.</summary>
        public int FirstTraySlice => _placed.IndexOf(false);

        private ArrangeStepConfig Config => (ArrangeStepConfig)Step.Config;

        public Vector3 TraySliceWorldPosition(int index)
        {
            return _trayObjects[index].transform.position;
        }

        protected override void OnDragGameBegin()
        {
            Drag.SetPlaneHeight(CarryHeight);
            CollectSlices();
            _slotCount = Mathf.Min(Config.SlotCount, _slices.Count);

            var dishState = Context.Dish;
            dishState.DishRadius = Config.DishRadius;
            dishState.SliceDiameter = Config.SliceDiameter;
            dishState.PlacedSlices.Clear();

            Greybox.Create(PrimitiveType.Cube, "Table", transform, new Vector3(0f, -0.1f, -0.4f), new Vector3(12f, 0.2f, 7.5f), TableColor);
            _dish = DishView.Create(transform, DishCenter, Config.DishRadius, Config.SliceDiameter);
            BuildSlots();
            BuildTray();

            if (_slotCount == 0)
            {
                Debug.LogWarning($"{Config.name} has no slices to arrange; skipping.", Config);
                Complete();
                return;
            }

            UpdateSlots();
            UpdateStatus();
        }

        private void CollectSlices()
        {
            _slices.AddRange(Context.Dish.PreparedSlices);
            if (_slices.Count > 0)
            {
                return;
            }

            var fallback = new List<IngredientDefinition>();
            foreach (var ingredient in Config.FallbackIngredients)
            {
                if (ingredient != null)
                {
                    fallback.Add(ingredient);
                }
            }

            for (var i = 0; i < Config.SlotCount && fallback.Count > 0; i++)
            {
                _slices.Add(new SliceData(fallback[i % fallback.Count], 0f));
            }
        }

        // Spiral from the outer edge inwards, starting at 12 o'clock and running clockwise.
        private Vector2 SlotLocal(int index)
        {
            var t = _slotCount > 1 ? index / (float)(_slotCount - 1) : 0f;
            var radius = Mathf.Lerp(Config.OuterRadius, Config.InnerRadius, t);
            var angle = (90f - index * Config.DegreesPerSlot) * Mathf.Deg2Rad;
            return new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * radius;
        }

        private Vector3 SlotWorldPosition(int index)
        {
            var slot = SlotLocal(Mathf.Clamp(index, 0, Mathf.Max(_slotCount - 1, 0)));
            return _dish.transform.TransformPoint(new Vector3(slot.x, _dish.SauceHeight, slot.y));
        }

        private void BuildSlots()
        {
            for (var i = 0; i < _slotCount; i++)
            {
                var slot = SlotLocal(i);
                _slotDots.Add(Greybox.Create(PrimitiveType.Cylinder, $"Slot {i + 1}", _dish.transform,
                    new Vector3(slot.x, _dish.SauceHeight + 0.003f, slot.y), new Vector3(0.14f, 0.004f, 0.14f), DotColor));
            }

            var diameter = Config.SliceDiameter;
            _ring = new GameObject("Next Slot").transform;
            _ring.SetParent(_dish.transform, false);
            Greybox.Create(PrimitiveType.Cylinder, "Ring", _ring, Vector3.zero, new Vector3(diameter * 1.08f, 0.003f, diameter * 1.08f), RingColor);
            Greybox.Create(PrimitiveType.Cylinder, "Ring Inner", _ring, new Vector3(0f, 0.002f, 0f),
                new Vector3(diameter * 0.86f, 0.003f, diameter * 0.86f), RingInnerColor);
        }

        private void BuildTray()
        {
            var count = _slices.Count;
            Greybox.Create(PrimitiveType.Cube, "Slice Tray", transform, new Vector3(0f, TrayTop * 0.5f, TrayZ),
                new Vector3(TraySpacing * count + 0.3f, TrayTop, 0.85f), TrayColor);

            for (var i = 0; i < count; i++)
            {
                var slice = IngredientVisuals.CreateSlice(_slices[i], transform, Config.SliceDiameter, true);
                slice.transform.localPosition = new Vector3((i - (count - 1) * 0.5f) * TraySpacing, TrayTop, TrayZ);
                _trayObjects.Add(slice);
                _trayPositions.Add(slice.transform.position);
                _placed.Add(false);

                var sliceCollider = slice.GetComponentInChildren<Collider>();
                if (sliceCollider != null)
                {
                    _sliceByCollider[sliceCollider] = i;
                }
            }
        }

        protected override void OnDragStarted(DragInfo drag)
        {
            if (!IsAcceptingInput || drag.Grabbed == null ||
                !_sliceByCollider.TryGetValue(drag.Grabbed, out var index) || _placed[index])
            {
                return;
            }

            if (_motions.TryGetValue(index, out var motion) && motion != null)
            {
                StopCoroutine(motion);
            }

            _held = index;
            _trayObjects[index].transform.position = drag.CurrentPoint;
            ReportActionStart(drag.CurrentPoint);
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
            var slotWorld = NextSlotWorldPosition;
            if (!TryProjectToHeight(screenPosition, slotWorld.y, out var dropPoint))
            {
                ReturnToTray(index);
                return;
            }

            var offset = dropPoint - slotWorld;
            offset.y = 0f;
            var tier = Config.Tiers.Evaluate(offset.magnitude / Config.SliceDiameter);
            var result = ActionResult.FromTier(tier, slotWorld + Vector3.up * 0.5f);
            ReportAction(result);

            if (!result.IsScored)
            {
                ReturnToTray(index);
                SetStatus("Too far! Drop it on the glowing ring.");
                return;
            }

            _placed[index] = true;
            Destroy(_trayObjects[index]);

            var slot = SlotLocal(_nextSlot);
            var dropLocal = _dish.transform.InverseTransformPoint(dropPoint);
            var position = Vector2.Lerp(slot, new Vector2(dropLocal.x, dropLocal.z), Config.ResidualOffset);
            var placed = new PlacedSlice(_slices[index], _nextSlot, position);
            Context.Dish.PlacedSlices.Add(placed);
            StartCoroutine(Tween.Punch(_dish.AddSlice(placed).transform, 0.15f, 0.15f));

            _nextSlot++;
            UpdateSlots();
            UpdateStatus();
            if (_nextSlot >= _slotCount)
            {
                StartCoroutine(FinishRoutine());
            }
        }

        private void ReturnToTray(int index)
        {
            _motions[index] = StartCoroutine(Tween.MoveTo(_trayObjects[index].transform, _trayPositions[index], 0.3f));
        }

        private void UpdateSlots()
        {
            for (var i = 0; i < _slotDots.Count; i++)
            {
                _slotDots[i].SetActive(i > _nextSlot);
            }

            var hasNext = _nextSlot < _slotCount;
            _ring.gameObject.SetActive(hasNext);
            if (hasNext)
            {
                // Float the ring just above any slices already stacked so it stays visible.
                var slot = SlotLocal(_nextSlot);
                _ring.localPosition = new Vector3(slot.x, _dish.SauceHeight + _nextSlot * StackStep + RingLift, slot.y);
            }
        }

        private IEnumerator FinishRoutine()
        {
            _isFinishing = true;
            yield return new WaitForSeconds(0.3f);

            var dishCenter = _dish.transform.position + Vector3.up * 0.3f;
            ReportAction(ActionResult.Feedback("Beautiful!", ActionQuality.Perfect, dishCenter + Vector3.up * 0.4f));
            SetStatus("Beautiful! Into the oven it goes...");

            // Hero shot: push the camera in on the finished spiral.
            var cameraTransform = Camera.transform;
            yield return Tween.MoveTo(cameraTransform, Vector3.Lerp(cameraTransform.position, dishCenter, 0.3f), 0.6f);
            yield return new WaitForSeconds(0.9f);
            yield return Tween.MoveTo(_dish.transform, _dish.transform.position + Vector3.right * 9f, 0.6f);
            Complete();
        }

        private void UpdateStatus()
        {
            SetStatus($"Placed {_nextSlot}/{_slotCount}");
        }
    }
}
