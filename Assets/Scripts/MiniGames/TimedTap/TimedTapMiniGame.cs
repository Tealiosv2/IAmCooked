using System.Collections;
using System.Collections.Generic;
using ImCooked.Core;
using ImCooked.Scoring;
using UnityEngine;

namespace ImCooked.MiniGames
{
    /// <summary>
    /// Oven: a gauge needle climbs from the start value to the end value; one tap locks it in and is scored by its
    /// distance from the target. Then the oven loads or unloads the dish.
    /// </summary>
    public class TimedTapMiniGame : MiniGameBase
    {
        private const float GaugeX = 2.5f;
        private const float GaugeZ = -0.3f;
        private const float GaugeBottom = 0.3f;
        private const float GaugeHeight = 2.2f;
        // The assembled dish (about 2.3 across with its handles) shrunk to fit through the oven door, handles to the sides.
        private const float DishScale = 0.62f;
        private const float DishYaw = 0f;
        private const float DoorOpenDegrees = -85f;

        private static readonly Vector3 OvenInside = new Vector3(0f, 0.55f, 0.5f);
        private static readonly Vector3 OvenMouth = new Vector3(0f, 0.55f, -1.3f);
        // Left of the oven, below the HUD; the gauge stands on the right.
        private static readonly Vector3 SideTableTop = new Vector3(-3.4f, 0.9f, -0.6f);

        private static readonly Color FloorColor = new Color(0.55f, 0.5f, 0.45f);
        private static readonly Color BodyColor = new Color(0.27f, 0.28f, 0.3f);
        private static readonly Color PanelColor = new Color(0.14f, 0.14f, 0.16f);
        private static readonly Color DoorColor = new Color(0.36f, 0.37f, 0.4f);
        private static readonly Color CavityColor = new Color(0.04f, 0.03f, 0.03f);
        private static readonly Color SteelColor = new Color(0.75f, 0.77f, 0.8f);
        private static readonly Color TableColor = new Color(0.62f, 0.45f, 0.3f);
        private static readonly Color GaugeBackColor = new Color(0.1f, 0.1f, 0.12f);
        private static readonly Color PerfectZoneColor = new Color(0.3f, 0.85f, 0.35f);
        private static readonly Color GoodZoneColor = new Color(0.95f, 0.8f, 0.3f);
        private static readonly Color NeedleColor = Color.white;
        private static readonly Color CoolGlow = new Color(0.12f, 0.08f, 0.07f);
        private static readonly Color HotGlow = new Color(1f, 0.45f, 0.12f);
        private static readonly Color WarningGlow = new Color(1f, 0.62f, 0.02f);
        private static readonly Color SteamColor = new Color(0.95f, 0.95f, 0.95f);

        private TimedTapHandler _input;
        private Transform _doorHinge;
        private Renderer _window;
        private Transform _dial;
        private Transform _needle;
        private Renderer _needleRenderer;
        private PlatedDishView _dish;

        public bool IsRunning { get; private set; }
        public float CurrentValue { get; private set; }
        public float TargetValue => Config.TargetValue;

        private TimedTapStepConfig Config => (TimedTapStepConfig)Step.Config;

        protected override void OnBegin()
        {
            BuildOven();
            BuildGauge();

            var dishPosition = Config.OvenAction == OvenAction.UnloadDish ? OvenInside : SideTableTop;
            _dish = PlatedDishView.CreateAssembled(Context.Recipe, Context.Dish, transform, dishPosition, DishYaw, DishScale);

            _input = gameObject.AddComponent<TimedTapHandler>();
            _input.Tapped += Resolve;
            _input.enabled = false;

            CurrentValue = Config.StartValue;
            UpdateMeterVisuals();
            StartCoroutine(RunRoutine());
        }

