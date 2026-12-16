using UnityEngine;

namespace SimulationCourse
{
    /// <summary>Летающая мишень: получает случайные массу, радиус и скорость и сама исчезает через время жизни.</summary>
    [RequireComponent(typeof(Rigidbody))]
    public sealed class FlyingTarget : MonoBehaviour
    {
        [SerializeField, Min(0.1f)] private float _lifetime = 10f;

        private Rigidbody _rb;

        public float Mass { get; private set; }
        public float Radius { get; private set; }

        private void Awake()
        {
            _rb = GetComponent<Rigidbody>();
        }

        private void Start()
        {
            Destroy(gameObject, _lifetime);
        }

        public void Initialize(float mass, float radius, Vector3 initialVelocity, float lifetime)
        {
            Mass = Mathf.Max(0.001f, mass);
            Radius = Mathf.Max(0.001f, radius);
            _lifetime = Mathf.Max(0.1f, lifetime);

            // Диаметр сферы-примитива равен 1, поэтому масштаб 2r даёт коллайдеру радиус r
            transform.localScale = Vector3.one * (2f * Radius);

            if (_rb == null) _rb = GetComponent<Rigidbody>();
            _rb.mass = Mass;
            _rb.useGravity = false;
            _rb.linearDamping = 0f;
            _rb.angularDamping = 0f;
            _rb.linearVelocity = initialVelocity;
            _rb.angularVelocity = Random.insideUnitSphere * 1.5f;
        }
    }
}
