using System.Collections.Generic;
using UnityEngine;

namespace LastCity
{
    /// <summary>
    /// Полиция: патрули ездят по городу, ловят нарушителей скорости,
    /// а при розыске — преследуют игрока.
    /// </summary>
    public class PoliceSystem : MonoBehaviour
    {
        public List<VehicleController> Patrols { get; } = new List<VehicleController>();

        private GameState _state;
        private Transform _parent;
        private float _speedingTimer;
        private float _fineCooldown;
        private readonly Dictionary<VehicleController, float> _stuckTimers = new Dictionary<VehicleController, float>();
        private readonly Dictionary<VehicleController, PatrolState> _patrolStates = new Dictionary<VehicleController, PatrolState>();

        public void Initialize(GameState state, Transform parent)
        {
            _state = state;
            _parent = parent;
        }

        public void SpawnPatrols(int count, int seed)
        {
            var random = new System.Random(seed);

            for (int i = 0; i < count; i++)
            {
                VehicleDefinition definition = VehicleCatalog.Get(0);
                GameObject go = VehicleFactory.Create(definition, _parent, isPolice: true);
                go.name = "PolicePatrol_" + i;

                var controller = go.AddComponent<VehicleController>();
                controller.Definition = definition;
                controller.IsPolice = true;
                controller.IsAiDriven = true;

                var collider = go.AddComponent<BoxCollider>();
                collider.size = new Vector3(definition.Width, definition.Height, definition.Length);
                collider.center = new Vector3(0f, definition.Height * 0.5f, 0f);

                // Мигалки.
                Material red = MaterialLibrary.Emissive(new Color(1f, 0.1f, 0.1f), 2f);
                Material blue = MaterialLibrary.Emissive(new Color(0.15f, 0.4f, 1f), 2f);
                GameObject redLight = ProcGeometry.Create(ProcGeometry.Box(new Vector3(0.4f, 0.18f, 0.25f)), red, "RedLight", go.transform);
                redLight.transform.localPosition = new Vector3(-0.25f, definition.Height + 0.1f, 0.1f);
                GameObject blueLight = ProcGeometry.Create(ProcGeometry.Box(new Vector3(0.4f, 0.18f, 0.25f)), blue, "BlueLight", go.transform);
                blueLight.transform.localPosition = new Vector3(0.25f, definition.Height + 0.1f, 0.1f);

                float axis = CityLayout.RoadAxes[random.Next(CityLayout.RoadAxes.Length)];
                float along = CityLayout.RoadAxes[random.Next(CityLayout.RoadAxes.Length)];
                Vector3 position = random.Next(2) == 0
                    ? new Vector3(axis, 0.1f, along)
                    : new Vector3(along, 0.1f, axis);
                go.transform.position = position;

                Patrols.Add(controller);
            }
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            _fineCooldown = Mathf.Max(0f, _fineCooldown - dt);

            PlayerInteractor interactor = UnityCompat.FindFirst<PlayerInteractor>();
            if (interactor == null) return;

            VehicleController playerCar = interactor.CurrentVehicle;
            Vector3 playerPosition = playerCar != null ? playerCar.transform.position : interactor.transform.position;

            CheckSpeeding(playerCar, playerPosition, dt);

            bool chasing = _state != null && _state.WantedLevel > 0;
            foreach (VehicleController patrol in Patrols)
            {
                if (patrol == null) continue;
                if (patrol.IsPlayerControlled) continue;

                if (chasing)
                {
                    Chase(patrol, playerPosition, dt);
                }
                else
                {
                    Patrol(patrol, dt);
                }
            }
        }

