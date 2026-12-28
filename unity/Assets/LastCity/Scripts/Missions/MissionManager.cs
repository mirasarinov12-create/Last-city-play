using System.Collections.Generic;
using UnityEngine;

namespace LastCity
{
    /// <summary>
    /// Столб с заданием. Подходишь — нажимаешь «E» — задание начинается.
    /// </summary>
    public class MissionMarker : Interactable
    {
        public MissionManager Manager;
        public MissionDefinition Definition;

        public override string Prompt => "Начать задание: " + (Definition != null ? Definition.Name : "");

        public override float Priority => 3f;

        public override void Interact(PlayerInteractor interactor)
        {
            if (Manager == null || Definition == null) return;
            Manager.StartMission(Definition);
        }
    }

    /// <summary>
    /// Управляет заданиями: принимает, показывает маячок, следит за прохождением
    /// и выдаёт награду.
    /// </summary>
    public class MissionManager : MonoBehaviour
    {
        public const float WaypointRadius = 5.5f;

        /// <summary>Текущее задание (null — задание не выполняется).</summary>
        public MissionDefinition Current { get; private set; }

        public int Progress { get; private set; }
        public float TimeLeft { get; private set; }

        private GameState _state;
        private Transform _parent;
        private readonly List<int> _remaining = new List<int>();
        private readonly List<GameObject> _beacons = new List<GameObject>();
        private PlayerInteractor _interactor;
        private readonly List<MissionMarker> _markers = new List<MissionMarker>();

        /// <summary>Сколько целей осталось пройти.</summary>
        public int RemainingCount => _remaining.Count;

        /// <summary>Цели, которые ещё не пройдены — для мини-карты.</summary>
        public List<Vector3> RemainingWaypoints()
        {
            var points = new List<Vector3>();
            if (Current == null) return points;

            foreach (int index in _remaining)
            {
                if (index >= 0 && index < Current.Waypoints.Length) points.Add(Current.Waypoints[index]);
            }
            return points;
        }

        public void Initialize(GameState state, Transform parent)
        {
            _state = state;
            _parent = parent;
            CreateMarkers();
        }

        private void CreateMarkers()
        {
            foreach (MissionDefinition definition in MissionCatalog.All)
            {
                var go = new GameObject("MissionStart_" + definition.Name);
                go.transform.SetParent(_parent, false);
                go.transform.position = definition.StartPoint;

                GameObject pillar = ProcGeometry.Create(
                    ProcGeometry.Cylinder(1.2f, 5f, 12, false),
                    MaterialLibrary.Marker(definition.MarkerColor, 0.35f), "Pillar", go.transform);
                pillar.transform.localPosition = new Vector3(0f, 2.5f, 0f);

                var marker = go.AddComponent<MissionMarker>();
                marker.Manager = this;
                marker.Definition = definition;
                _markers.Add(marker);
            }
        }

        /// <summary>Начинает задание. Если уже выполняется другое — сообщает об этом.</summary>
        public void StartMission(MissionDefinition definition)
        {
            if (definition == null) return;

            if (Current != null)
            {
                GameEvents.RaiseMessage("Сейчас выполняется другое задание.");
                return;
            }

            if (_state != null && _state.CompletedMissions.Contains(definition.Name))
            {
                GameEvents.RaiseMessage("Это задание уже выполнено.");
                return;
            }

            Current = definition.Clone();
            _remaining.Clear();
            for (int i = 0; i < Current.Waypoints.Length; i++) _remaining.Add(i);

            TimeLeft = Current.TimeLimit;
            Progress = 0;

            GameEvents.RaiseMissionChanged(Current.Name);
            GameEvents.RaiseMessage("Задание: " + Current.Name + " — " + Current.Description);

            ShowBeacon();
        }

        /// <summary>
        /// Ставит маячки. Обычная цель — одна, а у «Поиска предметов» и
        /// «Курьера» видны все оставшиеся точки сразу.
        /// </summary>
        private void ShowBeacon()
        {
            ClearBeacons();

            if (Current == null || _remaining.Count == 0) return;

            if (Current.ShowAllTargets)
            {
                foreach (int index in _remaining)
                {
                    CreateBeacon(Current.Waypoints[index]);
                }
                return;
            }

            CreateBeacon(Current.Waypoints[_remaining[0]]);
        }

        private void CreateBeacon(Vector3 point)
        {
            GameObject beacon = ProcGeometry.Create(
                ProcGeometry.Cylinder(1.6f, 7f, 14, false),
                MaterialLibrary.Marker(Current.MarkerColor, 0.32f), "Beacon");
            beacon.transform.position = point + new Vector3(0f, 3.5f, 0f);
            _beacons.Add(beacon);
        }

