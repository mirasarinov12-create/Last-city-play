using System.Collections.Generic;
using UnityEngine;

namespace LastCity
{
    /// <summary>
    /// Автобус на круговой линии: едет по кварталу, тормозит на светофорах,
    /// останавливается на остановках и забирает пассажиров.
    ///
    /// Маршрут — круг вокруг центрального квартала: четыре участка между
    /// перекрёстками, на каждом своя остановка. Пассажиры приходят на остановку
    /// заранее, идут к двери и садятся в автобус — как в браузерной версии.
    /// </summary>
    public class BusSystem : MonoBehaviour
    {
        /// <summary>Один участок маршрута: улица от перекрёстка до перекрёстка.</summary>
        private class BusLeg
        {
            /// <summary>Едем вдоль оси X (иначе вдоль Z).</summary>
            public bool AlongX;

            /// <summary>Индекс улицы в CityLayout.RoadAxes.</summary>
            public int RoadIndex;

            /// <summary>Направление движения: +1 или -1.</summary>
            public int Direction;

            /// <summary>Координата начала участка вдоль улицы.</summary>
            public float Start;

            /// <summary>Координата конца участка вдоль улицы.</summary>
            public float End;

            /// <summary>Остановка на этом участке.</summary>
            public BusStop Stop;
        }

        /// <summary>Остановки линии.</summary>
        public List<BusStop> Stops { get; } = new List<BusStop>();

        /// <summary>Сам автобус.</summary>
        public VehicleController Bus { get; private set; }

        private Transform _parent;
        private NpcDirector _npcs;
        private TrafficSystem _traffic;
        private readonly List<TrafficLightGroup> _lights = new List<TrafficLightGroup>();
        private readonly List<BusLeg> _legs = new List<BusLeg>();

        private int _legIndex;
        private bool _atEntry = true;
        private bool _stopServed;
        private float _hold;
        private bool _boarded;
        private BusStop _currentStop;

        public void Initialize(Transform parent, CityBuilder city, NpcDirector npcs, TrafficSystem traffic)
        {
            _parent = parent;
            _npcs = npcs;
            _traffic = traffic;
            if (city != null) _lights.AddRange(city.TrafficLights);
        }

        /// <summary>Создаёт линию: остановки, пассажиров и автобус.</summary>
        public void Spawn(int seed)
        {
            Clear();

            BuildRoute();
            SpawnCommuters(seed);
            SpawnBus();
        }

        /// <summary>Убирает автобус и пассажиров — нужно при смене уровня графики.</summary>
        public void Clear()
        {
            if (Bus != null)
            {
                if (_traffic != null) _traffic.Obstacles.Remove(Bus);
                Destroy(Bus.gameObject);
                Bus = null;
            }

            if (_npcs != null)
            {
                foreach (BusStop stop in Stops)
                {
                    foreach (NpcAgent agent in stop.Waiting)
                    {
                        if (agent != null) _npcs.Agents.Remove(agent);
                        if (agent != null) Destroy(agent.gameObject);
                    }
                    stop.Waiting.Clear();
                }
            }

            Stops.Clear();
            _legs.Clear();
        }

        /// <summary>
        /// Маршрут: круг вокруг центрального квартала.
        /// Улицы -30 и 30, направление движения совпадает с полосой трафика.
        /// </summary>
        private void BuildRoute()
        {
            BuildLeg(true, 1, 1, -30f, 30f);
            BuildLeg(false, 2, 1, -30f, 30f);
            BuildLeg(true, 2, -1, 30f, -30f);
            BuildLeg(false, 1, -1, 30f, -30f);

            for (int i = 0; i < _legs.Count; i++)
            {
                BusLeg leg = _legs[i];
                float along = (leg.Start + leg.End) * 0.5f;

                var stop = new BusStop
                {
                    RoadIndex = leg.RoadIndex,
                    AlongX = leg.AlongX,
                    Along = along,
                    Side = leg.Direction,
                    Position = StopPosition(leg, along)
                };

                BusStopBuilder.Build(_parent, stop.Position, leg.AlongX, leg.Direction);

                leg.Stop = stop;
                Stops.Add(stop);
            }
        }

        private void BuildLeg(bool alongX, int roadIndex, int direction, float start, float end)
        {
            _legs.Add(new BusLeg
            {
                AlongX = alongX,
                RoadIndex = roadIndex,
                Direction = direction,
                Start = start,
                End = end
            });
        }

        /// <summary>Создаёт пассажиров на остановках: у каждой остановки своя очередь.</summary>
        private void SpawnCommuters(int seed)
        {
            if (_npcs == null) return;

            for (int i = 0; i < Stops.Count; i++)
            {
                BusStop stop = Stops[i];
                int count = i % 2 == 0 ? 2 : 1;

                for (int j = 0; j < count; j++)
                {
                    Vector3 slot = SlotPosition(stop, j);
                    float yaw = stop.AlongX
                        ? (stop.Side > 0 ? 0f : 180f)
                        : (stop.Side > 0 ? 90f : -90f);
                    _npcs.SpawnCommuter(stop, slot, yaw, seed + i * 17 + j);
                }
            }
        }

