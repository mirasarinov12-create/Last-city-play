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

        /// <summary>
        /// Рядом патруль и машина остановилась — можно открыть протокол.
        /// Проверка идёт перед обычным взаимодействием.
        /// </summary>
        public bool ProtocolReady { get; private set; }

        /// <summary>Что показывать в HUD: объект для камеры.</summary>
        public Transform CameraTarget => CurrentVehicle != null ? CurrentVehicle.transform : _playerTransform;

        private readonly List<Interactable> _interactables = new List<Interactable>();
        private float _refreshTimer;
        private PlayerController _player;
        private Transform _playerTransform;
        private PlayerCamera _camera;
        private PlayerAvatar _avatar;

        public void Initialize(PlayerController player, PlayerCamera camera, PlayerAvatar avatar)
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

            // Выход из машины — отдельная команда, чтобы из машины можно было
            // ещё и пользоваться сервисами (заправка, ремонт, магазин).
            if (InputService.Exit && CurrentVehicle != null)
            {
                ExitVehicle();
                return;
            }

            if (!InputService.Action) return;

            // Полицейский протокол важнее любого сервиса рядом.
            if (ProtocolReady)
            {
                GameEvents.RaisePoliceProtocolRequested();
                return;
            }

            if (CurrentVehicle != null)
            {
                // В машине «E» работает с тем, что рядом: заправка, ремонт, поговорить.
                // Если рядом ничего нет — «E» выводит из машины, как и раньше.
                if (Current != null) Current.Interact(this);
                else ExitVehicle();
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

                // Из машины сама машина не считается целью — выход отдельной командой.
                if (CurrentVehicle != null && candidate == CurrentVehicle) continue;

                // Из машины нельзя угнать другую машину — только воспользоваться сервисом.
                if (CurrentVehicle != null && candidate is VehicleController) continue;

                float distance = Vector3.Distance(origin, candidate.transform.position);
                float reach = CurrentVehicle != null ? GameConfig.InteractCarReach : candidate.Radius;
                if (distance > reach) continue;

                if (CurrentVehicle != null)
                {
                    // Из машины дотянуться можно и сбоку, и сзади — главное, что рядом.
                    Vector3 toTarget = candidate.transform.position - origin;
                    toTarget.y = 0f;
                    if (toTarget.sqrMagnitude > 0.001f &&
                        Vector3.Dot(toTarget.normalized, CurrentVehicle.transform.forward) < GameConfig.InteractCarMinDot)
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

            // Протокол доступен, только если машина стоит рядом с патрулём.
            PoliceProtocol protocol = UnityCompat.FindFirst<PoliceProtocol>();
            ProtocolReady = protocol != null && protocol.CanOpenProtocol();
            if (ProtocolReady) Prompt = "Полицейский протокол";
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
            if (_camera != null)
            {
                _camera.SetVehicle(vehicle);
                _camera.SetTarget(vehicle.transform);
            }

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

            Vector3 exitPoint = FindExitPoint(vehicle);

            if (_player != null)
            {
                _player.gameObject.SetActive(true);
                CharacterController controller = _player.GetComponent<CharacterController>();
                if (controller != null) controller.enabled = true;
                _player.InputEnabled = true;
                _player.Teleport(exitPoint, vehicle.transform.eulerAngles.y);
            }

            if (_avatar != null) _avatar.SetVisible(true);
            if (_camera != null)
            {
                _camera.SetVehicle(null);
                _camera.SetTarget(_playerTransform);
            }

            CurrentVehicle = null;
            GameEvents.RaiseCurrentVehicleChanged(null);
            GameEvents.RaiseVehicleStateChanged(false);
            GameEvents.RaiseMessage("Вы вышли из машины.");
        }

        /// <summary>
        /// Ищет свободное место рядом с машиной, чтобы игрок не вышел сквозь стену или бордюр.
        /// </summary>
        private static Vector3 FindExitPoint(VehicleController vehicle)
        {
            Vector3 origin = vehicle.transform.position;
            Vector3 right = vehicle.transform.right;
            Vector3 forward = vehicle.transform.forward;

            Vector3[] offsets =
            {
                right * 2.2f,
                -right * 2.2f,
                -forward * 2.6f,
                right * 2.4f - forward * 1.4f,
                -right * 2.4f - forward * 1.4f,
                right * 2.6f + forward * 1.2f,
                -right * 2.6f + forward * 1.2f
            };

            foreach (Vector3 offset in offsets)
            {
                Vector3 candidate = origin + offset;
                candidate.y = 0.3f;
                if (IsFree(candidate)) return candidate;
            }

            // Все места заняты — выходим хотя бы сбоку.
            Vector3 fallback = origin + right * 2.2f;
            fallback.y = 0.3f;
            return fallback;
        }

        private static bool IsFree(Vector3 point)
        {
            float radius = GameConfig.PlayerRadius * 0.8f;
            Vector3 bottom = point + Vector3.up * 0.55f;
            Vector3 top = point + Vector3.up * (GameConfig.PlayerHeight - 0.25f);
            return !Physics.CheckCapsule(bottom, top, radius, ~0, QueryTriggerInteraction.Ignore);
        }
    }
}
