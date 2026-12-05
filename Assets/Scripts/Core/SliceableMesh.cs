using System.Collections.Generic;
using UnityEngine;

namespace ImCooked.Core
{
    /// <summary>
    /// An ingredient's model as one mesh that <see cref="MeshSlicer"/> can cut, lying on the cutting board: length
    /// along X matching Size.x, underside at y = 0, centred, with the flesh material appended for cut faces. Round
    /// ingredients are turned on their side (top towards -X) so they cut into rounds, the way tomatoes are sliced.
    /// Built once per ingredient; needs the model's meshes to be readable (Read/Write enabled on import).
    /// </summary>
    public sealed class SliceableMesh
    {
        // A slice for the tray or dish samples this much of the ingredient's length, then is scaled flat.
        private const float SliceSampleFraction = 0.05f;

        // Slices from the very ends are mostly tip; they are sampled a little further in.
        private const float MaxSlicePosition = 0.8f;
        private const int SlicePositionSteps = 20;

        private static readonly Dictionary<IngredientDefinition, SliceableMesh> Cache = new Dictionary<IngredientDefinition, SliceableMesh>();
        private static readonly HashSet<GameObject> ReportedUnreadable = new HashSet<GameObject>();

        private readonly Dictionary<int, Mesh> _slices = new Dictionary<int, Mesh>();
        private readonly GameObject _model;
        private readonly Vector3 _size;
        private readonly Color _fleshColor;
        private readonly bool _onSide;
        private Bounds _skinBounds;
        private Material[] _materials;

        private SliceableMesh(GameObject model, Vector3 size, Color fleshColor, bool onSide)
        {
            _model = model;
            _size = size;
            _fleshColor = fleshColor;
            _onSide = onSide;
        }

        public Vector3[] Vertices { get; private set; }
        public Vector3[] Normals { get; private set; }

        /// <summary>Triangles of each of the model's submeshes; submesh 0 is the skin.</summary>
        public int[][] Triangles { get; private set; }

        /// <summary>The model's materials followed by the flesh material, matching meshes from <see cref="MeshSlicer"/>.</summary>
        public Material[] Materials
        {
            get
            {
                // The flesh material is made at runtime, so loading a scene can unload it; fetch it again if so.
                var flesh = _materials.Length - 1;
                if (_materials[flesh] == null)
                {
                    _materials[flesh] = Greybox.GetMaterial(_fleshColor);
                }

                return _materials;
            }
        }

        /// <summary>
        /// Which submeshes make up the body: the skin and anything joined to it, such as stripes. Stems and leaves are
        /// separate parts and are left out of slices.
        /// </summary>
        public bool[] IsBody { get; private set; }

        public int SubmeshCount => Triangles.Length;
        public int FleshSubmesh => Triangles.Length;
        public Bounds Bounds { get; private set; }

        /// <summary>The ingredient's sliceable mesh, or null when it has no model or the model can't be read.</summary>
        public static SliceableMesh For(IngredientDefinition ingredient)
        {
            if (ingredient == null || ingredient.Model == null)
            {
                return null;
            }

            var onSide = ingredient.Shape == IngredientShape.Round;
            if (Cache.TryGetValue(ingredient, out var cached) && cached._model == ingredient.Model &&
                cached._size == ingredient.Size && cached._fleshColor == ingredient.FleshColor && cached._onSide == onSide)
            {
                return cached;
            }

            var built = new SliceableMesh(ingredient.Model, ingredient.Size, ingredient.FleshColor, onSide);
            if (!built.Build())
            {
                built = null;
            }

            Cache[ingredient] = built;
            return built;
        }

        /// <summary>
        /// A thin cross-section of the body lying flat, for slices in the tray and dish: centred on the origin in x
        /// and z with the ingredient's widest body section 1 unit across, and 1 unit thick from y = 0. Scale it to the
        /// slice's size.
        /// </summary>
        /// <param name="position">Where along the body it was cut, from -1 (one end) to 1 (the other).</param>
        public Mesh GetSlice(float position)
        {
            var step = Mathf.RoundToInt(Mathf.Clamp(position, -MaxSlicePosition, MaxSlicePosition) * SlicePositionSteps);
            // A stored null means this section is empty; a destroyed mesh is rebuilt.
            if (_slices.TryGetValue(step, out var cached) && (cached != null || ReferenceEquals(cached, null)))
            {
                return cached;
            }

            var width = _skinBounds.size.x * SliceSampleFraction;
            var center = _skinBounds.center.x + _skinBounds.extents.x * step / SlicePositionSteps;
            var start = center - width * 0.5f;
            var mesh = MeshSlicer.Slice(this, start, start + width, true);
            if (mesh == null)
            {
                _slices[step] = null;
                return null;
            }

            // Turn the cut faces up (x -> y, y -> -x), normalise the size and centre the section.
            var vertices = new List<Vector3>();
            var normals = new List<Vector3>();
            mesh.GetVertices(vertices);
            mesh.GetNormals(normals);
            var section = new Bounds(vertices[0], Vector3.zero);
            foreach (var vertex in vertices)
            {
                section.Encapsulate(vertex);
            }

            var across = Mathf.Max(_skinBounds.size.y, _skinBounds.size.z, 0.0001f);
            for (var i = 0; i < vertices.Count; i++)
            {
                var v = vertices[i];
                vertices[i] = new Vector3(-(v.y - section.center.y) / across, (v.x - start) / width, (v.z - section.center.z) / across);
                var n = normals[i];
                normals[i] = new Vector3(-n.y * across, n.x * width, n.z * across).normalized;
            }

            mesh.SetVertices(vertices);
            mesh.SetNormals(normals);
            mesh.RecalculateBounds();
            mesh.name = $"{_model.name} Slice {step}";
            _slices[step] = mesh;
            return mesh;
        }

