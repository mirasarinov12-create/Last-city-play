using UnityEngine;

namespace LastCity
{
    /// <summary>
    /// Столб городского события. Подходишь — нажимаешь «E» — помогаешь городу.
    /// </summary>
    public class CityEventMarker : Interactable
    {
        public CityEventSystem System;
        public CityEventDefinition Definition;

        public override string Prompt => Definition != null ? Definition.Prompt : "Помочь";

        public override float Priority => 4.5f;

        public override void Interact(PlayerInteractor interactor)
        {
            if (System == null || Definition == null) return;
            System.Complete(Definition);
        }
    }

    /// <summary>
    /// Городские события: в городе время от времени случается что-то,
    /// и игрок может помочь за вознаграждение.
    ///
    /// События появляются по одному, живут ограниченное время и исчезают,
    /// если игрок не успел. Набор и условия перенесены из браузерной версии.
    /// </summary>
    public class CityEventSystem : MonoBehaviour
    {
        private GameState _state;
        private Transform _parent;
        private BusSystem _bus;
        private System.Random _random;

        private GameObject _marker;
        private float _timer;

        /// <summary>Текущее событие (null — события нет).</summary>
        public CityEventDefinition Current { get; private set; }

        /// <summary>Сколько секунд осталось на текущее событие.</summary>
        public float TimeLeft { get; private set; }

        public void Initialize(GameState state, Transform parent, BusSystem bus = null)
        {
            _state = state;
            _parent = parent;
            _bus = bus;
            _random = new System.Random(20261227);
            _timer = GameConfig.CityEventFirstDelay;
        }

        private void Update()
        {
            if (Current != null)
            {
                TimeLeft -= Time.deltaTime;
                if (TimeLeft <= 0f) Expire();
                return;
            }

            _timer -= Time.deltaTime;
            if (_timer <= 0f) SpawnNext();
        }

        /// <summary>Появляется следующее событие.</summary>
        private void SpawnNext()
        {
            if (CityEventCatalog.All.Length == 0) return;

            CityEventDefinition definition = CityEventCatalog.All[_random.Next(CityEventCatalog.All.Length)];
            Vector3 position = PlaceEvent(definition.Place);

            var host = new GameObject("CityEvent_" + definition.Id);
            host.transform.SetParent(_parent, false);
            host.transform.position = position;

            if (definition.Place == CityEventPlace.Industrial)
            {
                // Свалка: её расчищают тараном, а не пешком.
                JunkPile pile = JunkPile.Create(host.transform, Vector3.zero, _random, 4 + _random.Next(3));
                pile.EventSystem = this;
                pile.Definition = definition;

                // Светящаяся метка, чтобы кучу было видно издалека.
                GameObject beam = ProcGeometry.Create(
                    ProcGeometry.Cylinder(1.4f, 5.2f, 12, false),
                    MaterialLibrary.Marker(definition.Color, 0.28f), "Beam", host.transform);
                beam.transform.localPosition = new Vector3(0f, 2.6f, 0f);
            }
            else
            {
                GameObject pillar = ProcGeometry.Create(
                    ProcGeometry.Cylinder(1.1f, 4.2f, 12, false),
                    MaterialLibrary.Marker(definition.Color, 0.35f), "Pillar", host.transform);
                pillar.transform.localPosition = new Vector3(0f, 2.1f, 0f);

                BuildProp(definition, host.transform);

                var marker = host.AddComponent<CityEventMarker>();
                marker.System = this;
                marker.Definition = definition;
            }

            _marker = host;
            Current = definition;
            TimeLeft = definition.Duration;

            GameEvents.RaiseMessage("Городское событие: " + definition.Title + " (" + Mathf.CeilToInt(definition.Duration) + " с)");
        }

