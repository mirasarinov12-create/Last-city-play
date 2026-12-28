using System.Collections.Generic;
using UnityEngine;

namespace LastCity
{
    /// <summary>
    /// Полицейский протокол: остановка, штраф, предупреждение.
    ///
    /// В браузерной версии патруль замечает превышение скорости и просит
    /// остановиться. Если остановиться рядом с ним и нажать «E», открывается
    /// протокол, где можно оплатить штраф, попросить одноразовое
    /// предупреждение или отказаться от проверки. Здесь то же самое.
    ///
    /// Правила перенесены из браузерной версии:
    /// штраф считается от превышения лимита и растёт с каждым нарушением.
    /// </summary>
    public class PoliceProtocol : MonoBehaviour
    {
        /// <summary>Система протокола, которая сейчас работает в сцене.</summary>
        public static PoliceProtocol Instance { get; private set; }

        /// <summary>Патруль запросил остановку — игрок должен подъехать и остановиться.</summary>
        public bool StopRequested { get; private set; }

        /// <summary>Причина остановки.</summary>
        public string StopReason { get; private set; } = string.Empty;

        /// <summary>Сколько будет стоить штраф, если не просить предупреждение.</summary>
        public int PendingFine { get; private set; }

        /// <summary>Патруль, который вызвал остановку.</summary>
        public VehicleController Officer { get; private set; }

        private GameState _state;
        private PoliceSystem _police;
        private PlayerInteractor _interactor;

        private float _speedingTimer;
        private float _fineCooldown;
        private float _stopElapsed;
        private float _escapeTimer;

        /// <summary>Минимальная скорость, с которой патруль начинает тормозить игрока.</summary>
        private const float StopSpeedLimit = 2.5f;

        /// <summary>На каком расстоянии от патруля можно открыть протокол.</summary>
        private const float OfficerReach = 12f;

        /// <summary>Как далеко можно уехать, прежде чем это станет отказом от проверки.</summary>
        private const float EscapeDistance = 65f;

        public void Initialize(GameState state)
        {
            _state = state;
        }

