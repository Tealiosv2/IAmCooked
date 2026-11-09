using System.Collections.Generic;
using ImCooked.Scoring;
using UnityEngine;

namespace ImCooked.Core
{
    /// <summary>Greybox baking dish with sauce and placed slices. Rebuilt from <see cref="DishState"/> in later steps.</summary>
    public class DishView : MonoBehaviour
    {
        private const float DishHeight = 0.24f;
        private const float SliceStackStep = 0.012f;
        private const float SliceTiltDegrees = 10f;

        private static readonly Color DishColor = new Color(0.74f, 0.4f, 0.24f);
        private static readonly Color SauceColor = new Color(0.68f, 0.17f, 0.1f);
        private static readonly Color GoldenColor = new Color(0.86f, 0.6f, 0.26f);
        private static readonly Color BrownColor = new Color(0.5f, 0.3f, 0.14f);
        private static readonly Color CharredColor = new Color(0.14f, 0.08f, 0.05f);

        private readonly List<Renderer> _tintRenderers = new List<Renderer>();
        private readonly List<Color> _tintBaseColors = new List<Color>();
        private float _sliceDiameter;

        public float SauceHeight => DishHeight + 0.01f;
        public Transform SlicesRoot { get; private set; }

        public static DishView Create(Transform parent, Vector3 localPosition, float dishRadius, float sliceDiameter)
        {
            var go = new GameObject("Dish");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPosition;
            var view = go.AddComponent<DishView>();
            view.BuildBase(dishRadius, sliceDiameter);
            return view;
        }

        public static DishView CreateFrom(DishState dish, Transform parent, Vector3 localPosition)
        {
            var view = Create(parent, localPosition, dish.DishRadius, dish.SliceDiameter);
            foreach (var placed in dish.PlacedSlices)
            {
                view.AddSlice(placed);
            }

            if (dish.IsCooked)
            {
                view.ApplyDoneness(dish.CookQuality);
            }

            return view;
        }

        public GameObject AddSlice(PlacedSlice placed)
        {
            var slice = IngredientVisuals.CreateSlice(placed.Slice, SlicesRoot, _sliceDiameter, false);
            var radial = new Vector3(placed.LocalPosition.x, 0f, placed.LocalPosition.y);
            var height = SauceHeight + placed.SlotIndex * SliceStackStep;

            // Tip the outer edge up so the spiral reads as overlapping shingles, raised so the inner edge stays above the sauce.
            if (radial.sqrMagnitude > 0.0001f)
            {
                slice.transform.localRotation = Quaternion.AngleAxis(SliceTiltDegrees, Vector3.Cross(radial.normalized, Vector3.up));
                height += Mathf.Sin(SliceTiltDegrees * Mathf.Deg2Rad) * _sliceDiameter * 0.5f;
            }

            slice.transform.localPosition = radial + Vector3.up * height;

            foreach (var sliceRenderer in slice.GetComponentsInChildren<Renderer>())
            {
                RegisterTint(sliceRenderer);
            }

            return slice;
        }

        /// <summary>Tints the dish to show how well it was baked.</summary>
        public void ApplyDoneness(ActionQuality quality)
        {
            for (var i = 0; i < _tintRenderers.Count; i++)
            {
                if (_tintRenderers[i] != null)
                {
                    Greybox.SetColor(_tintRenderers[i], CookedColor(_tintBaseColors[i], quality));
                }
            }
        }

        public static Color CookedColor(Color baseColor, ActionQuality quality)
        {
            switch (quality)
            {
                case ActionQuality.Perfect:
                case ActionQuality.Good:
                    return Color.Lerp(baseColor, GoldenColor, 0.35f);
                case ActionQuality.Ok:
                    return Color.Lerp(baseColor, BrownColor, 0.5f);
                case ActionQuality.Miss:
                    return Color.Lerp(baseColor, CharredColor, 0.72f);
                default:
                    return baseColor;
            }
        }

        private void BuildBase(float dishRadius, float sliceDiameter)
        {
            _sliceDiameter = sliceDiameter;
            var diameter = dishRadius * 2f;
            Greybox.Create(PrimitiveType.Cylinder, "Baking Dish", transform, new Vector3(0f, DishHeight * 0.5f, 0f),
                new Vector3(diameter, DishHeight * 0.5f, diameter), DishColor);
            var sauce = Greybox.Create(PrimitiveType.Cylinder, "Sauce", transform, new Vector3(0f, DishHeight, 0f),
                new Vector3(diameter * 0.88f, 0.01f, diameter * 0.88f), SauceColor);
            RegisterTint(sauce.GetComponent<Renderer>());

            SlicesRoot = new GameObject("Slices").transform;
            SlicesRoot.SetParent(transform, false);
        }

        private void RegisterTint(Renderer tintRenderer)
        {
            _tintRenderers.Add(tintRenderer);
            _tintBaseColors.Add(tintRenderer.sharedMaterial.color);
        }
    }
}
