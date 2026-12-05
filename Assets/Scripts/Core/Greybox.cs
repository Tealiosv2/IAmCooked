using System.Collections.Generic;
using UnityEngine;

namespace ImCooked.Core
{
    /// <summary>
    /// Builds placeholder geometry from primitives. Static colors share one material per color; colors that
    /// animate every frame go through a property block so they don't create materials.
    /// </summary>
    public static class Greybox
    {
        // Lives in Assets/Resources so it is always included in builds.
        private const string MaterialResourcePath = "GreyboxLit";

        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int ColorId = Shader.PropertyToID("_Color");
        private static readonly Dictionary<Color, Material> Materials = new Dictionary<Color, Material>();
        private static Material _baseMaterial;
        private static MaterialPropertyBlock _block;

        public static GameObject Create(PrimitiveType type, string name, Transform parent, Vector3 localPosition,
            Vector3 localScale, Color color, bool keepCollider = false)
        {
            var go = GameObject.CreatePrimitive(type);
            go.name = name;
            if (!keepCollider)
            {
                // Immediate so a raycast later this frame can't hit decorative geometry.
                Object.DestroyImmediate(go.GetComponent<Collider>());
            }

            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPosition;
            go.transform.localScale = localScale;
            SetColor(go.GetComponent<Renderer>(), color);
            return go;
        }

        public static void SetColor(Renderer renderer, Color color)
        {
            if (renderer != null)
            {
                renderer.sharedMaterial = GetMaterial(color);
            }
        }

        /// <summary>
        /// For colors that change every frame (wash progress, oven glow). A material index limits the color to that
        /// material, leaving the renderer's other materials as they are.
        /// </summary>
        public static void SetDynamicColor(Renderer renderer, Color color, int materialIndex = -1)
        {
            if (renderer == null)
            {
                return;
            }

            _block ??= new MaterialPropertyBlock();
            if (materialIndex < 0)
            {
                renderer.GetPropertyBlock(_block);
            }
            else
            {
                renderer.GetPropertyBlock(_block, materialIndex);
            }

            _block.SetColor(BaseColorId, color);
            _block.SetColor(ColorId, color);
            if (materialIndex < 0)
            {
                renderer.SetPropertyBlock(_block);
            }
            else
            {
                renderer.SetPropertyBlock(_block, materialIndex);
            }
        }

        public static Material GetMaterial(Color color)
        {
            if (Materials.TryGetValue(color, out var material) && material != null)
            {
                return material;
            }

            material = new Material(GetBaseMaterial()) { name = "Greybox " + ColorUtility.ToHtmlStringRGBA(color) };
            material.color = color;
            if (material.HasProperty(BaseColorId))
            {
                material.SetColor(BaseColorId, color);
            }

            Materials[color] = material;
            return material;
        }

        private static Material GetBaseMaterial()
        {
            if (_baseMaterial != null)
            {
                return _baseMaterial;
            }

            _baseMaterial = Resources.Load<Material>(MaterialResourcePath);
            if (_baseMaterial == null)
            {
                var probe = GameObject.CreatePrimitive(PrimitiveType.Cube);
                _baseMaterial = probe.GetComponent<Renderer>().sharedMaterial;
                Object.DestroyImmediate(probe);
            }

            return _baseMaterial;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetCache()
        {
            Materials.Clear();
            _baseMaterial = null;
        }
    }
}
