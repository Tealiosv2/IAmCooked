using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace ImCooked.Core
{
    /// <summary>
    /// Cuts the part of a <see cref="SliceableMesh"/> between two planes across its length (min ≤ x ≤ max) and closes
    /// the cut faces. A face cut through the skin (submesh 0) shows a thin rim of skin around the flesh; stems and
    /// leaves are closed with their own material.
    /// </summary>
    public static class MeshSlicer
    {
        // How far the skin rim reaches in from the edge of a cut face, as a fraction of the way to its centre.
        private const float RimFraction = 0.1f;

        // Keeps the planes off vertices that sit exactly on a cut, so every crossing edge is cut cleanly.
        private const float PlaneNudge = 1e-5f;

        // Cut points closer than this are treated as one when joining the outlines of cut faces.
        private const float WeldPrecision = 1e4f;

        private const int MinPlane = 0;
        private const int MaxPlane = 1;

        private struct PolygonVertex
        {
            public long Id;
            public Vector3 Position;
            public Vector3 Normal;
        }

        private struct CutSegment
        {
            public Vector3 A;
            public Vector3 B;
            public int Submesh;
        }

        // Working state, reused between calls (slicing only happens on the main thread).
        private static readonly List<Vector3> OutVertices = new List<Vector3>();
        private static readonly List<Vector3> OutNormals = new List<Vector3>();
        private static readonly List<List<int>> OutTriangles = new List<List<int>>();
        private static readonly Dictionary<long, int> OutIndexById = new Dictionary<long, int>();
        private static readonly Dictionary<(long, long, int), long> CutIds = new Dictionary<(long, long, int), long>();
        private static readonly List<CutSegment>[] Segments = { new List<CutSegment>(), new List<CutSegment>() };
        private static readonly List<PolygonVertex> PolygonA = new List<PolygonVertex>();
        private static readonly List<PolygonVertex> PolygonB = new List<PolygonVertex>();
        private static readonly List<Vector3> Crossings = new List<Vector3>(2);
        private static readonly Dictionary<long, int> WeldNodes = new Dictionary<long, int>();
        private static readonly List<int> UnionParents = new List<int>();
        private static readonly Dictionary<int, List<CutSegment>> Outlines = new Dictionary<int, List<CutSegment>>();
        private static readonly List<(Vector3 Center, float Radius)> SkinFaces = new List<(Vector3, float)>();
        private static long _nextId;

        /// <summary>
        /// The part of <paramref name="source"/> with min ≤ x ≤ max, in the source's space, with one submesh per source
        /// submesh plus the flesh (use <see cref="SliceableMesh.Materials"/>). Pass infinities to leave an end uncut.
        /// With <paramref name="bodyOnly"/>, stems and leaves are left out. Null when nothing lies between the planes.
        /// </summary>
        public static Mesh Slice(SliceableMesh source, float min, float max, bool bodyOnly = false)
        {
            Reset(source);
            min += PlaneNudge;
            max -= PlaneNudge;

            var vertices = source.Vertices;
            var normals = source.Normals;
            for (var submesh = 0; submesh < source.SubmeshCount; submesh++)
            {
                if (bodyOnly && !source.IsBody[submesh])
                {
                    continue;
                }

                var triangles = source.Triangles[submesh];
                for (var t = 0; t + 2 < triangles.Length; t += 3)
                {
                    int i0 = triangles[t], i1 = triangles[t + 1], i2 = triangles[t + 2];
                    float x0 = vertices[i0].x, x1 = vertices[i1].x, x2 = vertices[i2].x;
                    if ((x0 < min && x1 < min && x2 < min) || (x0 > max && x1 > max && x2 > max))
                    {
                        continue;
                    }

                    PolygonA.Clear();
                    PolygonA.Add(new PolygonVertex { Id = i0, Position = vertices[i0], Normal = normals[i0] });
                    PolygonA.Add(new PolygonVertex { Id = i1, Position = vertices[i1], Normal = normals[i1] });
                    PolygonA.Add(new PolygonVertex { Id = i2, Position = vertices[i2], Normal = normals[i2] });

                    var inside = x0 >= min && x1 >= min && x2 >= min && x0 <= max && x1 <= max && x2 <= max;
                    if (!inside)
                    {
                        Clip(PolygonA, PolygonB, MinPlane, min, submesh);
                        Clip(PolygonA, PolygonB, MaxPlane, max, submesh);
                    }

                    for (var k = 1; k + 1 < PolygonA.Count; k++)
                    {
                        var list = OutTriangles[submesh];
                        list.Add(OutIndex(PolygonA[0]));
                        list.Add(OutIndex(PolygonA[k]));
                        list.Add(OutIndex(PolygonA[k + 1]));
                    }
                }
            }

            CapPlane(source, Segments[MinPlane], Vector3.left);
            CapPlane(source, Segments[MaxPlane], Vector3.right);
            if (OutVertices.Count == 0)
            {
                return null;
            }

            var mesh = new Mesh { name = "Sliced Ingredient" };
            if (OutVertices.Count > 65535)
            {
                mesh.indexFormat = IndexFormat.UInt32;
            }

            mesh.SetVertices(OutVertices);
            mesh.SetNormals(OutNormals);
            mesh.subMeshCount = OutTriangles.Count;
            for (var i = 0; i < OutTriangles.Count; i++)
            {
                mesh.SetTriangles(OutTriangles[i], i, false);
            }

            mesh.RecalculateBounds();
            return mesh;
        }

        private static void Reset(SliceableMesh source)
        {
            OutVertices.Clear();
            OutNormals.Clear();
            OutIndexById.Clear();
            CutIds.Clear();
            Segments[MinPlane].Clear();
            Segments[MaxPlane].Clear();
            _nextId = source.Vertices.Length;

            var submeshes = source.SubmeshCount + 1;
            while (OutTriangles.Count < submeshes)
            {
                OutTriangles.Add(new List<int>());
            }

            while (OutTriangles.Count > submeshes)
            {
                OutTriangles.RemoveAt(OutTriangles.Count - 1);
            }

            foreach (var list in OutTriangles)
            {
                list.Clear();
            }
        }

        /// <summary>
        /// Keeps the part of a convex polygon on the inner side of one plane (x ≥ value for the min plane, x ≤ value
        /// for the max plane), recording where the plane cuts it for the cap.
        /// </summary>
        private static void Clip(List<PolygonVertex> polygon, List<PolygonVertex> scratch, int plane, float value, int submesh)
        {
            scratch.Clear();
            Crossings.Clear();
            var count = polygon.Count;
            for (var k = 0; k < count; k++)
            {
                var p = polygon[k];
                var q = polygon[(k + 1) % count];
                var pInside = plane == MinPlane ? p.Position.x >= value : p.Position.x <= value;
                var qInside = plane == MinPlane ? q.Position.x >= value : q.Position.x <= value;
                if (pInside)
                {
                    scratch.Add(p);
                }

                if (pInside != qInside)
                {
                    var cut = Intersect(p, q, plane, value);
                    scratch.Add(cut);
                    Crossings.Add(cut.Position);
                }
            }

            if (Crossings.Count == 2)
            {
                Segments[plane].Add(new CutSegment { A = Crossings[0], B = Crossings[1], Submesh = submesh });
            }

            // The result goes back in the polygon's own list.
            polygon.Clear();
            polygon.AddRange(scratch);
            scratch.Clear();
        }

        private static PolygonVertex Intersect(PolygonVertex p, PolygonVertex q, int plane, float value)
        {
            // Interpolate from the same end whichever triangle asks, so shared edges give identical points.
            var (a, b) = IsBefore(p.Position, q.Position) ? (p, q) : (q, p);
            var t = (value - a.Position.x) / (b.Position.x - a.Position.x);
            var position = Vector3.LerpUnclamped(a.Position, b.Position, t);
            position.x = value;

            var key = (System.Math.Min(p.Id, q.Id), System.Math.Max(p.Id, q.Id), plane);
            if (!CutIds.TryGetValue(key, out var id))
            {
                id = _nextId++;
                CutIds[key] = id;
            }

            return new PolygonVertex
            {
                Id = id,
                Position = position,
                Normal = Vector3.LerpUnclamped(a.Normal, b.Normal, t).normalized,
            };
        }

        private static bool IsBefore(Vector3 a, Vector3 b)
        {
            if (a.x != b.x)
            {
                return a.x < b.x;
            }

            return a.y != b.y ? a.y < b.y : a.z < b.z;
        }

        private static int OutIndex(PolygonVertex vertex)
        {
            if (!OutIndexById.TryGetValue(vertex.Id, out var index))
            {
                index = OutVertices.Count;
                OutVertices.Add(vertex.Position);
                OutNormals.Add(vertex.Normal);
                OutIndexById[vertex.Id] = index;
            }

            return index;
        }

        /// <summary>Closes each outline the plane cut, as a fan from its centre.</summary>
        private static void CapPlane(SliceableMesh source, List<CutSegment> segments, Vector3 outward)
        {
            if (segments.Count < 3)
            {
                return;
            }

            // Group the cut segments into outlines by the points they share.
            WeldNodes.Clear();
            UnionParents.Clear();
            Outlines.Clear();
            foreach (var segment in segments)
            {
                Union(WeldNode(segment.A), WeldNode(segment.B));
            }

            foreach (var segment in segments)
            {
                var root = Find(WeldNode(segment.A));
                if (!Outlines.TryGetValue(root, out var outline))
                {
                    outline = new List<CutSegment>();
                    Outlines[root] = outline;
                }

                outline.Add(segment);
            }

            // Skin outlines first, so a part wrapped around the body (like an eggplant's cap) can be left open
            // instead of covering the flesh.
            SkinFaces.Clear();
            foreach (var outline in Outlines.Values)
            {
                if (outline.Count >= 3 && IsSkin(outline))
                {
                    var center = Center(outline);
                    var radius = 0f;
                    foreach (var segment in outline)
                    {
                        radius += Vector3.Distance(segment.A, center);
                    }

                    SkinFaces.Add((center, radius / outline.Count));
                }
            }

            foreach (var outline in Outlines.Values)
            {
                if (outline.Count < 3)
                {
                    continue;
                }

                var center = Center(outline);
                var isSkin = IsSkin(outline);
                if (!isSkin && WrapsSkin(center))
                {
                    continue;
                }

                foreach (var segment in outline)
                {
                    if (!isSkin)
                    {
                        AddCapTriangle(center, segment.A, segment.B, segment.Submesh, outward);
                        continue;
                    }

                    // The skin (and anything on it, like stripes) shows as a thin rim around the flesh.
                    var innerA = Vector3.Lerp(segment.A, center, RimFraction);
                    var innerB = Vector3.Lerp(segment.B, center, RimFraction);
                    AddCapTriangle(segment.A, segment.B, innerB, segment.Submesh, outward);
                    AddCapTriangle(segment.A, innerB, innerA, segment.Submesh, outward);
                    AddCapTriangle(center, innerA, innerB, source.FleshSubmesh, outward);
                }
            }
        }

        private static bool IsSkin(List<CutSegment> outline)
        {
            foreach (var segment in outline)
            {
                if (segment.Submesh == 0)
                {
                    return true;
                }
            }

            return false;
        }

        private static Vector3 Center(List<CutSegment> outline)
        {
            var center = Vector3.zero;
            foreach (var segment in outline)
            {
                center += segment.A + segment.B;
            }

            return center / (outline.Count * 2);
        }

        private static bool WrapsSkin(Vector3 center)
        {
            foreach (var (skinCenter, radius) in SkinFaces)
            {
                if (Vector3.Distance(center, skinCenter) < radius * 0.5f)
                {
                    return true;
                }
            }

            return false;
        }

        private static void AddCapTriangle(Vector3 a, Vector3 b, Vector3 c, int submesh, Vector3 outward)
        {
            var normal = Vector3.Cross(b - a, c - a);
            if (normal.sqrMagnitude < 1e-14f)
            {
                return;
            }

            if (Vector3.Dot(normal, outward) < 0f)
            {
                (b, c) = (c, b);
            }

            AddCapVertex(a, submesh, outward);
            AddCapVertex(b, submesh, outward);
            AddCapVertex(c, submesh, outward);
        }

        private static void AddCapVertex(Vector3 position, int submesh, Vector3 normal)
        {
            OutTriangles[submesh].Add(OutVertices.Count);
            OutVertices.Add(position);
            OutNormals.Add(normal);
        }

        private static int WeldNode(Vector3 point)
        {
            var key = ((long)Mathf.RoundToInt(point.y * WeldPrecision) << 32) ^ (uint)Mathf.RoundToInt(point.z * WeldPrecision);
            if (!WeldNodes.TryGetValue(key, out var node))
            {
                node = UnionParents.Count;
                UnionParents.Add(node);
                WeldNodes[key] = node;
            }

            return node;
        }

        private static int Find(int node)
        {
            while (UnionParents[node] != node)
            {
                UnionParents[node] = UnionParents[UnionParents[node]];
                node = UnionParents[node];
            }

            return node;
        }

        private static void Union(int a, int b)
        {
            var rootA = Find(a);
            var rootB = Find(b);
            if (rootA != rootB)
            {
                UnionParents[rootB] = rootA;
            }
        }
    }
}