        /// <summary>Создаёт автобус и ставит его на начало маршрута.</summary>
        private void SpawnBus()
        {
            if (_legs.Count == 0) return;

            GameObject go = VehicleFactory.Create(VehicleCatalog.Bus, _parent, false, true);
            go.name = "CityBus";

            Bus = go.AddComponent<VehicleController>();
            Bus.Definition = VehicleCatalog.Bus;
            Bus.IsAiDriven = true;
            Bus.IsBus = true;
            Bus.CanBeEntered = false;

            var collider = go.AddComponent<BoxCollider>();
            collider.size = new Vector3(VehicleCatalog.Bus.Width, VehicleCatalog.Bus.Height, VehicleCatalog.Bus.Length);
            collider.center = new Vector3(0f, VehicleCatalog.Bus.Height * 0.5f, 0f);

            BusLeg leg = _legs[0];
            Vector3 start = LanePoint(leg, leg.Start);
            Vector3 forward = leg.AlongX
                ? new Vector3(leg.Direction, 0f, 0f)
                : new Vector3(0f, 0f, leg.Direction);
            Bus.transform.SetPositionAndRotation(start, Quaternion.LookRotation(forward, Vector3.up));

            // Трафик должен видеть автобус и тормозить перед ним.
            if (_traffic != null) _traffic.Obstacles.Add(Bus);

            _legIndex = 0;
            _atEntry = true;
            _stopServed = false;
            _hold = 0f;
            _boarded = false;
            _currentStop = null;
        }

        // ---------------------------------------------------------------- движение

        private void Update()
        {
            if (Bus == null) return;

            float dt = Time.deltaTime;

            if (_hold > 0f)
            {
                HoldAtStop(dt);
                return;
            }

            Drive();
        }

        /// <summary>Автобус стоит на остановке: пассажиры садятся и уезжают.</summary>
        private void HoldAtStop(float dt)
        {
            _hold -= dt;

            if (!_boarded && _hold <= GameConfig.BusBoardTime)
            {
                _boarded = true;
                if (_currentStop != null) _currentStop.BoardAll(GameConfig.BusRideTime);
            }

            Bus.SetAiInput(-0.8f, 0f, true);

            if (_hold <= 0f)
            {
                _hold = 0f;
                _stopServed = true;
                _currentStop = null;
            }
        }

        /// <summary>Ведёт автобус по маршруту.</summary>
        private void Drive()
        {
            BusLeg leg = _legs[_legIndex];
            Vector3 position = Bus.transform.position;
            float progress = leg.AlongX ? position.x : position.z;

            Vector3 target;
            bool stopAhead = !_stopServed && leg.Stop != null && leg.Stop.HasWaiting && !PassedStop(leg, progress);

            if (stopAhead)
            {
                target = LanePoint(leg, leg.Stop.Along);
                float distance = Distance2D(position, target);

                if (distance < GameConfig.BusStopDistance)
                {
                    // Остановились: зовём пассажиров к двери.
                    _hold = GameConfig.BusStopHold;
                    _boarded = false;
                    _currentStop = leg.Stop;
                    leg.Stop.NotifyBusArrived(DoorPosition(leg));
                    return;
                }

                // Тормозим заранее, чтобы остановиться ровно у остановки.
                float desired = Mathf.Clamp(distance * 0.8f, 0f, GameConfig.BusMaxSpeed);
                float throttle = Mathf.Clamp((desired - Bus.CurrentSpeed) * 0.6f, -1f, 1f);
                Bus.SetAiInput(throttle, SteerTo(target, position), false);
                return;
            }

            target = _atEntry ? LanePoint(leg, leg.Start) : LanePoint(leg, leg.End);
            if (Distance2D(position, target) < GameConfig.BusLaneReach)
            {
                if (_atEntry)
                {
                    _atEntry = false;
                }
                else
                {
                    _legIndex = (_legIndex + 1) % _legs.Count;
                    _atEntry = true;
                    _stopServed = false;
                }
                return;
            }

            float driveThrottle = 1f;
            bool brake = false;

            if (ShouldStopAtLight(leg, position))
            {
                driveThrottle = -0.8f;
                brake = true;
            }
            else if (CarAhead(position))
            {
                driveThrottle = -0.5f;
            }

            Bus.SetAiInput(driveThrottle, SteerTo(target, position), brake);
        }

        /// <summary>Руль: чем больше угол, тем сильнее поворот.</summary>
        private float SteerTo(Vector3 target, Vector3 position)
        {
            Vector3 toTarget = target - position;
            toTarget.y = 0f;
            if (toTarget.sqrMagnitude < 0.01f) return 0f;

            Vector3 forward = Vector3.ProjectOnPlane(Bus.transform.forward, Vector3.up).normalized;
            float angle = Vector3.SignedAngle(forward, toTarget.normalized, Vector3.up);
            return Mathf.Clamp(angle / 25f, -1f, 1f);
        }

        /// <summary>
        /// Проехал ли автобус остановку. Нужно, чтобы не тормозить назад:
        /// с небольшим запасом, иначе автобус может переехать остановку.
        /// </summary>
        private static bool PassedStop(BusLeg leg, float progress)
        {
            float along = leg.Stop.Along;
            return leg.Direction > 0 ? progress > along + 3f : progress < along - 3f;
        }

