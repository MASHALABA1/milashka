using UnityEngine;

namespace SimulationCourse
{
    /// <summary>
    /// Превью траектории: тот же шаг (fixedDeltaTime) и та же формула сопротивления, что у
    /// <see cref="QuadraticDrag"/>, поэтому линия совпадает с реальным полётом.
    /// </summary>
    [RequireComponent(typeof(LineRenderer))]
    public sealed class TrajectoryRenderer : MonoBehaviour
    {
        [Header("Отрисовка")]
        [SerializeField, Min(2)] private int _pointsCount = 400;
        [SerializeField, Min(0.001f)] private float _widthLine = 0.05f;

        [Header("Физика воздуха")]
        [SerializeField] private float _dragCoefficient = 0.47f; // сфера
        [SerializeField] private float _airDensity = 1.225f;     // кг/м^3
        [SerializeField] private Vector3 _wind = Vector3.zero;   // м/с

        [Header("Столкновения")]
        // Все слои, кроме слоя Projectile (6): старые ядра не должны обрезать превью.
        [SerializeField] private LayerMask _obstacleMask = ~(1 << 6);

        private LineRenderer _line;
        private Vector3[] _points;

        public float DragCoefficient => _dragCoefficient;
        public float AirDensity => _airDensity;
        public Vector3 Wind => _wind;

        private void Awake()
        {
            _line = GetComponent<LineRenderer>();
            _line.useWorldSpace = true;
            _line.startWidth = _widthLine;
            _line.endWidth = _widthLine;
            // Не подменяем материал, назначенный в сцене; создаём запасной только если его нет.
            if (_line.sharedMaterial == null)
                _line.sharedMaterial = new Material(Shader.Find("Sprites/Default"));
            _line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            _line.receiveShadows = false;
            _points = new Vector3[_pointsCount];
        }

        /// <summary>Рисует траекторию до первого столкновения и возвращает последнюю точку линии.</summary>
        public Vector3 Draw(Vector3 startPosition, Vector3 startVelocity, float mass, float radius)
        {
            float dt = Time.fixedDeltaTime;
            float area = Mathf.PI * radius * radius;
            Vector3 p = startPosition;
            Vector3 v = startVelocity;
            int count = 0;

            while (count < _pointsCount)
            {
                _points[count++] = p;

                Vector3 vRel = v - _wind;
                float speed = vRel.magnitude;
                Vector3 drag = speed > 1e-6f
                    ? (-0.5f * _airDensity * _dragCoefficient * area * speed) * vRel
                    : Vector3.zero;

                v += (Physics.gravity + drag / mass) * dt;
                Vector3 step = v * dt;

                // Триггеры не мешают полёту, поэтому их игнорируем
                if (step.sqrMagnitude > 1e-12f &&
                    Physics.SphereCast(p, radius, step.normalized, out RaycastHit hit, step.magnitude,
                        _obstacleMask, QueryTriggerInteraction.Ignore))
                {
                    if (count == _pointsCount) count--; // место под точку касания
                    _points[count++] = p + step.normalized * hit.distance;
                    break;
                }

                p += step;
            }

            _line.positionCount = count;
            _line.SetPositions(_points);
            return _points[count - 1];
        }
    }
}
