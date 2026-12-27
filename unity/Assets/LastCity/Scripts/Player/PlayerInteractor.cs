using System.Collections.Generic;
using UnityEngine;

namespace LastCity
{
    /// <summary>
    /// Ищет рядом с игроком то, с чем можно взаимодействовать, и выполняет действие по «E».
    /// Также отвечает за посадку и высадку из машины.
    /// </summary>
    public class PlayerInteractor : MonoBehaviour
    {
        /// <summary>Текущая машина игрока (null — игрок пешком).</summary>
        public VehicleController CurrentVehicle { get; private set; }

        /// <summary>Объект, с которым игрок может взаимодействовать прямо сейчас.</summary>
        public Interactable Current { get; private set; }

        /// <summary>Текст подсказки для интерфейса.</summary>
        public string Prompt { get; private set; } = string.Empty;

        /// <summary>Что показывать в HUD: объект для камеры.</summary>
        public Transform CameraTarget => CurrentVehicle != null ? CurrentVehicle.transform : _playerTransform;

        private readonly List<Interactable> _interactables = new List<Interactable>();
        private float _refreshTimer;
        private PlayerController _player;
        private Transform _playerTransform;
        private ThirdPersonCamera _camera;
        private PlayerAvatar _avatar;

        public void Initialize(PlayerController player, ThirdPersonCamera camera, PlayerAvatar avatar)
        {
            _player = player;
            _playerTransform = player != null ? player.transform : null;
            _camera = camera;
            _avatar = avatar;
        }

        private void Update()
        {
            RefreshCache();

            FindNearest();

            if (!InputService.Action) return;

            if (CurrentVehicle != null)
            {
                // В машине E обслуживает заправку, если рядом находится АЗС.
                ServicePointBehaviour service = Current as ServicePointBehaviour;
                if (service != null && service.Service != null &&
                    service.Service.Type == ServicePointType.FuelStation)
                {
                    TryInteract();
                }
                else
                {
                    ExitVehicle();
                }
                return;
            }

            TryInteract();
        }

        private void RefreshCache()
        {
            _refreshTimer -= Time.deltaTime;
            if (_refreshTimer > 0f && _interactables.Count > 0) return;

            _refreshTimer = 0.4f;
            _interactables.Clear();
            _interactables.AddRange(UnityCompat.FindAll<Interactable>());
        }

        private void FindNearest()
        {
            Interactable best = null;
            float bestScore = float.MinValue;
            Vector3 origin = CurrentVehicle != null ? CurrentVehicle.transform.position
                : (_playerTransform != null ? _playerTransform.position : transform.position);

            foreach (Interactable candidate in _interactables)
            {
                if (candidate == null) continue;

                float distance = Vector3.Distance(origin, candidate.transform.position);
                if (distance > candidate.Radius) continue;

                // В машине взаимодействовать можно только с тем, что впереди и рядом.
                if (CurrentVehicle != null)
                {
                    Vector3 toTarget = candidate.transform.position - origin;
                    toTarget.y = 0f;
                    if (toTarget.sqrMagnitude > 0.001f &&
                        Vector3.Dot(toTarget.normalized, CurrentVehicle.transform.forward) < 0.25f)
                    {
                        continue;
                    }
                }

                float score = candidate.Priority * 10f - distance;
                if (score <= bestScore) continue;
                bestScore = score;
                best = candidate;
            }

            Current = best;
            Prompt = best != null ? best.Prompt : string.Empty;
        }

        private void TryInteract()
        {
            if (Current != null) Current.Interact(this);
        }

        /// <summary>Сесть в машину или выйти из неё.</summary>
        public void EnterOrExitVehicle(VehicleController vehicle)
        {
            if (vehicle == null) return;

            if (CurrentVehicle != null)
            {
                ExitVehicle();
                return;
            }

            if (!vehicle.Enterable) return;

            EnterVehicle(vehicle);
        }

        public void EnterVehicle(VehicleController vehicle)
        {
            if (vehicle == null) return;

            bool wasTraffic = vehicle.IsAiDriven;

            CurrentVehicle = vehicle;
            vehicle.SetPlayerControl(true);
            vehicle.IsAiDriven = false;

            if (_player != null)
            {
                CharacterController controller = _player.GetComponent<CharacterController>();
                if (controller != null) controller.enabled = false;
                _player.InputEnabled = false;
                _player.gameObject.SetActive(false);
            }

            if (_avatar != null) _avatar.SetVisible(false);
            if (_camera != null) _camera.SetTarget(vehicle.transform);

            GameEvents.RaiseCurrentVehicleChanged(vehicle);
            GameEvents.RaiseVehicleStateChanged(true);

            if (wasTraffic)
            {
                // Угон чужой машины — полиция это замечает.
                GameState state = GameBootstrap.Instance != null ? GameBootstrap.Instance.State : null;
                if (state != null)
                {
                    state.SetWanted(state.WantedLevel + 1);
                    state.AddCitation("Угон автомобиля");
                }
                GameEvents.RaiseMessage("Вы угнали машину! Розыск.");
            }
            else
            {
                GameEvents.RaiseMessage($"Вы сели в «{vehicle.Definition != null ? vehicle.Definition.Name : "машину"}».");
            }
        }

        public void ExitVehicle()
        {
            if (CurrentVehicle == null) return;

            VehicleController vehicle = CurrentVehicle;
            vehicle.SetPlayerControl(false);

            Vector3 exitPoint = vehicle.transform.position - vehicle.transform.right * 2.1f;
            exitPoint.y = 0.3f;

            if (_player != null)
            {
                _player.gameObject.SetActive(true);
                CharacterController controller = _player.GetComponent<CharacterController>();
                if (controller != null) controller.enabled = true;
                _player.InputEnabled = true;
                _player.Teleport(exitPoint, vehicle.transform.eulerAngles.y);
            }

            if (_avatar != null) _avatar.SetVisible(true);
            if (_camera != null) _camera.SetTarget(_playerTransform);

            CurrentVehicle = null;
            GameEvents.RaiseCurrentVehicleChanged(null);
            GameEvents.RaiseVehicleStateChanged(false);
            GameEvents.RaiseMessage("Вы вышли из машины.");
        }
    }
}
