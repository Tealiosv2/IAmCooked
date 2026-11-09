using System.Collections;
using System.Collections.Generic;
using ImCooked.Core;
using ImCooked.Scoring;
using UnityEngine;

namespace ImCooked.MiniGames
{
    /// <summary>
    /// Wash: drag each ingredient under the running tap and hold it there until clean. Letting go early sends it
    /// back with no penalty. Unscored pacing step.
    /// </summary>
    public class WashMiniGame : DragMiniGame
    {
        private const float CarryHeight = 0.8f;
        private const float RowSpacing = 0.8f;
        private const float RowZ = -0.2f;

        private static readonly Vector3 StreamPoint = new Vector3(0f, 0f, 0.25f);
        private static readonly Vector2 CarryLimits = new Vector2(6f, 1.8f);
        private static readonly Color CounterColor = new Color(0.85f, 0.83f, 0.78f);
        private static readonly Color BasinColor = new Color(0.32f, 0.34f, 0.37f);
        private static readonly Color SteelColor = new Color(0.68f, 0.7f, 0.74f);
        private static readonly Color WaterColor = new Color(0.55f, 0.8f, 0.98f);

        private readonly List<WashItem> _items = new List<WashItem>();
        private readonly Dictionary<WashItem, Coroutine> _motions = new Dictionary<WashItem, Coroutine>();
        private WashItem _held;
        private int _washedCount;
        private bool _isFinishing;

        /// <summary>Items in the order they were lined up, for tests and debugging.</summary>
        public IReadOnlyList<WashItem> Items => _items;

        /// <summary>World point under the water stream at carrying height.</summary>
        public Vector3 StreamCarryPoint => transform.TransformPoint(StreamPoint) + Vector3.up * CarryHeight;

        private WashStepConfig Config => (WashStepConfig)Step.Config;

        protected override void OnDragGameBegin()
        {
            Drag.SetPlaneHeight(CarryHeight);
            BuildSink();
            SpawnItems();
            UpdateStatus();
        }

        private void Update()
        {
            if (_held == null || _held.IsWashed)
            {
                return;
            }

            var offset = _held.transform.position - transform.TransformPoint(StreamPoint);
            offset.y = 0f;
            if (offset.magnitude > Config.StreamRadius)
            {
                return;
            }

            _held.SetProgress(_held.Progress + Time.deltaTime / Config.WashSeconds);
            if (_held.Progress >= 1f)
            {
                FinishWashing(_held);
            }
            else
            {
                SetStatus($"Washing... {Mathf.RoundToInt(_held.Progress * 100f)}%");
            }
        }

        private void BuildSink()
        {
            // Counter in four pieces around the sink opening, all with their top at y = 0.
            Greybox.Create(PrimitiveType.Cube, "Counter Left", transform, new Vector3(-3.85f, -0.5f, 0f), new Vector3(5.3f, 1f, 4f), CounterColor);
            Greybox.Create(PrimitiveType.Cube, "Counter Right", transform, new Vector3(3.85f, -0.5f, 0f), new Vector3(5.3f, 1f, 4f), CounterColor);
            Greybox.Create(PrimitiveType.Cube, "Counter Back", transform, new Vector3(0f, -0.5f, 1.5f), new Vector3(2.4f, 1f, 1f), CounterColor);
            Greybox.Create(PrimitiveType.Cube, "Counter Front", transform, new Vector3(0f, -0.5f, -1.5f), new Vector3(2.4f, 1f, 1f), CounterColor);
            Greybox.Create(PrimitiveType.Cube, "Basin", transform, new Vector3(0f, -0.5f, 0f), new Vector3(2.4f, 0.1f, 2f), BasinColor);

            Greybox.Create(PrimitiveType.Cylinder, "Faucet Pipe", transform, new Vector3(0f, 0.7f, 1.35f), new Vector3(0.16f, 0.7f, 0.16f), SteelColor);
            Greybox.Create(PrimitiveType.Cube, "Faucet Spout", transform, new Vector3(0f, 1.38f, 0.8f), new Vector3(0.14f, 0.12f, 1.2f), SteelColor);
            Greybox.Create(PrimitiveType.Cylinder, "Water", transform, new Vector3(StreamPoint.x, 0.43f, StreamPoint.z),
                new Vector3(0.12f, 0.88f, 0.12f), WaterColor);
        }