        private void BuildOven()
        {
            Greybox.Create(PrimitiveType.Cube, "Floor", transform, new Vector3(0f, -0.05f, 0f), new Vector3(14f, 0.1f, 8f), FloorColor);
            Greybox.Create(PrimitiveType.Cube, "Oven Body", transform, new Vector3(0f, 1.3f, 0.4f), new Vector3(3.2f, 2.6f, 1.8f), BodyColor);
            Greybox.Create(PrimitiveType.Cube, "Control Panel", transform, new Vector3(0f, 2.3f, -0.52f), new Vector3(3f, 0.4f, 0.05f), PanelColor);
            Greybox.Create(PrimitiveType.Cube, "Oven Mouth", transform, new Vector3(0f, 1f, -0.505f), new Vector3(2.6f, 1.5f, 0.01f), CavityColor);

            _dial = new GameObject("Dial").transform;
            _dial.SetParent(transform, false);
            _dial.localPosition = new Vector3(-0.9f, 2.3f, -0.56f);
            var knob = Greybox.Create(PrimitiveType.Cylinder, "Knob", _dial, Vector3.zero, new Vector3(0.26f, 0.03f, 0.26f), SteelColor);
            knob.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            Greybox.Create(PrimitiveType.Cube, "Pointer", _dial, new Vector3(0f, 0.08f, -0.035f), new Vector3(0.03f, 0.09f, 0.02f), PanelColor);

            // Hinged along its bottom edge so it drops open towards the camera.
            _doorHinge = new GameObject("Door Hinge").transform;
            _doorHinge.SetParent(transform, false);
            _doorHinge.localPosition = new Vector3(0f, 0.18f, -0.56f);
            Greybox.Create(PrimitiveType.Cube, "Door", _doorHinge, new Vector3(0f, 0.85f, 0f), new Vector3(2.8f, 1.7f, 0.08f), DoorColor);
            _window = Greybox.Create(PrimitiveType.Cube, "Window", _doorHinge, new Vector3(0f, 0.9f, -0.045f),
                new Vector3(1.8f, 0.85f, 0.02f), CoolGlow).GetComponent<Renderer>();
            Greybox.Create(PrimitiveType.Cube, "Handle", _doorHinge, new Vector3(0f, 1.55f, -0.12f), new Vector3(1.6f, 0.07f, 0.07f), SteelColor);

            Greybox.Create(PrimitiveType.Cube, "Side Table", transform, new Vector3(SideTableTop.x, SideTableTop.y * 0.5f, SideTableTop.z),
                new Vector3(1.6f, SideTableTop.y, 1.6f), TableColor);
        }

        private void BuildGauge()
        {
            var gauge = new GameObject("Gauge").transform;
            gauge.SetParent(transform, false);
            gauge.localPosition = new Vector3(GaugeX, 0f, GaugeZ);

            Greybox.Create(PrimitiveType.Cube, "Stand", gauge, new Vector3(0f, GaugeBottom * 0.5f, 0.05f), new Vector3(0.12f, GaugeBottom, 0.12f), PanelColor);
            Greybox.Create(PrimitiveType.Cube, "Back", gauge, new Vector3(0f, GaugeBottom + GaugeHeight * 0.5f, 0f),
                new Vector3(0.4f, GaugeHeight + 0.1f, 0.1f), GaugeBackColor);

            // Draw the two tightest tiers as target bands around the target value.
            var tiers = new List<ScoreTier>();
            foreach (var tier in Config.Tiers.Tiers)
            {
                if (tier != null && tier.Quality != ActionQuality.Rejected)
                {
                    tiers.Add(tier);
                }
            }

            tiers.Sort((a, b) => a.MaxDeviation.CompareTo(b.MaxDeviation));
            var targetY = ValueToY(Config.TargetValue);
            if (tiers.Count > 1)
            {
                Greybox.Create(PrimitiveType.Cube, "Good Zone", gauge, new Vector3(0f, targetY, -0.055f),
                    new Vector3(0.36f, ValueSpan(tiers[1].MaxDeviation * 2f), 0.01f), GoodZoneColor);
            }

            if (tiers.Count > 0)
            {
                Greybox.Create(PrimitiveType.Cube, "Perfect Zone", gauge, new Vector3(0f, targetY, -0.065f),
                    new Vector3(0.36f, ValueSpan(tiers[0].MaxDeviation * 2f), 0.01f), PerfectZoneColor);
            }

            _needle = Greybox.Create(PrimitiveType.Cube, "Needle", gauge, new Vector3(0f, ValueToY(Config.StartValue), -0.09f),
                new Vector3(0.6f, 0.05f, 0.04f), NeedleColor).transform;
            _needleRenderer = _needle.GetComponent<Renderer>();
        }

        private IEnumerator RunRoutine()
        {
            SetStatus($"Get ready...   Target {FormatValue(Config.TargetValue)}");
            yield return new WaitForSeconds(Config.StartDelay);

            IsRunning = true;
            _input.enabled = true;
            ReportActionStart(_needle.position);

            var elapsed = 0f;
            while (IsRunning)
            {
                elapsed += Time.deltaTime;
                var t = Mathf.Clamp01(elapsed / Config.Duration);
                CurrentValue = Mathf.Lerp(Config.StartValue, Config.EndValue, t);
                UpdateMeterVisuals();
                SetStatus($"{Config.MeterLabel}: {FormatValue(CurrentValue)}   ·   Target {FormatValue(Config.TargetValue)}");

                if (t >= 1f)
                {
                    // Nobody tapped: auto-trigger at the end value.
                    Resolve();
                    yield break;
                }

                yield return null;
            }
        }

