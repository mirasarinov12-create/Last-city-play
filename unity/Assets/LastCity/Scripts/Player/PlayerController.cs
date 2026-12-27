using UnityEngine;

namespace LastCity
{
    /// <summary>
    /// Передвижение игрока пешком: ходьба, бег, прыжок.
    /// Направление задаётся относительно камеры — так привычнее играть от третьего лица.
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    public class PlayerController : MonoBehaviour
    {
        public bool InputEnabled = true;

        /// <summary>Текущая скорость (м/с) — для анимации и эффектов.</summary>
        public float CurrentSpeed { get; private set; }

        public bool IsGrounded { get; private set; }

        private CharacterController _controller;
        private Vector3 _velocity;
        private float _verticalVelocity;
        private PlayerCamera _camera;

        private void Awake()
        {
            _controller = GetComponent<CharacterController>();
            _controller.height = GameConfig.PlayerHeight;
            _controller.radius = GameConfig.PlayerRadius;
            _controller.center = new Vector3(0f, GameConfig.PlayerHeight * 0.5f, 0f);
            _controller.stepOffset = 0.4f;
            _controller.slopeLimit = 50f;
        }

        public void SetCamera(PlayerCamera camera)
        {
            _camera = camera;
        }

        /// <summary>Переносит игрока в точку (после загрузки или смерти).</summary>
        public void Teleport(Vector3 position, float yawDegrees = 0f)
        {
            bool wasEnabled = _controller.enabled;
            _controller.enabled = false;
            transform.SetPositionAndRotation(position, Quaternion.Euler(0f, yawDegrees, 0f));
            _controller.enabled = wasEnabled;
            _velocity = Vector3.zero;
            _verticalVelocity = 0f;
        }

        private void Update()
        {
            float dt = Time.deltaTime;

            Vector2 move = InputEnabled ? InputService.Move : Vector2.zero;
            bool run = InputEnabled && InputService.Run;

            Vector3 forward = Vector3.forward;
            Vector3 right = Vector3.right;
            if (_camera != null)
            {
                Vector3 cameraForward = _camera.transform.forward;
                forward = Vector3.ProjectOnPlane(cameraForward, Vector3.up).normalized;
                right = Vector3.ProjectOnPlane(_camera.transform.right, Vector3.up).normalized;
                if (forward.sqrMagnitude < 0.001f) forward = Vector3.forward;
            }

            Vector3 desired = (forward * move.y + right * move.x);
            if (desired.sqrMagnitude > 1f) desired.Normalize();

            float targetSpeed = desired.magnitude * (run ? GameConfig.PlayerRunSpeed : GameConfig.PlayerWalkSpeed);
            Vector3 targetVelocity = desired * targetSpeed;

            float accel = targetSpeed > CurrentSpeed ? GameConfig.PlayerAcceleration : GameConfig.PlayerAcceleration * 1.6f;
            _velocity = Vector3.MoveTowards(_velocity, targetVelocity, accel * dt);

            IsGrounded = _controller.isGrounded;

            if (IsGrounded && _verticalVelocity < 0f) _verticalVelocity = -2f;

            if (InputEnabled && InputService.Jump && IsGrounded)
            {
                _verticalVelocity = Mathf.Sqrt(-2f * GameConfig.Gravity * GameConfig.PlayerJumpHeight);
            }

            _verticalVelocity += GameConfig.Gravity * dt;

            Vector3 motion = _velocity * dt + Vector3.up * (_verticalVelocity * dt);
            _controller.Move(motion);

            CurrentSpeed = _velocity.magnitude;

            // В первом лице тело всегда смотрит туда же, куда камера.
            if (_camera != null && _camera.IsFirstPerson)
            {
                Quaternion look = Quaternion.Euler(0f, _camera.Yaw, 0f);
                transform.rotation = Quaternion.Slerp(transform.rotation, look, 1f - Mathf.Exp(-16f * dt));
            }
            else if (_velocity.sqrMagnitude > 0.4f)
            {
                // Разворачиваем модель в сторону движения.
                Quaternion target = Quaternion.LookRotation(_velocity.normalized, Vector3.up);
                transform.rotation = Quaternion.Slerp(transform.rotation, target, 1f - Mathf.Exp(-14f * dt));
            }
        }
    }
}