        private void SpawnItems()
        {
            var ingredients = new List<IngredientDefinition>();
            foreach (var ingredient in Config.Ingredients)
            {
                if (ingredient != null)
                {
                    ingredients.Add(ingredient);
                }
            }

            if (ingredients.Count == 0)
            {
                foreach (var picked in Context.PickedIngredients)
                {
                    if (!ingredients.Contains(picked))
                    {
                        ingredients.Add(picked);
                    }
                }
            }

            var startX = -4.6f;
            for (var i = 0; i < ingredients.Count; i++)
            {
                var ingredient = ingredients[i];
                var home = new Vector3(startX + i * RowSpacing, 0f, RowZ);

                var root = new GameObject(ingredient.DisplayName);
                root.transform.SetParent(transform, false);
                root.transform.localPosition = home;

                var whole = IngredientVisuals.CreateWhole(ingredient, root.transform, ingredient.RawColor, true, out var body);
                whole.transform.localRotation = Quaternion.Euler(0f, 90f, 0f);

                var item = root.AddComponent<WashItem>();
                item.Initialize(ingredient, body, transform.TransformPoint(home));
                _items.Add(item);
            }

            if (_items.Count == 0)
            {
                Debug.LogWarning($"{Config.name} has nothing to wash; skipping.", Config);
                Complete();
            }
        }

        protected override void OnDragStarted(DragInfo drag)
        {
            if (_isFinishing || drag.Grabbed == null)
            {
                return;
            }

            var item = drag.Grabbed.GetComponentInParent<WashItem>();
            if (item == null || item.IsWashed)
            {
                return;
            }

            if (_motions.TryGetValue(item, out var motion) && motion != null)
            {
                StopCoroutine(motion);
            }

            _held = item;
            _held.transform.position = ClampToCounter(drag.CurrentPoint);
            ReportActionStart(_held.transform.position);
            SetStatus("Hold it under the water...");
        }

        protected override void OnDragged(DragInfo drag)
        {
            if (_held != null && !_held.IsWashed)
            {
                _held.transform.position = ClampToCounter(drag.CurrentPoint);
            }
        }

        protected override void OnDragEnded(DragInfo drag)
        {
            if (_held == null)
            {
                return;
            }

            var item = _held;
            _held = null;
            if (item.IsWashed)
            {
                return;
            }

            // Let go too early: back to its spot, try again.
            item.SetProgress(0f);
            _motions[item] = StartCoroutine(Tween.MoveTo(item.transform, item.HomePosition, 0.35f));
            SetStatus("Not clean yet! Hold it under the water until the bar fills.");
        }

        private void FinishWashing(WashItem item)
        {
            item.MarkWashed();
            _held = null;
            Drag.Cancel();

            var slot = _washedCount++;
            ReportAction(ActionResult.Feedback("Clean!", ActionQuality.Perfect, item.transform.position + Vector3.up * 0.8f));
            var donePosition = transform.TransformPoint(new Vector3(2.2f + slot * RowSpacing, 0f, RowZ));
            _motions[item] = StartCoroutine(Tween.MoveTo(item.transform, donePosition, 0.45f));
            UpdateStatus();

            if (_washedCount >= _items.Count)
            {
                StartCoroutine(FinishRoutine());
            }
        }

        private IEnumerator FinishRoutine()
        {
            _isFinishing = true;
            yield return new WaitForSeconds(0.6f);
            SetStatus("Squeaky clean! On to the cutting board...");
            yield return new WaitForSeconds(0.6f);
            Complete();
        }

        private Vector3 ClampToCounter(Vector3 point)
        {
            var local = transform.InverseTransformPoint(point);
            local.x = Mathf.Clamp(local.x, -CarryLimits.x, CarryLimits.x);
            local.z = Mathf.Clamp(local.z, -CarryLimits.y, CarryLimits.y);
            local.y = CarryHeight;
            return transform.TransformPoint(local);
        }

        private void UpdateStatus()
        {
            SetStatus($"Washed {_washedCount}/{_items.Count}");
        }
    }
}
