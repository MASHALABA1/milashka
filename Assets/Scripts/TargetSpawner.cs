using System.Collections.Generic;
using UnityEngine;

namespace SimulationCourse
{
    /// <summary>
    /// Самостоятельно создаёт летающие мишени в зоне перед пушкой. Каждая мишень получает
    /// случайные массу и радиус, горизонтальную начальную скорость и улетает без гравитации.
    /// </summary>
    public class TargetSpawner : MonoBehaviour
    {
        [Header("Шаблон и зона появления")]
        [SerializeField] private GameObject _targetPrefab;
        [SerializeField] private Vector3 _spawnHalfExtents = new Vector3(16f, 1.2f, 3f);

        [Header("Темп появления")]
        [SerializeField, Min(1)] private int _maxAlive = 4;
        [SerializeField, Min(1)] private int _initialCount = 2;
        [SerializeField, Min(0.05f)] private float _spawnInterval = 1.5f;

        [Header("Случайные параметры мишени")]
        [SerializeField, Min(0.001f)] private float _massMin = 1f;
        [SerializeField, Min(0.001f)] private float _massMax = 5f;
        [SerializeField, Min(0.001f)] private float _radiusMin = 0.4f;
        [SerializeField, Min(0.001f)] private float _radiusMax = 1f;
        [SerializeField, Min(0f)] private float _speedMin = 2f;
        [SerializeField, Min(0f)] private float _speedMax = 5f;
        [SerializeField, Min(0.1f)] private float _lifetimeMin = 7f;
        [SerializeField, Min(0.1f)] private float _lifetimeMax = 11f;

        private readonly List<FlyingTarget> _alive = new List<FlyingTarget>();
        private float _timer;

        public int AliveCount
        {
            get
            {
                Prune();
                return _alive.Count;
            }
        }

        public int MaxAlive => _maxAlive;

        private void Start()
        {
            int initial = Mathf.Clamp(_initialCount, 1, _maxAlive);
            for (int i = 0; i < initial; i++) SpawnOne();
            _timer = _spawnInterval;
        }

        private void Update()
        {
            _timer -= Time.deltaTime;
            if (_timer > 0f) return;

            _timer = _spawnInterval;
            Prune();
            if (_alive.Count < _maxAlive) SpawnOne();
        }

        private void Prune()
        {
            for (int i = _alive.Count - 1; i >= 0; i--)
            {
                if (_alive[i] == null) _alive.RemoveAt(i);
            }
        }

        private void SpawnOne()
        {
            if (_targetPrefab == null) return;

            Vector3 half = new Vector3(
                Mathf.Abs(_spawnHalfExtents.x),
                Mathf.Abs(_spawnHalfExtents.y),
                Mathf.Abs(_spawnHalfExtents.z));

            Vector3 local = new Vector3(
                Random.Range(-half.x, half.x),
                Random.Range(-half.y, half.y),
                Random.Range(-half.z, half.z));
            Vector3 position = transform.position + transform.rotation * local;

            float mass = Random.Range(Mathf.Min(_massMin, _massMax), Mathf.Max(_massMin, _massMax));
            float radius = Random.Range(Mathf.Min(_radiusMin, _radiusMax), Mathf.Max(_radiusMin, _radiusMax));
            float speed = Random.Range(Mathf.Min(_speedMin, _speedMax), Mathf.Max(_speedMin, _speedMax));
            float lifetime = Random.Range(Mathf.Min(_lifetimeMin, _lifetimeMax), Mathf.Max(_lifetimeMin, _lifetimeMax));

            float angle = Random.Range(0f, 360f) * Mathf.Deg2Rad;
            Vector3 velocity = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * speed;

            FlyingTarget target = Instantiate(_targetPrefab, position, Quaternion.identity, transform)
                .GetComponent<FlyingTarget>();
            if (target == null) return;
            target.Initialize(mass, radius, velocity, lifetime);
            _alive.Add(target);
        }
    }
}