        private void Resolve()
        {
            if (!IsRunning)
            {
                return;
            }

            IsRunning = false;
            _input.enabled = false;

            var tier = Config.Tiers.Evaluate(CurrentValue - Config.TargetValue);
            ReportAction(ActionResult.FromTier(tier, _needle.position + Vector3.right * 0.7f));
            if (Config.SetsDoneness)
            {
                Context.Dish.IsCooked = true;
                Context.Dish.CookQuality = tier.Quality;
            }

            StartCoroutine(OutroRoutine(tier));
        }

        private IEnumerator OutroRoutine(ScoreTier tier)
        {
            SetStatus($"{Config.MeterLabel}: {FormatValue(CurrentValue)}   ·   {tier.Label}");
            StartCoroutine(FlashNeedle(QualityPalette.For(tier.Quality)));
            yield return new WaitForSeconds(0.4f);

            switch (_dish != null ? Config.OvenAction : OvenAction.None)
            {
                case OvenAction.LoadDish:
                    yield return Tween.RotateTo(_doorHinge, Quaternion.Euler(DoorOpenDegrees, 0f, 0f), 0.35f);
                    yield return Tween.MoveTo(_dish.transform, transform.TransformPoint(OvenMouth), 0.35f);
                    yield return Tween.MoveTo(_dish.transform, transform.TransformPoint(OvenInside), 0.35f);
                    yield return Tween.RotateTo(_doorHinge, Quaternion.identity, 0.35f);
                    break;
                case OvenAction.UnloadDish:
                    yield return Tween.RotateTo(_doorHinge, Quaternion.Euler(DoorOpenDegrees, 0f, 0f), 0.35f);
                    if (Context.Dish.IsCooked)
                    {
                        _dish.ApplyDoneness(Context.Dish.CookQuality);
                    }

                    yield return Tween.MoveTo(_dish.transform, transform.TransformPoint(OvenMouth), 0.35f);
                    StartCoroutine(SteamRoutine(_dish.transform.position));
                    yield return Tween.MoveTo(_dish.transform, transform.TransformPoint(SideTableTop), 0.4f);
                    break;
            }

            yield return new WaitForSeconds(0.9f);
            Complete();
        }

        private IEnumerator FlashNeedle(Color color)
        {
            for (var i = 0; i < 6; i++)
            {
                Greybox.SetDynamicColor(_needleRenderer, i % 2 == 0 ? color : NeedleColor);
                yield return new WaitForSeconds(0.1f);
            }

            Greybox.SetDynamicColor(_needleRenderer, color);
        }

        private IEnumerator SteamRoutine(Vector3 origin)
        {
            const float seconds = 1.1f;
            var puffs = new List<Transform>();
            for (var i = 0; i < 6; i++)
            {
                var offset = new Vector3(Random.Range(-0.4f, 0.4f), 0.15f, Random.Range(-0.3f, 0.3f));
                puffs.Add(Greybox.Create(PrimitiveType.Sphere, "Steam", transform, transform.InverseTransformPoint(origin) + offset,
                    Vector3.one * 0.15f, SteamColor).transform);
            }

            for (var t = 0f; t < seconds; t += Time.deltaTime)
            {
                var size = Mathf.Lerp(0.15f, 0.5f, t / seconds) * (1f - t / seconds);
                foreach (var puff in puffs)
                {
                    puff.position += Vector3.up * (0.9f * Time.deltaTime);
                    puff.localScale = Vector3.one * size;
                }

                yield return null;
            }

            foreach (var puff in puffs)
            {
                Destroy(puff.gameObject);
            }
        }

        private void UpdateMeterVisuals()
        {
            var t = Mathf.InverseLerp(Config.StartValue, Config.EndValue, CurrentValue);
            var needle = _needle.localPosition;
            needle.y = ValueToY(CurrentValue);
            _needle.localPosition = needle;
            _dial.localRotation = Quaternion.Euler(0f, 0f, -270f * t);

            var glow = Color.Lerp(CoolGlow, HotGlow, t);
            if (Config.WarningValue > Config.StartValue && CurrentValue >= Config.WarningValue)
            {
                glow = Color.Lerp(HotGlow, WarningGlow, 0.6f + 0.4f * Mathf.Sin(Time.time * 18f));
            }

            Greybox.SetDynamicColor(_window, glow);
        }

        private float ValueToY(float value)
        {
            return GaugeBottom + GaugeHeight * Mathf.InverseLerp(Config.StartValue, Config.EndValue, value);
        }

        private float ValueSpan(float valueDelta)
        {
            var range = Mathf.Abs(Config.EndValue - Config.StartValue);
            return range > 0f ? Mathf.Min(GaugeHeight, GaugeHeight * Mathf.Abs(valueDelta) / range) : 0f;
        }

        private string FormatValue(float value)
        {
            return $"{value:0}{Config.UnitSuffix}";
        }
    }
}