        /// <summary>Предмет события — чтобы место не выглядело пустым столбом.</summary>
        private static void BuildProp(CityEventDefinition definition, Transform parent)
        {
            Material material = MaterialLibrary.Solid(definition.Color * 0.7f, 0.2f);

            switch (definition.Id)
            {
                case "cargo":
                case "parcel":
                    GameObject box = ProcGeometry.Create(ProcGeometry.Box(new Vector3(0.9f, 0.9f, 0.9f)), material, "Crate", parent);
                    box.transform.localPosition = new Vector3(0f, 0.45f, 0f);
                    break;

                case "busker":
                    GameObject caseBox = ProcGeometry.Create(ProcGeometry.Box(new Vector3(0.6f, 0.45f, 0.35f)), material, "Case", parent);
                    caseBox.transform.localPosition = new Vector3(0f, 0.23f, 0f);
                    break;

                case "roadside":
                    GameObject hood = ProcGeometry.Create(ProcGeometry.Box(new Vector3(1.6f, 0.7f, 1.2f)), material, "Hood", parent);
                    hood.transform.localPosition = new Vector3(0f, 0.7f, 0f);
                    break;

                default:
                    GameObject table = ProcGeometry.Create(ProcGeometry.Box(new Vector3(1.8f, 0.7f, 1.0f)), material, "Table", parent);
                    table.transform.localPosition = new Vector3(0f, 0.35f, 0f);
                    break;
            }
        }

        /// <summary>Выбирает место для события.</summary>
        private Vector3 PlaceEvent(CityEventPlace place)
        {
            switch (place)
            {
                case CityEventPlace.Plaza:
                    return PlazaPosition();

                case CityEventPlace.Sidewalk:
                    return SidewalkPosition();

                case CityEventPlace.BusStop:
                    return BusStopPosition();

                case CityEventPlace.Industrial:
                    return IndustrialPosition();

                default:
                    return RoadPosition();
            }
        }

        /// <summary>Точка на проезжей части — к событию удобно подъехать.</summary>
        private Vector3 RoadPosition()
        {
            float[] axes = CityLayout.RoadAxes;
            float axis = axes[_random.Next(axes.Length)];
            float along = (float)(_random.NextDouble() * 2.0 - 1.0) * 96f;

            // Не ставим событие прямо на перекрёсток.
            foreach (float other in axes)
            {
                if (Mathf.Abs(along - other) < GameConfig.RoadHalfWidth + 4f)
                {
                    along = other + GameConfig.RoadHalfWidth + 6f;
                    break;
                }
            }

            return new Vector3(axis, 0f, along);
        }

        /// <summary>
        /// Остановка автобуса: сумку там и правда теряют.
        /// Столб ставим рядом с навесом, а не внутри него.
        /// </summary>
        private Vector3 BusStopPosition()
        {
            if (_bus == null || _bus.Stops.Count == 0) return SidewalkPosition();

            BusStop stop = _bus.Stops[_random.Next(_bus.Stops.Count)];
            Vector3 position = stop.Position;

            // Сдвигаем вдоль улицы, чтобы столб не оказался внутри навеса.
            if (stop.AlongX) position.x += 4f;
            else position.z += 4f;

            position.y = 0f;
            return position;
        }

        /// <summary>
        /// Промзона: куча хлама на подъезде к цеху, чтобы доехать можно было
        /// прямо по улице.
        /// </summary>
        private Vector3 IndustrialPosition()
        {
            foreach (District district in CityLayout.Districts)
            {
                if (district.Kind != DistrictKind.Industrial) continue;

                // Ставим у края квартала, ближе к дороге.
                float half = CityLayout.LotHalfSize;
                float x = district.Center.x + (float)(_random.NextDouble() * 2.0 - 1.0) * half * 0.7f;
                float z = district.Center.z + (float)(_random.NextDouble() * 2.0 - 1.0) * half * 0.7f;

                Vector3 position = new Vector3(x, 0f, z);
                if (!CityLayout.IsOnRoad(position)) return position;

                // Если попали на дорогу — отходим вглубь квартала.
                float inward = district.Center.z > 0f ? -1f : 1f;
                position.z = district.Center.z + inward * (half * 0.75f);
                return position;
            }

            return RoadPosition();
        }

