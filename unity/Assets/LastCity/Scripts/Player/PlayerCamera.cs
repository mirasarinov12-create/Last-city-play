using UnityEngine;

namespace LastCity
{
    /// <summary>Режим камеры игрока.</summary>
    public enum CameraMode
    {
        /// <summary>Камера сзади, игрок виден целиком.</summary>
        ThirdPerson,

        /// <summary>Камера от первого лица — видно только мир и руки.</summary>
        FirstPerson
    }

    /// <summary>
    /// Камера игрока. Умеет два режима: от третьего лица (как раньше) и от первого.
    /// Режим переключается клавишей V, кнопкой в меню и экранной кнопкой на телефоне.
    /// </summary>
    public class PlayerCamera : MonoBehaviour
    {
        public Transform Target;
        public float Distance = GameConfig.CameraDistance;
        public float MinDistance = GameConfig.CameraMinDistance;
        public float MaxDistance = GameConfig.CameraMaxDistance;

        /// <summary>Текущий режим камеры.</summary>
        public CameraMode Mode { get; private set; } = CameraMode.ThirdPerson;

        /// <summary>Истина, если камера от первого лица.</summary>
        public bool IsFirstPerson => Mode == CameraMode.FirstPerson;

        /// <summary>Азимут камеры в градусах — им поворачивается и тело игрока.</summary>
        public float Yaw => _yaw;

        /// <summary>Разрешён ли свободный обзор мышью (выключается, когда открыто окно меню).</summary>
        public bool FreeLookAllowed { get; set; } = true;

        private Camera _camera;
        private PlayerAvatar _avatar;
        private VehicleController _vehicle;
        private float _yaw;
        private float _pitch = 14f;
        private float _currentDistance;
        private Vector3 _smoothedPosition;
        private float _lastVehicleYaw;
        private bool _headHidden;

        private void Awake()
        {
            _camera = GetComponent<Camera>();
            _currentDistance = Distance;
            _smoothedPosition = transform.position;
            ApplyMode();
        }

        /// <summary>Привязывает аватар: в режиме от первого лица голова прячется.</summary>
        public void SetAvatar(PlayerAvatar avatar)
        {
            _avatar = avatar;
            ApplyMode();
        }

        /// <summary>Камера едет вместе с машиной игрока (или слезает с неё).</summary>
        public void SetVehicle(VehicleController vehicle)
        {
            _vehicle = vehicle;
            if (vehicle != null) _lastVehicleYaw = vehicle.transform.eulerAngles.y;
            ApplyMode();
        }

        /// <summary>Переключает вид: от третьего лица к первому и обратно.</summary>
        public void ToggleMode()
        {
            SetMode(Mode == CameraMode.ThirdPerson ? CameraMode.FirstPerson : CameraMode.ThirdPerson);
            GameEvents.RaiseMessage(Mode == CameraMode.FirstPerson
                ? "Вид от первого лица."
                : "Вид от третьего лица.");
        }

        /// <summary>Задаёт режим камеры.</summary>
        public void SetMode(CameraMode mode)
        {
            if (Mode == mode) return;
            Mode = mode;
            ApplyMode();
        }

        private void ApplyMode()
        {
            bool firstPerson = Mode == CameraMode.FirstPerson;

            if (_camera != null)
            {
                _camera.fieldOfView = firstPerson ? GameConfig.CameraFirstPersonFov : GameConfig.CameraThirdPersonFov;
                _camera.nearClipPlane = firstPerson ? 0.06f : 0.15f;
            }

            if (_avatar != null)
            {
                // Голова прячется только когда игрок пешком: в машине видно салон.
                bool hideHead = firstPerson && _vehicle == null;
                if (hideHead != _headHidden)
                {
                    _avatar.SetHeadVisible(!hideHead);
                    _headHidden = hideHead;
                }
            }
        }

        /// <summary>Поворачивает камеру. delta — смещение мыши/пальца в пикселях.</summary>
        public void ApplyLook(Vector2 delta)
        {
            if (delta.sqrMagnitude < 0.000001f) return;

            _yaw += delta.x * GameConfig.CameraSensitivity;
            _pitch -= delta.y * GameConfig.CameraSensitivity;

            if (Mode == CameraMode.FirstPerson)
            {
                _pitch = Mathf.Clamp(_pitch, GameConfig.CameraFirstPersonMinPitch, GameConfig.CameraFirstPersonMaxPitch);
            }
            else
            {
                _pitch = Mathf.Clamp(_pitch, GameConfig.CameraMinPitch, GameConfig.CameraMaxPitch);
            }
        }

        /// <summary>Изменяет расстояние до игрока (колесо мыши) или угол обзора в первом лице.</summary>
        public void ApplyZoom(float amount)
        {
            if (Mode == CameraMode.FirstPerson)
            {
                if (_camera == null) return;
                _camera.fieldOfView = Mathf.Clamp(
                    _camera.fieldOfView + amount * 0.6f,
                    GameConfig.CameraFirstPersonFov - 14f,
                    GameConfig.CameraFirstPersonFov + 14f);
                return;
            }

            Distance = Mathf.Clamp(Distance + amount, MinDistance, MaxDistance);
        }

        /// <summary>Переключает объект слежения (игрок или машина).</summary>
        public void SetTarget(Transform target)
        {
            Target = target;
        }

        private void LateUpdate()
        {
            InputService.SetFreeLook(IsFirstPerson && FreeLookAllowed);

            if (Target == null) return;

            if (Mode == CameraMode.FirstPerson)
            {
                // В первом лице камера в машине поворачивается вместе с машиной.
                if (_vehicle != null) FollowVehicleHeading();
                UpdateFirstPerson();
            }
            else
            {
                UpdateThirdPerson();
            }
        }

        /// <summary>Камера в машине поворачивается вместе с машиной, но сохраняет свой угол обзора.</summary>
        private void FollowVehicleHeading()
        {
            float vehicleYaw = _vehicle.transform.eulerAngles.y;
            _yaw += Mathf.DeltaAngle(_lastVehicleYaw, vehicleYaw);
            _lastVehicleYaw = vehicleYaw;
        }

        private void UpdateFirstPerson()
        {
            Quaternion rotation = Quaternion.Euler(_pitch, _yaw, 0f);

            Vector3 position;
            if (_vehicle != null)
            {
                // Место водителя внутри салона.
                position = _vehicle.transform.TransformPoint(_vehicle.DriverSeatOffset);
            }
            else
            {
                position = Target.position + Vector3.up * GameConfig.CameraFirstPersonHeight;
            }

            transform.position = position;
            transform.rotation = rotation;
            _smoothedPosition = position;
        }

        private void UpdateThirdPerson()
        {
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
