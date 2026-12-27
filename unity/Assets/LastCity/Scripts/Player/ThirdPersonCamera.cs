using UnityEngine;

namespace LastCity
{
    /// <summary>
    /// Камера от третьего лица: вращается мышью или пальцем, следит за игроком
    /// и не проваливается в стены.
    /// </summary>
    public class ThirdPersonCamera : MonoBehaviour
    {
        public Transform Target;
        public float Distance = GameConfig.CameraDistance;
        public float MinDistance = GameConfig.CameraMinDistance;
        public float MaxDistance = GameConfig.CameraMaxDistance;

        private float _yaw;
        private float _pitch = 14f;
        private float _currentDistance;
        private Vector3 _smoothedPosition;

        public float Yaw => _yaw;

        private void Awake()
        {
            _currentDistance = Distance;
            _smoothedPosition = transform.position;
        }

        /// <summary>Поворачивает камеру. delta — смещение мыши/пальца в пикселях.</summary>
        public void ApplyLook(Vector2 delta)
        {
            if (delta.sqrMagnitude < 0.000001f) return;
            _yaw += delta.x * GameConfig.CameraSensitivity;
            _pitch -= delta.y * GameConfig.CameraSensitivity;
            _pitch = Mathf.Clamp(_pitch, GameConfig.CameraMinPitch, GameConfig.CameraMaxPitch);
        }

        /// <summary>Изменяет расстояние до игрока (колесо мыши, экранные кнопки).</summary>
        public void ApplyZoom(float amount)
        {
            Distance = Mathf.Clamp(Distance + amount, MinDistance, MaxDistance);
        }

        /// <summary>Переключает объект слежения (игрок или машина).</summary>
        public void SetTarget(Transform target)
        {
            Target = target;
        }

        private void LateUpdate()
        {
            if (Target == null) return;

            Quaternion rotation = Quaternion.Euler(_pitch, _yaw, 0f);
            Vector3 focus = Target.position + Vector3.up * GameConfig.CameraHeight;
            Vector3 direction = rotation * Vector3.back;

            // Не даём камере уйти в стену.
            float desiredDistance = Distance;
            if (Physics.SphereCast(focus, 0.32f, direction, out RaycastHit hit, Distance, ~0, QueryTriggerInteraction.Ignore))
            {
                desiredDistance = Mathf.Max(MinDistance * 0.5f, hit.distance - 0.25f);
            }

            _currentDistance = Mathf.Lerp(_currentDistance, desiredDistance, Time.deltaTime * 8f);
            Vector3 desiredPosition = focus + direction * _currentDistance;

            _smoothedPosition = Vector3.Lerp(_smoothedPosition, desiredPosition, 1f - Mathf.Exp(-18f * Time.deltaTime));
            transform.position = _smoothedPosition;
            transform.rotation = rotation;
        }
    }
}