        /// <summary>Центр городского парка — там гуляют люди.</summary>
        private Vector3 PlazaPosition()
        {
            foreach (District district in CityLayout.Districts)
            {
                if (district.Kind == DistrictKind.Park) return district.Center;
            }

            return Vector3.zero;
        }

        /// <summary>Тротуар у здания — например, у маркета или больницы.</summary>
        private Vector3 SidewalkPosition()
        {
            var services = CityLayout.ServicePoints;
            if (services.Count == 0) return PlazaPosition();

            ServicePoint service = services[_random.Next(services.Count)];

            // Точки обслуживания уже стоят на тротуаре — сдвигаем их вдоль улицы,
            // чтобы событие не появлялось ровно у входа.
            Vector3 position = service.Position;
            bool alongX = Mathf.Abs(position.x) > Mathf.Abs(position.z);
            float shift = (float)(_random.NextDouble() * 2.0 - 1.0) * 6f;
            if (alongX) position.z += shift;
            else position.x += shift;

            position.y = 0f;
            return position;
        }

        /// <summary>Игрок помог — награда и здоровье.</summary>
        public void Complete(CityEventDefinition definition)
        {
            if (Current == null || definition == null || definition.Id != Current.Id) return;

            if (_state != null)
            {
                _state.AddMoney(definition.Reward);
                if (definition.Heal > 0f) _state.Heal(definition.Heal);
            }

            string message = definition.DoneText + " +$" + definition.Reward;
            if (definition.Heal > 0f) message += " и +" + Mathf.RoundToInt(definition.Heal) + " здоровья";
            GameEvents.RaiseMessage(message);

            ClearEvent();
            _timer = NextDelay();
        }

        /// <summary>Время вышло — событие пропало.</summary>
        private void Expire()
        {
            GameEvents.RaiseMessage("Городское событие: " + Current.Title + " — не успели.");
            ClearEvent();
            _timer = NextDelay();
        }

        private void ClearEvent()
        {
            Current = null;
            TimeLeft = 0f;

            if (_marker != null)
            {
                Destroy(_marker);
                _marker = null;
            }
        }

        private float NextDelay()
        {
            float span = GameConfig.CityEventMaxInterval - GameConfig.CityEventMinInterval;
            return GameConfig.CityEventMinInterval + (float)_random.NextDouble() * span;
        }

        /// <summary>Строка для интерфейса.</summary>
        public string StatusLine()
        {
            if (Current == null) return string.Empty;
            return "Событие: " + Current.Title + "  ·  " + Mathf.CeilToInt(TimeLeft) + " с";
        }

        /// <summary>
        /// Где сейчас находится событие — нужно, чтобы доехать до свалки.
        /// </summary>
        public Vector3 CurrentPosition()
        {
            return _marker != null ? _marker.transform.position : Vector3.zero;
        }

        /// <summary>
        /// Подсказка про событие: где оно и что с ним делать.
        /// Для свалки это таран, для остальных — подойти пешком.
        /// </summary>
        public string HintLine()
        {
            if (Current == null) return string.Empty;

            PlayerInteractor interactor = UnityCompat.FindFirst<PlayerInteractor>();
            if (interactor == null) return string.Empty;

            Vector3 focus = interactor.CurrentVehicle != null
                ? interactor.CurrentVehicle.transform.position
                : interactor.transform.position;

            float distance = Vector3.Distance(focus, CurrentPosition());

            string action = Current.Place == CityEventPlace.Industrial
                ? "Разбейте кучу хлама тараном"
                : Current.Prompt;

            return action + " · " + Mathf.RoundToInt(distance) + " м";
        }
    }
}
