using UnityEngine;

namespace ImCooked.MiniGames
{
    /// <summary>Circles a fly around its starting point: the "bad tomato" tell.</summary>
    public class BuzzingFly : MonoBehaviour
    {
        [SerializeField] private float _radius = 0.32f;
        [SerializeField] private float _speed = 6f;

        private Vector3 _center;
        private float _phase;

        private void Awake()
        {
            _center = transform.localPosition;
            _phase = Random.value * 10f;
        }

        private void Update()
        {
            _phase += Time.deltaTime * _speed;
            transform.localPosition = _center + new Vector3(
                Mathf.Cos(_phase) * _radius,
                Mathf.Sin(_phase * 2.7f) * 0.08f,
                Mathf.Sin(_phase) * _radius);
        }
    }
}