        private void CheckSpeeding(VehicleController playerCar, Vector3 playerPosition, float dt)
        {
            if (playerCar == null || _state == null) return;
            if (_state.WantedLevel > 0) return;

            float limit = CityLayout.SpeedLimitAt(playerPosition) * 3.6f;
            if (playerCar.SpeedKmh < limit + 18f)
            {
                _speedingTimer = Mathf.Max(0f, _speedingTimer - dt * 2f);
                return;
            }

            float nearest = float.MaxValue;
            foreach (VehicleController patrol in Patrols)
            {
                if (patrol == null) continue;
                nearest = Mathf.Min(nearest, Vector3.Distance(patrol.transform.position, playerPosition));
            }

            if (nearest > 48f)
            {
                _speedingTimer = Mathf.Max(0f, _speedingTimer - dt * 2f);
                return;
            }

            _speedingTimer += dt;
            if (_speedingTimer < 2.2f || _fineCooldown > 0f) return;

            _speedingTimer = 0f;
            _fineCooldown = 30f;
            _state.SetWanted(_state.WantedLevel + 1);
            _state.AddCitation("Превышение скорости");
            GameEvents.RaiseMessage("Патруль заметил превышение скорости! Розыск.");
        }

        private void Chase(VehicleController patrol, Vector3 target, float dt)
        {
            Vector3 to = target - patrol.transform.position;
            to.y = 0f;
            float distance = to.magnitude;

            Vector3 forward = Vector3.ProjectOnPlane(patrol.transform.forward, Vector3.up).normalized;
            float angle = Vector3.SignedAngle(forward, to.normalized, Vector3.up);
            float steer = Mathf.Clamp(angle / 28f, -1f, 1f);

            // Если машина застряла — немного отъезжаем назад.
            float speed = patrol.SpeedKmh;
            if (speed < 3f)
            {
                if (!_stuckTimers.ContainsKey(patrol)) _stuckTimers[patrol] = 0f;
                _stuckTimers[patrol] += dt;
                if (_stuckTimers[patrol] > 2.5f)
                {
                    patrol.SetAiInput(-0.7f, -steer, false);
                    if (_stuckTimers[patrol] > 4f) _stuckTimers[patrol] = 0f;
                    return;
                }
            }
            else
            {
                _stuckTimers[patrol] = 0f;
            }

            float throttle = distance < 12f ? 0.35f : (Mathf.Abs(angle) > 75f ? 0.4f : 1f);
            patrol.SetAiInput(throttle, steer, false);
        }

        private void Patrol(VehicleController patrol, float dt)
        {
            if (!_patrolStates.TryGetValue(patrol, out PatrolState state) || state == null)
            {
                state = new PatrolState { Target = NextPatrolPoint(patrol.transform.position) };
                _patrolStates[patrol] = state;
            }

            Vector3 to = state.Target - patrol.transform.position;
            to.y = 0f;

            if (to.magnitude < 9f)
            {
                state.Target = NextPatrolPoint(patrol.transform.position);
                to = state.Target - patrol.transform.position;
                to.y = 0f;
            }

            if (to.sqrMagnitude < 0.01f) return;

            Vector3 forward = Vector3.ProjectOnPlane(patrol.transform.forward, Vector3.up).normalized;
            float angle = Vector3.SignedAngle(forward, to.normalized, Vector3.up);
            float steer = Mathf.Clamp(angle / 30f, -1f, 1f);
            float throttle = Mathf.Abs(angle) > 70f ? 0.35f : 0.55f;

            patrol.SetAiInput(throttle, steer, false);
        }

        /// <summary>Следующая точка маршрута патруля — случайный перекрёсток.</summary>
        private Vector3 NextPatrolPoint(Vector3 from)
        {
            Vector3 road = CityLayout.NearestRoadPoint(from);
            int i = UnityEngine.Random.Range(0, CityLayout.RoadAxes.Length);
            int j = UnityEngine.Random.Range(0, CityLayout.RoadAxes.Length);
            return new Vector3(CityLayout.RoadAxes[i], 0.1f, CityLayout.RoadAxes[j]);
        }

        private class PatrolState
        {
            public Vector3 Target;
        }
    }
}
