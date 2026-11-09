using System;
using UnityEngine;

namespace ImCooked.Core
{
    /// <summary>A fixed camera pose for one step.</summary>
    [Serializable]
    public struct CameraView
    {
        [SerializeField] private Vector3 _position;
        [SerializeField] private Vector3 _eulerAngles;
        [SerializeField, Range(10f, 100f)] private float _fieldOfView;

        public CameraView(Vector3 position, Vector3 eulerAngles, float fieldOfView)
        {
            _position = position;
            _eulerAngles = eulerAngles;
            _fieldOfView = fieldOfView;
        }

        public Vector3 Position => _position;
        public Vector3 EulerAngles => _eulerAngles;
        public float FieldOfView => _fieldOfView;

        public void ApplyTo(Camera camera)
        {
            camera.transform.SetPositionAndRotation(_position, Quaternion.Euler(_eulerAngles));
            camera.fieldOfView = _fieldOfView > 1f ? _fieldOfView : 60f;
        }
    }
}
