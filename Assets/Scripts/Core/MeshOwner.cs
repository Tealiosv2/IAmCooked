using UnityEngine;

namespace ImCooked.Core
{
    /// <summary>Destroys a mesh made at runtime along with the object showing it.</summary>
    public class MeshOwner : MonoBehaviour
    {
        public Mesh Mesh { get; set; }

        private void OnDestroy()
        {
            if (Mesh != null)
            {
                Destroy(Mesh);
            }
        }
    }
}