        private void ClearBeacons()
        {
            foreach (GameObject beacon in _beacons)
            {
                if (beacon != null) Destroy(beacon);
            }
            _beacons.Clear();
        }

        private void Update()
        {
            if (Current == null) return;

            if (Current.TimeLimit > 0f)
            {
                TimeLeft -= Time.deltaTime;
                if (TimeLeft <= 0f)
                {
                    FailMission("Время вышло.");
                    return;
                }
            }

            if (_remaining.Count == 0) return;

            // Некоторые задания можно выполнить только на машине.
            if (Current.RequiresVehicle && !PlayerIsInVehicle()) return;

            Vector3 playerPosition = PlayerPosition();

            // Обычное задание идёт по порядку: засчитывается только текущая точка.
            // Задание с несколькими целями засчитывает любую из оставшихся.
            int reachedIndex = -1;

            if (Current.ShowAllTargets)
            {
                float bestDistance = WaypointRadius;
                foreach (int index in _remaining)
                {
                    float distance = Vector3.Distance(playerPosition, Current.Waypoints[index]);
                    if (distance > bestDistance) continue;

                    bestDistance = distance;
                    reachedIndex = index;
                }
            }
            else
            {
                int next = _remaining[0];
                if (Vector3.Distance(playerPosition, Current.Waypoints[next]) <= WaypointRadius) reachedIndex = next;
            }

            if (reachedIndex < 0) return;

            _remaining.Remove(reachedIndex);
            Progress++;

            if (_remaining.Count == 0)
            {
                CompleteMission();
                return;
            }

            GameEvents.RaiseMessage("Точка пройдена");
            ShowBeacon();
        }

        private Vector3 PlayerPosition()
        {
            if (_interactor == null) _interactor = UnityCompat.FindFirst<PlayerInteractor>();
            if (_interactor == null) return transform.position;

            if (_interactor.CurrentVehicle != null)
            {
                return _interactor.CurrentVehicle.transform.position;
            }
            return _interactor.transform.position;
        }

        private bool PlayerIsInVehicle()
        {
            if (_interactor == null) _interactor = UnityCompat.FindFirst<PlayerInteractor>();
            return _interactor != null && _interactor.CurrentVehicle != null;
        }

        private void CompleteMission()
        {
            if (Current == null) return;

            if (_state != null)
            {
                _state.AddMoney(Current.Payment);
                _state.CompletedMissions.Add(Current.Name);
            }

            GameEvents.RaiseMessage($"Задание выполнено! +${Current.Payment}");
            foreach (MissionMarker marker in _markers)
            {
                if (marker == null || marker.Definition == null) continue;
                if (marker.Definition.Name != Current.Name) continue;
                marker.gameObject.SetActive(false);
            }

            Current = null;
            Progress = 0;
            _remaining.Clear();
            TimeLeft = 0f;

            ClearBeacons();

            GameEvents.RaiseMissionChanged(null);
        }

        private void FailMission(string reason)
        {
            GameEvents.RaiseMessage("Задание провалено: " + reason);
            Current = null;
            Progress = 0;
            _remaining.Clear();
            TimeLeft = 0f;

            ClearBeacons();

            GameEvents.RaiseMissionChanged(null);
        }

        /// <summary>
        /// Отменяет текущее задание. Вызывается из окна прогресса.
        /// </summary>
        public bool CancelCurrent()
        {
            if (Current == null) return false;

            FailMission("Задание отменено.");
            return true;
        }

        /// <summary>
        /// Подсказка для следующей цели: что делать сейчас.
        /// У заданий с несколькими целями показывается шаг, который игрок
        /// ещё не прошёл.
        /// </summary>
        public string HintLine()
        {
            if (Current == null || Current.StepDescriptions == null || Current.StepDescriptions.Length == 0) return null;
            if (_remaining.Count == 0) return null;

            int index = _remaining[0];
            if (index < 0 || index >= Current.StepDescriptions.Length) return null;
            return Current.StepDescriptions[index];
        }

        /// <summary>Короткая строка о текущем задании для интерфейса.</summary>
        public string StatusLine()
        {
            if (Current == null) return string.Empty;

            string line = $"{Current.Name}  {Progress}/{Current.Waypoints.Length}";
            if (Current.TimeLimit > 0f) line += $"  ·  {Mathf.CeilToInt(TimeLeft)} с";
            if (Current.RequiresVehicle && !PlayerIsInVehicle()) line += "  ·  нужна машина";
            if (Current.ShowAllTargets && _remaining.Count > 1) line += $"  ·  осталось {_remaining.Count}";

            return line;
        }
    }
}
