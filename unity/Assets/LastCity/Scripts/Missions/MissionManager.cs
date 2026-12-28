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
        private int _waypointIndex;
        private GameObject _beacon;
        private PlayerInteractor _interactor;
        private readonly List<MissionMarker> _markers = new List<MissionMarker>();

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
            _waypointIndex = 0;
            TimeLeft = Current.TimeLimit;
            Progress = 0;

            GameEvents.RaiseMissionChanged(Current.Name);
            GameEvents.RaiseMessage("Задание: " + Current.Name + " — " + Current.Description);

            ShowBeacon();
        }

        private void ShowBeacon()
        {
            if (_beacon != null) Destroy(_beacon);
            _beacon = null;

            if (Current == null || Current.Waypoints.Length == 0) return;

            Vector3 point = Current.Waypoints[0];
            _beacon = ProcGeometry.Create(
                ProcGeometry.Cylinder(1.6f, 7f, 14, false),
                MaterialLibrary.Marker(Current.MarkerColor, 0.32f), "Beacon");
            _beacon.transform.position = point + new Vector3(0f, 3.5f, 0f);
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

            if (_waypointIndex >= Current.Waypoints.Length) return;

            // Некоторые задания можно выполнить только на машине.
            if (Current.RequiresVehicle && !PlayerIsInVehicle()) return;

            Vector3 playerPosition = PlayerPosition();
            Vector3 target = Current.Waypoints[_waypointIndex];
            if (Vector3.Distance(playerPosition, target) > WaypointRadius) return;

            Progress++;
            _waypointIndex++;

            if (_waypointIndex >= Current.Waypoints.Length)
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
            _waypointIndex = 0;
            TimeLeft = 0f;

            if (_beacon != null) Destroy(_beacon);
            _beacon = null;

            GameEvents.RaiseMissionChanged(null);
        }

        private void FailMission(string reason)
        {
            GameEvents.RaiseMessage("Задание провалено: " + reason);
            Current = null;
            Progress = 0;
            _waypointIndex = 0;
            TimeLeft = 0f;

            if (_beacon != null) Destroy(_beacon);
            _beacon = null;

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

        /// <summary>Короткая строка о текущем задании для интерфейса.</summary>
        public string StatusLine()
        {
            if (Current == null) return string.Empty;

            string line = $"{Current.Name}  {Progress}/{Current.Waypoints.Length}";
            if (Current.TimeLimit > 0f) line += $"  ·  {Mathf.CeilToInt(TimeLeft)} с";
            if (Current.RequiresVehicle && !PlayerIsInVehicle()) line += "  ·  нужна машина";
            return line;
        }
    }
}
