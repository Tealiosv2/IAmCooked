using System.Collections;
using System.Collections.Generic;
using ImCooked.Core;
using ImCooked.Scoring;
using UnityEngine;

namespace ImCooked.MiniGames
{
    /// <summary>
    /// Pick: ingredients sit in a garden grid. Tapping a good one sends it to the ingredient tray; tapping a bad one
    /// costs points and removes it. Ends when every good ingredient is collected.
    /// </summary>
    public class TapSelectMiniGame : MiniGameBase
    {
        private const float TrayZ = -3.3f;
        private const float TraySpacing = 0.95f;
        private const float TrayItemScale = 0.55f;
        private const float GridOffsetZ = 0.7f;

        private static readonly Color SoilColor = new Color(0.36f, 0.25f, 0.16f);
        private static readonly Color MoundColor = new Color(0.29f, 0.19f, 0.11f);
        private static readonly Color TrayColor = new Color(0.82f, 0.68f, 0.47f);
        private static readonly Color BruiseColor = new Color(0.22f, 0.13f, 0.08f);
        private static readonly Color RotColor = new Color(0.45f, 0.38f, 0.24f);
        private static readonly Color FlyColor = new Color(0.04f, 0.04f, 0.04f);

        private readonly List<PickTarget> _targets = new List<PickTarget>();
        private TapSelectHandler _input;
        private Transform _tray;
        private int _goodRequired;
        private int _goodPicked;

        /// <summary>All targets in the garden, for tests and debugging.</summary>
        public IReadOnlyList<PickTarget> Targets => _targets;

        private TapSelectStepConfig Config => (TapSelectStepConfig)Step.Config;

        protected override void OnBegin()
        {
            BuildGarden();

            _input = gameObject.AddComponent<TapSelectHandler>();
            _input.Initialize(Camera);
            _input.Selected += HandleSelected;

            if (_goodRequired == 0)
            {
                Debug.LogWarning($"{Config.name} has no good ingredients to pick; skipping.", Config);
                Complete();
                return;
            }

            UpdateStatus();
        }

        private void BuildGarden()
        {
            var config = Config;
            var spawns = config.Spawns;
            var rows = Mathf.CeilToInt(spawns.Count / (float)config.Columns);

            Greybox.Create(PrimitiveType.Cube, "Garden Plot", transform, new Vector3(0f, -0.15f, -0.4f),
                new Vector3(10.5f, 0.3f, 8.6f), SoilColor);

            for (var i = 0; i < spawns.Count; i++)
            {
                var spawn = spawns[i];
                if (spawn == null || spawn.Ingredient == null)
                {
                    continue;
                }

                var column = i % config.Columns;
                var row = i / config.Columns;
                var position = new Vector3(
                    (column - (config.Columns - 1) * 0.5f) * config.Spacing.x,
                    0f,
                    ((rows - 1) * 0.5f - row) * config.Spacing.y + GridOffsetZ);

                Greybox.Create(PrimitiveType.Sphere, "Mound", transform, position, new Vector3(1.9f, 0.22f, 1.3f), MoundColor);
                _targets.Add(SpawnTarget(spawn, position, i));
                if (!spawn.IsBad)
                {
                    _goodRequired++;
                }
            }

            _tray = new GameObject("Ingredient Tray").transform;
            _tray.SetParent(transform, false);
            _tray.localPosition = new Vector3(0f, 0f, TrayZ);
            Greybox.Create(PrimitiveType.Cube, "Board", _tray, new Vector3(0f, 0.06f, 0f),
                new Vector3(TraySpacing * Mathf.Max(_goodRequired, 1) + 0.6f, 0.12f, 1.1f), TrayColor);
        }

        private PickTarget SpawnTarget(PickSpawn spawn, Vector3 position, int index)
        {
            var ingredient = spawn.Ingredient;
            var color = spawn.IsBad && ingredient.BadTell == BadTell.Discolor
                ? Color.Lerp(ingredient.RawColor, RotColor, 0.7f)
                : ingredient.RawColor;

            var whole = IngredientVisuals.CreateWhole(ingredient, transform, color, true, out _);
            whole.transform.localPosition = position + Vector3.up * 0.05f;

            // Fixed per-slot yaw so the layout looks hand-placed but is the same every run.
            whole.transform.localRotation = Quaternion.Euler(0f, index * 47 % 41 - 20f, 0f);

            if (spawn.IsBad)
            {
                AddBadTell(whole.transform, ingredient);
            }

            var target = whole.AddComponent<PickTarget>();
            target.Initialize(ingredient, spawn.IsBad);
            return target;
        }

