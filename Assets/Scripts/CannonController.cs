using UnityEngine;
using UnityEngine.InputSystem;

namespace SimulationCourse
{
    /// <summary>
    /// Пушка: движение по земле (W/A/S/D), поворот вокруг оси Y (Q/E), выстрел (Space).
    /// На каждый выстрел масса и радиус ядра выбираются случайно; превью и ядро получают
    /// одну и ту же пару значений.
    /// </summary>
    public class CannonController : MonoBehaviour
    {
        [Header("Ссылки")]
        [SerializeField] private Transform _muzzle;
        [SerializeField] private TrajectoryRenderer _trajectory;
        [SerializeField] private GameObject _projectilePrefab;

        [Header("Движение")]
        [SerializeField, Min(0f)] private float _moveSpeed = 6f;
        [SerializeField, Min(0f)] private float _turnSpeed = 90f;

        [Header("Выстрел")]
        [SerializeField, Min(0f)] private float _muzzleSpeed = 35f;
        [SerializeField, Min(0.001f)] private float _massMin = 2f;
        [SerializeField, Min(0.001f)] private float _massMax = 6f;
        [SerializeField, Min(0.001f)] private float _radiusMin = 0.1f;
        [SerializeField, Min(0.001f)] private float _radiusMax = 0.2f;

        [Header("Параметры следующего снаряда")]
        [SerializeField] private float _nextMass = 3f;
        [SerializeField] private float _nextRadius = 0.15f;

        private GUIStyle _hudStyle;

        public float NextMass => _nextMass;
        public float NextRadius => _nextRadius;

        private void Awake()
        {
            PickNextProjectile();
        }

        private void Update()
        {
            HandleMovement();
            HandleAim();

            if (_muzzle == null || _trajectory == null) return;

            Vector3 launchVelocity = _muzzle.forward * _muzzleSpeed;
            _trajectory.Draw(_muzzle.position, launchVelocity, _nextMass, _nextRadius);

            if (WasPressedThisFrame(KeyCode.Space, Key.Space))
            {
                Fire(launchVelocity);
                PickNextProjectile();
                // Линия сразу перестраивается под параметры следующего ядра
                _trajectory.Draw(_muzzle.position, _muzzle.forward * _muzzleSpeed, _nextMass, _nextRadius);
            }
        }

        private void HandleMovement()
        {
            Vector2 input = Vector2.zero;
            if (IsPressed(KeyCode.W, Key.W)) input.y += 1f;
            if (IsPressed(KeyCode.S, Key.S)) input.y -= 1f;
            if (IsPressed(KeyCode.D, Key.D)) input.x += 1f;
            if (IsPressed(KeyCode.A, Key.A)) input.x -= 1f;

            if (input.sqrMagnitude > 0f)
            {
                if (input.sqrMagnitude > 1f) input.Normalize();
                // Движение по земле вдоль мировых осей X и Z
                Vector3 delta = new Vector3(input.x, 0f, input.y) * (_moveSpeed * Time.deltaTime);
                transform.position += delta;
            }
        }

        private void HandleAim()
        {
            float turn = 0f;
            if (IsPressed(KeyCode.Q, Key.Q)) turn -= 1f;
            if (IsPressed(KeyCode.E, Key.E)) turn += 1f;

            if (turn != 0f)
            {
                transform.Rotate(0f, turn * _turnSpeed * Time.deltaTime, 0f, Space.World);
            }
        }

        /// <summary>
        /// Основной путь — новый Input System. Если клавиатура ему недоступна
        /// (или backend выключен), используется старый Input Manager.
        /// В проекте включены оба варианта (Active Input Handling = Both).
        /// </summary>
        private static bool IsPressed(KeyCode legacyKey, Key newKey)
        {
#if ENABLE_INPUT_SYSTEM
            Keyboard keyboard = Keyboard.current;
            if (keyboard != null && keyboard[newKey].isPressed) return true;
#endif
#if ENABLE_LEGACY_INPUT_MANAGER
            return Input.GetKey(legacyKey);
#else
            return false;
#endif
        }

        private static bool WasPressedThisFrame(KeyCode legacyKey, Key newKey)
        {
#if ENABLE_INPUT_SYSTEM
            Keyboard keyboard = Keyboard.current;
            if (keyboard != null && keyboard[newKey].wasPressedThisFrame) return true;
#endif
#if ENABLE_LEGACY_INPUT_MANAGER
            return Input.GetKeyDown(legacyKey);
#else
            return false;
#endif
        }

        private void Fire(Vector3 initialVelocity)
        {
            if (_projectilePrefab == null) return;

            GameObject shell = Instantiate(_projectilePrefab, _muzzle.position, Quaternion.identity);
            QuadraticDrag drag = shell.GetComponent<QuadraticDrag>();
            if (drag != null)
            {
                drag.SetPhysicalParams(_nextMass, _nextRadius, _trajectory.DragCoefficient,
                    _trajectory.AirDensity, _trajectory.Wind, initialVelocity);
            }
        }

        private void PickNextProjectile()
        {
            float mMin = Mathf.Min(_massMin, _massMax);
            float mMax = Mathf.Max(_massMin, _massMax);
            float rMin = Mathf.Min(_radiusMin, _radiusMax);
            float rMax = Mathf.Max(_radiusMin, _radiusMax);

            _nextMass = Random.Range(Mathf.Max(0.001f, mMin), Mathf.Max(0.001f, mMax));
            _nextRadius = Random.Range(Mathf.Max(0.001f, rMin), Mathf.Max(0.001f, rMax));
        }

        private void OnGUI()
        {
            if (_hudStyle == null)
            {
                _hudStyle = new GUIStyle(GUI.skin.label)
                {
                    fontSize = 18,
                    fontStyle = FontStyle.Bold
                };
                _hudStyle.normal.textColor = Color.white;
            }

            bool keyboardMissing = Keyboard.current == null;
            bool noFocus = !Application.isFocused;
            float height = (keyboardMissing || noFocus) ? 94f : 68f;

            GUI.Box(new Rect(10f, 10f, 500f, height), GUIContent.none);
            GUI.Label(new Rect(20f, 16f, 480f, 24f),
                string.Format("Next projectile: m = {0:0.00} kg, r = {1:0.00} m", _nextMass, _nextRadius), _hudStyle);
            GUI.Label(new Rect(20f, 42f, 480f, 24f),
                "W/A/S/D - move, Q/E - turn, Space - fire", _hudStyle);

            if (keyboardMissing || noFocus)
            {
                string hint = keyboardMissing
                    ? "Keyboard not detected by Input System - using legacy input"
                    : "Click the Game view to focus input";
                GUI.Label(new Rect(20f, 68f, 480f, 24f), hint, _hudStyle);
            }
        }
    }
}
