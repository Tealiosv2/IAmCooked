using UnityEngine;

namespace ImCooked.Core
{
    /// <summary>Measures models from their meshes, which works before they have rendered and for inactive objects.</summary>
    public static class BoundsUtility
    {
        /// <summary>Bounds of every mesh under <paramref name="target"/>, in <paramref name="space"/>'s local space.</summary>
        public static Bounds MeshBounds(Transform target, Transform space)
        {
            var bounds = new Bounds();
            var isEmpty = true;
            foreach (var filter in target.GetComponentsInChildren<MeshFilter>(true))
            {
                if (filter.sharedMesh == null)
                {
                    continue;
                }

                var meshBounds = filter.sharedMesh.bounds;
                var toSpace = space.worldToLocalMatrix * filter.transform.localToWorldMatrix;
                for (var i = 0; i < 8; i++)
                {
                    var corner = meshBounds.center + Vector3.Scale(meshBounds.extents,
                        new Vector3((i & 1) == 0 ? -1f : 1f, (i & 2) == 0 ? -1f : 1f, (i & 4) == 0 ? -1f : 1f));
                    var point = toSpace.MultiplyPoint3x4(corner);
                    if (isEmpty)
                    {
                        bounds = new Bounds(point, Vector3.zero);
                        isEmpty = false;
                    }
                    else
                    {
                        bounds.Encapsulate(point);
                    }
                }
            }

            return bounds;
        }
    }
}
