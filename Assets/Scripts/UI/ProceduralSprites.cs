using System;
using UnityEngine;

namespace ImCooked.UI
{
    /// <summary>
    /// Placeholder sprites drawn at runtime from distance functions, so menus need no imported art. Shapes are white,
    /// to be tinted with the Image color; the star and chef's hat have a dark outline baked in.
    /// </summary>
    public static class ProceduralSprites
    {
        private static readonly Color OutlineColor = new Color(0.3f, 0.18f, 0.12f);

        private static Sprite _circle;
        private static Sprite _roundedRect;
        private static Sprite _star;
        private static Sprite _chefHat;
        private static Sprite _gear;

        public static Sprite Circle
        {
            get
            {
                if (_circle == null)
                {
                    _circle = Rasterize("Circle", 128, p => p.magnitude - 0.47f, null, 0f, 0f);
                }

                return _circle;
            }
        }

        /// <summary>Nine-sliced: use it with <see cref="UnityEngine.UI.Image.Type.Sliced"/>.</summary>
        public static Sprite RoundedRect
        {
            get
            {
                if (_roundedRect == null)
                {
                    _roundedRect = Rasterize("Rounded Rect", 64, p => RoundedBox(p, new Vector2(0.47f, 0.47f), 0.3f),
                        null, 0f, 24f);
                }

                return _roundedRect;
            }
        }

        /// <summary>A five-pointed star, point up.</summary>
        public static Sprite Star
        {
            get
            {
                if (_star == null)
                {
                    _star = Rasterize("Star", 96, p => Star5(p + new Vector2(0f, 0.04f), 0.4f, 0.45f), null, 0.055f, 0f);
                }

                return _star;
            }
        }

        public static Sprite ChefHat
        {
            get
            {
                if (_chefHat == null)
                {
                    _chefHat = Rasterize("Chef Hat", 128, ChefHatShape, ChefHatLines, 0.035f, 0f);
                }

                return _chefHat;
            }
        }

        /// <summary>An eight-toothed cog with a hole in the middle, for settings buttons.</summary>
        public static Sprite Gear
        {
            get
            {
                if (_gear == null)
                {
                    _gear = Rasterize("Gear", 96, GearShape, null, 0f, 0f);
                }

                return _gear;
            }
        }

        /// <summary>
        /// A 2x2 gingham check (light, two mid cells, dark). Draw it in a RawImage and tile it with the uvRect: it is
        /// point-filtered, so each texel stays a crisp square.
        /// </summary>
        public static Texture2D CreateGingham(Color light, Color dark)
        {
            var mid = Color.Lerp(light, dark, 0.5f);
            var texture = new Texture2D(2, 2, TextureFormat.RGBA32, false)
            {
                name = "Gingham",
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Repeat
            };
            texture.SetPixels(new[] { light, mid, mid, dark });
            texture.Apply(false, true);
            return texture;
        }

        /// <param name="shape">Signed distance to the shape's edge, negative inside, in texture widths from the center.</param>
        /// <param name="lines">Signed distance to detail lines drawn in the outline color, or null for none.</param>
        /// <param name="outline">Outline thickness outside the shape, in texture widths. Zero for none.</param>
        /// <param name="border">Nine-slice border in pixels, or zero.</param>
        private static Sprite Rasterize(string name, int size, Func<Vector2, float> shape, Func<Vector2, float> lines,
            float outline, float border)
        {
            var edge = outline > 0f ? OutlineColor : Color.white;
            var pixels = new Color32[size * size];
            for (var y = 0; y < size; y++)
            {
                for (var x = 0; x < size; x++)
                {
                    var p = new Vector2((x + 0.5f) / size - 0.5f, (y + 0.5f) / size - 0.5f);

                    // In pixels, so a one-pixel ramp across the edge anti-aliases it.
                    var distance = shape(p) * size;
                    var fill = Mathf.Clamp01(0.5f - distance);
                    if (lines != null)
                    {
                        fill *= Mathf.Clamp01(0.5f + lines(p) * size);
                    }

                    var color = Color.Lerp(edge, Color.white, fill);
                    color.a = Mathf.Clamp01(0.5f - (distance - outline * size));
                    pixels[y * size + x] = color;
                }
            }

            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                name = name,
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp
            };
            texture.SetPixels32(pixels);
            texture.Apply(false, true);