        private void Awake()
        {
            Instance = this;
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        private void Update()
        {
            float dt = Time.deltaTime;

            if (_police == null) _police = UnityCompat.FindFirst<PoliceSystem>();
            if (_interactor == null) _interactor = UnityCompat.FindFirst<PlayerInteractor>();
            if (_state == null && GameBootstrap.Instance != null) _state = GameBootstrap.Instance.State;
            if (_state == null) return;

            _fineCooldown = Mathf.Max(0f, _fineCooldown - dt);

            if (StopRequested)
            {
                UpdateRequestedStop(dt);
                return;
            }

            // Проверку не назначают, если уже есть розыск: тогда и так едут следом.
            if (_state.WantedLevel > 0) return;

            CheckSpeeding(dt);
        }

        /// <summary>Патруль заметил превышение скорости рядом с игроком.</summary>
        private void CheckSpeeding(float dt)
        {
            VehicleController playerCar = _interactor != null ? _interactor.CurrentVehicle : null;
            if (playerCar == null) return;

            Vector3 position = playerCar.transform.position;
            float limit = CityLayout.SpeedLimitAt(position) * 3.6f;
            float speedKmh = playerCar.SpeedKmh;
            float minimum = limit + 8f;

            VehicleController nearest = NearestPatrol(position);
            float distance = nearest != null ? Vector3.Distance(nearest.transform.position, position) : float.MaxValue;

            if (speedKmh >= minimum && distance <= 55f) _speedingTimer += dt;
            else _speedingTimer = Mathf.Max(0f, _speedingTimer - dt * 2f);

            if (_speedingTimer < 1.5f || _fineCooldown > 0f) return;

            _speedingTimer = 0f;
            _fineCooldown = 32f;

            int prior = _state != null ? _state.TrafficViolations : 0;
            RequestStop(nearest, "Превышение скорости", FineForSpeed(speedKmh, limit, prior));
        }

        private void UpdateRequestedStop(float dt)
        {
            _stopElapsed += dt;

            if (Officer != null)
            {
                Vector3 position = PlayerPosition();
                float distance = Vector3.Distance(Officer.transform.position, position);

                // Уехал далеко — это отказ от проверки.
                if (distance > EscapeDistance) _escapeTimer += dt;
                else _escapeTimer = Mathf.Max(0f, _escapeTimer - dt * 1.2f);

                if (_escapeTimer > 7f)
                {
                    ClearStop();
                    RaiseWanted("Вы не остановились. Полиция объявила розыск.");
                    return;
                }
            }
        }

        /// <summary>Просит патруль остановить игрока.</summary>
        public void RequestStop(VehicleController officer, string reason, int fine)
        {
            StopRequested = true;
            StopReason = reason;
            PendingFine = fine;
            Officer = officer;
            _stopElapsed = 0f;
            _escapeTimer = 0f;

            GameEvents.RaiseMessage("Патруль заметил нарушение. Остановитесь рядом с полицейской машиной.");
        }

        /// <summary>
        /// Можно ли сейчас открыть протокол: игрок рядом с патрулем и почти
        /// остановился.
        /// </summary>
        public bool CanOpenProtocol()
        {
            if (!StopRequested || Officer == null) return false;

            Vector3 position = PlayerPosition();
            if (Vector3.Distance(Officer.transform.position, position) > OfficerReach) return false;

            VehicleController playerCar = _interactor != null ? _interactor.CurrentVehicle : null;
            if (playerCar == null) return false;

            return Mathf.Abs(playerCar.CurrentSpeed) <= StopSpeedLimit;
        }

        /// <summary>Оплачивает штраф. Розыск уменьшается на один уровень.</summary>
        public bool PayFine()
        {
            if (!CanResolve()) return false;

            int fine = FineAmount();
            if (_state == null || !_state.TrySpend(fine))
            {
                GameEvents.RaiseMessage("Недостаточно денег для оплаты штрафа.");
                return false;
            }

            _state.FinesPaid += fine;
            _state.TrafficViolations++;
            _state.AddCitation(CurrentReason(), fine, true);
            _state.SetWanted(Mathf.Max(0, _state.WantedLevel - 1));

            ClearStop();
            GameEvents.RaiseMessage($"Штраф оплачен: −${fine}. Проверка завершена.");
            return true;
        }

        /// <summary>
        /// Просит разовое предупреждение. Оно даётся один раз за игру —
        /// как в браузерной версии.
        /// </summary>
        public bool AskWarning()
        {
            if (!CanResolve()) return false;

            if (_state == null || _state.WarningUsed)
            {
                GameEvents.RaiseMessage("Предупреждение уже использовано.");
                return false;
            }

            _state.WarningUsed = true;
            _state.TrafficViolations++;
            _state.AddCitation(CurrentReason(), 0, true);
            _state.SetWanted(Mathf.Max(0, _state.WantedLevel - 1));

            ClearStop();
            GameEvents.RaiseMessage("Полицейский вынес предупреждение. В следующий раз может быть штраф.");
            return true;
        }

        /// <summary>Отказывается от проверки — розыск повышается.</summary>
        public void Refuse()
        {
            if (!CanResolve()) return;

            if (_state != null)
            {
                _state.TrafficViolations++;
                _state.AddCitation(CurrentReason(), FineAmount(), false);
            }

            ClearStop();
            RaiseWanted("Вы отказались от проверки.");
        }

        /// <summary>
        /// Протокол можно закрыть, если патруль запросил остановку или если
        /// у игрока есть розыск.
        /// </summary>
        private bool CanResolve()
        {
            if (StopRequested) return true;
            return _state != null && _state.WantedLevel > 0;
        }

        /// <summary>Причина текущей проверки.</summary>
        public string CurrentReason()
        {
            if (!string.IsNullOrEmpty(StopReason)) return StopReason;
            return _state != null && _state.WantedLevel > 0 ? "Проверка полиции" : "Нарушение правил";
        }

        private void ClearStop()
        {
            StopRequested = false;
            StopReason = string.Empty;
            PendingFine = 0;
            Officer = null;
            _stopElapsed = 0f;
            _escapeTimer = 0f;
        }

        private void RaiseWanted(string reason)
        {
            if (_state == null) return;

            _state.SetWanted(_state.WantedLevel + 1);
            GameEvents.RaiseMessage(reason + " Розыск: " + new string('★', _state.WantedLevel));
        }

        private Vector3 PlayerPosition()
        {
            if (_interactor == null) return transform.position;
            if (_interactor.CurrentVehicle != null) return _interactor.CurrentVehicle.transform.position;
            return _interactor.transform.position;
        }

        private VehicleController NearestPatrol(Vector3 position)
        {
            VehicleController best = null;
            float bestDistance = float.MaxValue;

            if (_police == null) return null;

            foreach (VehicleController patrol in _police.Patrols)
            {
                if (patrol == null) continue;

                float distance = Vector3.Distance(patrol.transform.position, position);
                if (distance >= bestDistance) continue;

                bestDistance = distance;
                best = patrol;
            }

            return best;
        }

        // ---------------------------------------------------------------- штрафы

        /// <summary>
        /// Штраф за превышение скорости. Правила перенесены из браузерной
        /// версии: до 8 км/ч сверх лимита — бесплатно, дальше 75 или
        /// 140–350 в зависимости от перебора, и каждый следующий штраф
        /// дороже.
        /// </summary>
        public static int FineForSpeed(float speedKmh, float limitKmh, int priorOffences)
        {
            float excess = speedKmh - limitKmh;
            if (limitKmh <= 0f || excess < 8f) return 0;

            int prior = Mathf.Max(0, priorOffences);
            if (excess < 18f) return prior > 0 ? 75 : 0;

            float baseFine = excess < 30f ? 140f : (excess < 45f ? 240f : 350f);
            float multiplier = 1f + Mathf.Min(3, prior) * 0.35f;
            return Mathf.RoundToInt(baseFine * multiplier);
        }

        /// <summary>Штраф за текущий уровень розыска плюс штраф за скорость.</summary>
        public int FineAmount()
        {
            int level = _state != null ? _state.WantedLevel : 0;
            int extra = level == 3 ? 700 : (level == 2 ? 450 : (level == 1 ? 250 : 0));
            return extra + PendingFine;
        }
    }
}