        private static void AddBadTell(Transform whole, IngredientDefinition ingredient)
        {
            var size = ingredient.Size;
            switch (ingredient.BadTell)
            {
                case BadTell.Bruise:
                    Greybox.Create(PrimitiveType.Sphere, "Bruise", whole, new Vector3(size.x * 0.12f, size.y * 0.9f, 0.02f),
                        new Vector3(size.x * 0.3f, size.y * 0.3f, size.z * 0.65f), BruiseColor);
                    Greybox.Create(PrimitiveType.Sphere, "Bruise", whole, new Vector3(-size.x * 0.24f, size.y * 0.86f, -0.03f),
                        new Vector3(size.x * 0.18f, size.y * 0.26f, size.z * 0.5f), BruiseColor);
                    break;
                case BadTell.Fly:
                    var fly = Greybox.Create(PrimitiveType.Sphere, "Fly", whole, new Vector3(0f, size.y + 0.4f, 0f),
                        Vector3.one * 0.14f, FlyColor);
                    fly.AddComponent<BuzzingFly>();
                    break;
                case BadTell.Discolor:
                    Greybox.Create(PrimitiveType.Sphere, "Rot Spot", whole, new Vector3(size.x * 0.18f, size.y * 0.9f, 0.03f),
                        new Vector3(size.x * 0.16f, size.y * 0.24f, size.z * 0.4f), BruiseColor);
                    break;
            }
        }

        private void HandleSelected(Collider hit, Vector3 point)
        {
            var target = hit.GetComponentInParent<PickTarget>();
            if (target == null || target.IsResolved)
            {
                return;
            }

            target.MarkResolved();
            var popupPosition = target.transform.position + Vector3.up * (target.Ingredient.Size.y + 0.4f);
            ReportActionStart(popupPosition);

            if (target.IsBad)
            {
                ReportAction(new ActionResult(Config.BadPickPoints, "Yuck!", ActionQuality.Miss, true, popupPosition));
                StartCoroutine(RejectRoutine(target.transform));
            }
            else
            {
                var slot = _goodPicked++;
                Context.PickedIngredients.Add(target.Ingredient);
                ReportAction(new ActionResult(Config.GoodPickPoints, "Fresh!", ActionQuality.Perfect, true, popupPosition));
                StartCoroutine(CollectRoutine(target.transform, slot));

                if (_goodPicked >= _goodRequired)
                {
                    _input.enabled = false;
                    StartCoroutine(FinishRoutine());
                }
            }

            UpdateStatus();
        }

        private static IEnumerator RejectRoutine(Transform item)
        {
            yield return Tween.Shake(item, 0.35f, 0.12f);
            yield return Tween.ScaleTo(item, Vector3.zero, 0.2f);
            if (item != null)
            {
                Destroy(item.gameObject);
            }
        }

        private IEnumerator CollectRoutine(Transform item, int slot)
        {
            yield return Tween.Punch(item, 0.25f, 0.18f);
            if (item == null)
            {
                yield break;
            }

            item.SetParent(_tray, true);
            var slotPosition = new Vector3((slot - (_goodRequired - 1) * 0.5f) * TraySpacing, 0.12f, 0f);
            StartCoroutine(Tween.ScaleTo(item, Vector3.one * TrayItemScale, 0.45f));
            StartCoroutine(Tween.RotateTo(item, Quaternion.Euler(0f, 90f, 0f), 0.45f));
            yield return Tween.MoveTo(item, _tray.TransformPoint(slotPosition), 0.45f);
        }

        private IEnumerator FinishRoutine()
        {
            yield return new WaitForSeconds(0.75f);
            SetStatus("All picked! Off to the sink...");
            yield return Tween.MoveTo(_tray, _tray.position + Vector3.right * 10f, 0.7f);
            Complete();
        }

        private void UpdateStatus()
        {
            SetStatus($"Picked {_goodPicked}/{_goodRequired}");
        }
    }
}