            var sprite = Sprite.Create(texture, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f), 100f, 0,
                SpriteMeshType.FullRect, new Vector4(border, border, border, border));
            sprite.name = name;
            return sprite;
        }

        private static float ChefHatShape(Vector2 p)
        {
            var puffs = Mathf.Min(CircleDistance(p, new Vector2(-0.21f, 0.06f), 0.165f),
                Mathf.Min(CircleDistance(p, new Vector2(0.21f, 0.06f), 0.165f), CircleDistance(p, new Vector2(0f, 0.19f), 0.2f)));
            var crown = RoundedBox(p - new Vector2(0f, -0.08f), new Vector2(0.17f, 0.13f), 0.02f);
            var band = RoundedBox(p - new Vector2(0f, -0.28f), new Vector2(0.2f, 0.09f), 0.04f);
            return Mathf.Min(puffs, Mathf.Min(crown, band));
        }

        // The seam above the band and two pleats in the crown.
        private static float ChefHatLines(Vector2 p)
        {
            var seam = Segment(p, new Vector2(-0.2f, -0.19f), new Vector2(0.2f, -0.19f));
            var pleats = Mathf.Min(Segment(p, new Vector2(-0.07f, -0.15f), new Vector2(-0.09f, 0.03f)),
                Segment(p, new Vector2(0.07f, -0.15f), new Vector2(0.09f, 0.03f)));
            return Mathf.Min(seam, pleats) - 0.012f;
        }

        private static float GearShape(Vector2 p)
        {
            const int teeth = 8;
            const float sector = Mathf.PI * 2f / teeth;

            // Folded into one tooth's sector, so a single box draws every tooth.
            var angle = Mathf.Repeat(Mathf.Atan2(p.y, p.x) + sector * 0.5f, sector) - sector * 0.5f;
            var folded = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * p.magnitude;
            var wheel = Mathf.Min(p.magnitude - 0.3f, RoundedBox(folded - new Vector2(0.34f, 0f), new Vector2(0.09f, 0.07f), 0.025f));
            return Mathf.Max(wheel, 0.12f - p.magnitude);
        }

        private static float CircleDistance(Vector2 p, Vector2 center, float radius)
        {
            return Vector2.Distance(p, center) - radius;
        }

        private static float RoundedBox(Vector2 p, Vector2 halfSize, float radius)
        {
            var q = new Vector2(Mathf.Abs(p.x), Mathf.Abs(p.y)) - halfSize + new Vector2(radius, radius);
            return Vector2.Max(q, Vector2.zero).magnitude + Mathf.Min(Mathf.Max(q.x, q.y), 0f) - radius;
        }

        private static float Segment(Vector2 p, Vector2 a, Vector2 b)
        {
            var pa = p - a;
            var ba = b - a;
            var h = Mathf.Clamp01(Vector2.Dot(pa, ba) / Vector2.Dot(ba, ba));
            return (pa - ba * h).magnitude;
        }

        // Inigo Quilez's five-pointed star: outer radius r, inner-point ratio rf.
        private static float Star5(Vector2 p, float r, float rf)
        {
            var k1 = new Vector2(0.809016994375f, -0.587785252292f);
            var k2 = new Vector2(-k1.x, k1.y);
            p.x = Mathf.Abs(p.x);
            p -= 2f * Mathf.Max(Vector2.Dot(k1, p), 0f) * k1;
            p -= 2f * Mathf.Max(Vector2.Dot(k2, p), 0f) * k2;
            p.x = Mathf.Abs(p.x);
            p.y -= r;
            var ba = rf * new Vector2(-k1.y, k1.x) - new Vector2(0f, 1f);
            var h = Mathf.Clamp(Vector2.Dot(p, ba) / Vector2.Dot(ba, ba), 0f, r);
            return (p - ba * h).magnitude * Mathf.Sign(p.y * ba.x - p.x * ba.y);
        }
    }
}
