using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace ImCooked.UI
{
    /// <summary>
    /// A thick road along a polyline, with a dark outline and a soft drop shadow. Each segment between two points has
    /// its own fill color, so alternating colors make candy-cane stripes.
    /// </summary>
    public class StripedPathGraphic : MaskableGraphic
    {
        // Caps how far a corner vertex is pushed out on a sharp turn.
        private const float MaxMiter = 2f;

        private static readonly Color32 ShadowColor = new Color(0f, 0f, 0f, 0.18f);
        private static readonly Vector2 ShadowOffset = new Vector2(0f, -8f);

        private readonly List<Vector2> _points = new List<Vector2>();
        private readonly List<Color32> _fills = new List<Color32>();
        private float _halfWidth;
        private float _outlineWidth;
        private Color32 _outlineColor;

        /// <summary>
        /// Sets the road, in this graphic's local space. <paramref name="fills"/> holds one color per segment, so one
        /// fewer than <paramref name="points"/>.
        /// </summary>
        public void SetPath(IReadOnlyList<Vector2> points, IReadOnlyList<Color> fills, float width, float outlineWidth,
            Color outlineColor)
        {
            _points.Clear();
            _points.AddRange(points);
            _fills.Clear();
            foreach (var fill in fills)
            {
                _fills.Add(fill);
            }

            _halfWidth = width * 0.5f;
            _outlineWidth = outlineWidth;
            _outlineColor = outlineColor;
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            if (_points.Count < 2 || _fills.Count < _points.Count - 1)
            {
                return;
            }

            var outer = _halfWidth + _outlineWidth;
            AddStrip(vh, ShadowOffset, outer, null, ShadowColor);
            AddStrip(vh, Vector2.zero, outer, null, _outlineColor);
            AddStrip(vh, Vector2.zero, _halfWidth, _fills, default);
        }

        private void AddStrip(VertexHelper vh, Vector2 offset, float halfWidth, List<Color32> fills, Color32 color)
        {
            for (var i = 0; i < _points.Count - 1; i++)
            {
                var segmentColor = fills != null ? fills[i] : color;
                var a = _points[i] + offset;
                var b = _points[i + 1] + offset;
                var normalA = Miter(i) * halfWidth;
                var normalB = Miter(i + 1) * halfWidth;

                // Neighbouring quads share corner positions (but not vertices, so each keeps its own color).
                var start = vh.currentVertCount;
                vh.AddVert(a - normalA, segmentColor, Vector4.zero);
                vh.AddVert(a + normalA, segmentColor, Vector4.zero);
                vh.AddVert(b + normalB, segmentColor, Vector4.zero);
                vh.AddVert(b - normalB, segmentColor, Vector4.zero);
                vh.AddTriangle(start, start + 1, start + 2);
                vh.AddTriangle(start + 2, start + 3, start);
            }
        }

        // The direction to offset a point's corners in, scaled so the road keeps its width through a turn.
        private Vector2 Miter(int index)
        {
            var before = Normal(Mathf.Max(index - 1, 0));
            var after = Normal(Mathf.Min(index, _points.Count - 2));
            var miter = (before + after).normalized;
            if (miter.sqrMagnitude < 0.5f)
            {
                return before;
            }

            return miter / Mathf.Max(Vector2.Dot(miter, before), 1f / MaxMiter);
        }

        private Vector2 Normal(int segment)
        {
            var direction = (_points[segment + 1] - _points[segment]).normalized;
            return new Vector2(-direction.y, direction.x);
        }
    }
}