        private bool Build()
        {
            var filters = _model.GetComponentsInChildren<MeshFilter>(true);
            var vertices = new List<Vector3>();
            var normals = new List<Vector3>();
            var triangles = new List<int[]>();
            var materials = new List<Material>();
            var meshVertices = new List<Vector3>();
            var meshNormals = new List<Vector3>();

            foreach (var filter in filters)
            {
                var mesh = filter.sharedMesh;
                if (mesh == null)
                {
                    continue;
                }

                if (!mesh.isReadable)
                {
                    if (ReportedUnreadable.Add(_model))
                    {
                        Debug.LogWarning($"{_model.name}: enable Read/Write in its import settings so it can be sliced. " +
                                         "Its slices fall back to greybox.", _model);
                    }

                    return false;
                }

                // Prefab assets have no parent, so this is the mesh's transform relative to the model root, root included.
                var toModel = filter.transform.localToWorldMatrix;
                if (_onSide)
                {
                    toModel = Matrix4x4.Rotate(Quaternion.Euler(0f, 0f, 90f)) * toModel;
                }

                var normalMatrix = toModel.inverse.transpose;
                var offset = vertices.Count;
                mesh.GetVertices(meshVertices);
                mesh.GetNormals(meshNormals);
                for (var i = 0; i < meshVertices.Count; i++)
                {
                    vertices.Add(toModel.MultiplyPoint3x4(meshVertices[i]));
                    normals.Add(i < meshNormals.Count ? normalMatrix.MultiplyVector(meshNormals[i]).normalized : Vector3.up);
                }

                var renderer = filter.GetComponent<Renderer>();
                var rendererMaterials = renderer != null ? renderer.sharedMaterials : new Material[0];
                for (var submesh = 0; submesh < mesh.subMeshCount; submesh++)
                {
                    var submeshTriangles = mesh.GetTriangles(submesh);
                    for (var i = 0; i < submeshTriangles.Length; i++)
                    {
                        submeshTriangles[i] += offset;
                    }

                    triangles.Add(submeshTriangles);
                    materials.Add(submesh < rendererMaterials.Length ? rendererMaterials[submesh] : null);
                }
            }

            if (vertices.Count == 0 || triangles.Count == 0)
            {
                return false;
            }

            // The same fit as whole ingredients: uniform scale to Size.x, underside centred on the origin.
            var bounds = new Bounds(vertices[0], Vector3.zero);
            foreach (var vertex in vertices)
            {
                bounds.Encapsulate(vertex);
            }

            var fit = bounds.size.x > 0f ? _size.x / bounds.size.x : 1f;
            var origin = new Vector3(bounds.center.x, bounds.min.y, bounds.center.z);
            for (var i = 0; i < vertices.Count; i++)
            {
                vertices[i] = (vertices[i] - origin) * fit;
            }

            Vertices = vertices.ToArray();
            Normals = normals.ToArray();
            Triangles = triangles.ToArray();
            materials.Add(Greybox.GetMaterial(_fleshColor));
            _materials = materials.ToArray();
            Bounds = new Bounds((bounds.center - origin) * fit, bounds.size * fit);

            _skinBounds = new Bounds(Vertices[Triangles[0].Length > 0 ? Triangles[0][0] : 0], Vector3.zero);
            var skinPoints = new HashSet<Vector3Int>();
            foreach (var index in Triangles[0])
            {
                _skinBounds.Encapsulate(Vertices[index]);
                skinPoints.Add(Weld(Vertices[index]));
            }

            // A part touching the skin (sharing a point with it) belongs to the body.
            IsBody = new bool[Triangles.Length];
            IsBody[0] = true;
            for (var submesh = 1; submesh < Triangles.Length; submesh++)
            {
                foreach (var index in Triangles[submesh])
                {
                    if (skinPoints.Contains(Weld(Vertices[index])))
                    {
                        IsBody[submesh] = true;
                        break;
                    }
                }
            }

            return true;
        }

        private static Vector3Int Weld(Vector3 point)
        {
            return Vector3Int.RoundToInt(point * 1e4f);
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetCache()
        {
            Cache.Clear();
            ReportedUnreadable.Clear();
        }
    }
}
