using UnityEngine;

namespace SimulationCourse
{
    /// <summary>Квадратичное сопротивление воздуха для снаряда: Fd = -½·ρ·Cd·A·|v|·v.</summary>
    [RequireComponent(typeof(Rigidbody))]
    public sealed class QuadraticDrag : MonoBehaviour
    {
        [SerializeField, Min(0f)] private float _lifetime = 20f;

        private float _mass = 1f;
        private float _radius = 0.1f;
        private float _dragCoefficient = 0.47f;
        private float _airDensity = 1.225f;
        private Vector3 _wind = Vector3.zero;
        private Rigidbody _rb;
        private float _area;

        public float Mass => _mass;
        public float Radius => _radius;

        private void Awake()
        {
            _rb = GetComponent<Rigidbody>();
            Destroy(gameObject, _lifetime);
        }

        private void FixedUpdate()
        {
            Vector3 vRel = _rb.linearVelocity - _wind;
            float speed = vRel.magnitude;
            if (speed < 1e-6f) return;

            Vector3 drag = -0.5f * _airDensity * _dragCoefficient * _area * speed * vRel;
            _rb.AddForce(drag, ForceMode.Force);
        }

        public void SetPhysicalParams(float m, float r, float cd, float rho, Vector3 wind, Vector3 initialVelocity)
        {
            _mass = Mathf.Max(0.001f, m);
            _radius = Mathf.Max(0.001f, r);
            _dragCoefficient = Mathf.Max(0f, cd);
            _airDensity = Mathf.Max(0f, rho);
            _wind = wind;

            // Диаметр сферы-примитива равен 1, поэтому масштаб 2r даёт коллайдеру радиус r
            transform.localScale = Vector3.one * (2f * _radius);
            _rb.mass = _mass;
            _rb.linearDamping = 0f;
            _rb.useGravity = true;
            // Быстрое ядро иначе может пролететь сквозь тонкий коллайдер между двумя шагами
            _rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            _rb.linearVelocity = initialVelocity;
            _area = Mathf.PI * _radius * _radius;
        }
    }
}