        /// <summary>Стоит ли автобус на красном сигнале.</summary>
        private bool ShouldStopAtLight(BusLeg leg, Vector3 position)
        {
            if (_lights.Count == 0) return false;

            Vector3 intersection = leg.AlongX
                ? new Vector3(leg.End, 0f, CityLayout.RoadAxes[leg.RoadIndex])
                : new Vector3(CityLayout.RoadAxes[leg.RoadIndex], 0f, leg.End);

            TrafficLightGroup light = FindLight(intersection);
            if (light == null) return false;

            float distance = Distance2D(position, light.transform.position);
            if (distance > 13f || distance < 5.5f) return false;

            return !light.AllowsMovement(leg.RoadIndex);
        }

        /// <summary>Светофор на ближайшем перекрёстке.</summary>
        private TrafficLightGroup FindLight(Vector3 intersection)
        {
            TrafficLightGroup best = null;
            float bestDistance = float.MaxValue;

            foreach (TrafficLightGroup light in _lights)
            {
                if (light == null) continue;
                float distance = (light.transform.position - intersection).sqrMagnitude;
                if (distance >= bestDistance) continue;
                bestDistance = distance;
                best = light;
            }

            return best;
        }

        /// <summary>Есть ли машина прямо перед автобусом в его полосе.</summary>
        private bool CarAhead(Vector3 position)
        {
            if (_traffic == null) return false;

            Vector3 forward = Vector3.ProjectOnPlane(Bus.transform.forward, Vector3.up).normalized;

            foreach (VehicleController other in _traffic.Cars)
            {
                if (other == null || other == Bus) continue;

                Vector3 delta = other.transform.position - position;
                delta.y = 0f;
                float distance = delta.magnitude;
                if (distance > 14f || distance < 0.01f) continue;
                if (Vector3.Dot(delta / distance, forward) < 0.8f) continue;

                Vector3 lateral = delta - forward * Vector3.Dot(delta, forward);
                if (lateral.magnitude * distance <= GameConfig.TrafficLaneCheckWidth) return true;
            }

            return false;
        }

        // ---------------------------------------------------------------- геометрия маршрута

        /// <summary>Точка полосы автобуса на улице.</summary>
        private static Vector3 LanePoint(BusLeg leg, float along)
        {
            float road = CityLayout.RoadAxes[leg.RoadIndex];
            float offset = GameConfig.RoadHalfWidth - GameConfig.RoadLaneOffset;

            return leg.AlongX
                ? new Vector3(along, 0.1f, road + leg.Direction * offset)
                : new Vector3(road + leg.Direction * offset, 0.1f, along);
        }

        /// <summary>Место навеса остановки: тротуар у края дороги.</summary>
        private static Vector3 StopPosition(BusLeg leg, float along)
        {
            float road = CityLayout.RoadAxes[leg.RoadIndex];
            float offset = GameConfig.RoadHalfWidth + GameConfig.BusStopOffset;

            return leg.AlongX
                ? new Vector3(along, 0f, road + leg.Direction * offset)
                : new Vector3(road + leg.Direction * offset, 0f, along);
        }

        /// <summary>Место, где стоит пассажир: у навеста, ближе к дороге.</summary>
        private static Vector3 SlotPosition(BusStop stop, int slot)
        {
            float[] alongOffsets = { 1.2f, -0.9f, 2.3f };
            float[] sideOffsets = { 0.1f, 0.7f, -0.4f };

            float along = stop.Along + alongOffsets[slot % alongOffsets.Length];
            float side = sideOffsets[slot % sideOffsets.Length];

            if (stop.AlongX)
            {
                float road = CityLayout.RoadAxes[stop.RoadIndex];
                float offset = GameConfig.RoadHalfWidth + GameConfig.BusStopOffset - side;
                return new Vector3(along, 0.18f, road + stop.Side * offset);
            }

            float roadZ = CityLayout.RoadAxes[stop.RoadIndex];
            float offsetZ = GameConfig.RoadHalfWidth + GameConfig.BusStopOffset - side;
            return new Vector3(roadZ + stop.Side * offsetZ, 0.18f, along);
        }

        /// <summary>Дверь автобуса со стороны остановки.</summary>
        private Vector3 DoorPosition(BusLeg leg)
        {
            Vector3 position = Bus.transform.position;
            Vector3 forward = Bus.transform.forward;
            Vector3 side = leg.AlongX
                ? new Vector3(0f, 0f, leg.Direction)
                : new Vector3(leg.Direction, 0f, 0f);

            float halfWidth = VehicleCatalog.Bus.Width * 0.5f;
            return position + side * (halfWidth + 0.9f) + forward * (VehicleCatalog.Bus.Length * 0.5f - 2.4f);
        }

        private static float Distance2D(Vector3 a, Vector3 b)
        {
            float dx = a.x - b.x;
            float dz = a.z - b.z;
            return Mathf.Sqrt(dx * dx + dz * dz);
        }
    }
}
