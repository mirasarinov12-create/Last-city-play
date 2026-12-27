using System.Collections.Generic;
using UnityEngine;

namespace LastCity
{
    /// <summary>
    /// Трафик: машины ездят по улицам, останавливаются на светофорах и не врезаются друг в друга.
    /// Дорожная сеть простая — сетка улиц, поэтому навигация получается лёгкой.
    /// </summary>
    public class TrafficSystem : MonoBehaviour
    {
        /// <summary>Что делает машина сейчас.</summary>
        private enum TrafficPhase
        {
            /// <summary>Едет по своей полосе к перекрёстку.</summary>
            Approach,

            /// <summary>Проезжает через перекрёсток на новую улицу.</summary>
            Turning
        }

        /// <summary>Состояние одной машины трафика.</summary>
        private class TrafficAgent
        {
            public VehicleController Car;

            /// <summary>Едет вдоль оси X (тогда дорога задаётся координатой Z).</summary>
            public bool AlongX = true;

            /// <summary>Индекс дороги, по которой едет машина.</summary>
            public int RoadIndex;

            /// <summary>Индекс следующего перекрёстка на пути.</summary>
            public int NextIndex;

            /// <summary>Направление движения: +1 или -1.</summary>
            public int Step = 1;

            /// <summary>Текущая фаза движения.</summary>
            public TrafficPhase Phase = TrafficPhase.Approach;

            /// <summary>Решено ли, будет ли поворот на текущем перекрёстке.</summary>
            public bool TurnDecided;

            /// <summary>Планируется ли поворот на текущем перекрёстке.</summary>
            public bool WillTurn;
        }

        public List<VehicleController> Cars { get; } = new List<VehicleController>();

        /// <summary>Неподвижные машины (например, машина игрока на парковке) — трафик их объезжает.</summary>
        public List<VehicleController> Obstacles { get; } = new List<VehicleController>();

        private readonly List<TrafficAgent> _agents = new List<TrafficAgent>();
        private readonly List<TrafficLightGroup> _lights = new List<TrafficLightGroup>();
        private Transform _parent;

        /// <summary>Свой генератор случайностей: трафик повторяется одинаково при одном seed.</summary>
        private System.Random _random = new System.Random(0);

        public void Initialize(Transform parent, CityBuilder city)
        {
            _parent = parent;
            if (city != null) _lights.AddRange(city.TrafficLights);
        }

        /// <summary>Убирает все машины трафика — нужно при смене уровня графики.</summary>
        public void Clear()
        {
            foreach (TrafficAgent agent in _agents)
            {
                if (agent == null || agent.Car == null) continue;
                Destroy(agent.Car.gameObject);
            }

            _agents.Clear();
            Cars.Clear();
        }

        /// <summary>Пересоздаёт трафик с нужным количеством машин.</summary>
        public void Respawn(int count, int seed)
        {
            Clear();
            Spawn(count, seed);
        }

        /// <summary>Создаёт машины трафика на улицах.</summary>
        public void Spawn(int count, int seed)
        {
            var random = new System.Random(seed);
            _random = new System.Random(seed + 7919);
            int length = CityLayout.RoadAxes.Length;

            for (int i = 0; i < count; i++)
            {
                VehicleDefinition definition = VehicleCatalog.Get(i % 5 == 0 ? 5 : (i % 3 == 0 ? 2 : 0));
                GameObject go = VehicleFactory.Create(definition, _parent);
                go.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);

                var controller = go.AddComponent<VehicleController>();
                controller.Definition = definition;
                controller.IsAiDriven = true;

                var collider = go.AddComponent<BoxCollider>();
                collider.size = new Vector3(definition.Width, definition.Height, definition.Length);
                collider.center = new Vector3(0f, definition.Height * 0.5f, 0f);

                var agent = new TrafficAgent
                {
                    Car = controller,
                    AlongX = random.Next(2) == 0,
                    RoadIndex = random.Next(length),
                    Step = random.Next(2) == 0 ? 1 : -1,
                    NextIndex = 0
                };

                agent.NextIndex = agent.Step > 0 ? 0 : length - 1;
                Vector3 position = LaneWaypoint(agent);
                Vector3 forward = agent.AlongX
                    ? new Vector3(agent.Step, 0f, 0f)
                    : new Vector3(0f, 0f, agent.Step);

                agent.Car.transform.SetPositionAndRotation(position, Quaternion.LookRotation(forward, Vector3.up));

                _agents.Add(agent);
                Cars.Add(controller);
            }
        }

        /// <summary>Смещение от центра дороги к правой полосе.</summary>
        private static float LaneOffset => GameConfig.RoadHalfWidth - 2.4f;

        /// <summary>Центр перекрёстка, к которому едет машина.</summary>
        private static Vector3 IntersectionPoint(TrafficAgent agent)
        {
            float along = CityLayout.RoadAxes[Mathf.Clamp(agent.NextIndex, 0, CityLayout.RoadAxes.Length - 1)];
            float road = CityLayout.RoadAxes[Mathf.Clamp(agent.RoadIndex, 0, CityLayout.RoadAxes.Length - 1)];

            return agent.AlongX ? new Vector3(along, 0.1f, road) : new Vector3(road, 0.1f, along);
        }

        /// <summary>Точка, к которой едет машина: та же точка, но в её полосе.</summary>
        private static Vector3 LaneWaypoint(TrafficAgent agent)
        {
            float along = CityLayout.RoadAxes[Mathf.Clamp(agent.NextIndex, 0, CityLayout.RoadAxes.Length - 1)];
            float road = CityLayout.RoadAxes[Mathf.Clamp(agent.RoadIndex, 0, CityLayout.RoadAxes.Length - 1)];

            if (agent.AlongX)
            {
                // Едет вдоль X, дорога задаётся координатой Z.
                return new Vector3(along, 0.1f, road + agent.Step * LaneOffset);
            }

            // Едет вдоль Z, дорога задаётся координатой X.
            return new Vector3(road - agent.Step * LaneOffset, 0.1f, along);
        }

        private void Update()
        {
            foreach (TrafficAgent agent in _agents)
            {
                if (agent.Car == null) continue;
                if (agent.Car.IsPlayerControlled) continue;

                Drive(agent);
            }
        }

        private void Drive(TrafficAgent agent)
        {
            VehicleController car = agent.Car;
            Vector3 position = car.transform.position;

            Vector3 intersection = IntersectionPoint(agent);

            if (agent.Phase == TrafficPhase.Approach)
            {
                // Решение о повороте принимается заранее, но сам поворот
                // выполняется в центре перекрёстка — так машина не срезает угол.
                if (!agent.TurnDecided && Distance2D(position, intersection) < GameConfig.TrafficTurnDecisionDistance)
                {
                    agent.TurnDecided = true;
                    agent.WillTurn = _random.NextDouble() < GameConfig.TrafficTurnChance;
                }

                if (agent.WillTurn)
                {
                    agent.Phase = TrafficPhase.Turning;
                }
                else
                {
                    Vector3 lane = LaneWaypoint(agent);
                    if (Distance2D(position, lane) < GameConfig.TrafficLaneReachDistance)
                    {
                        AdvanceStraight(agent);
                    }
                }
            }

            Vector3 target;
            if (agent.Phase == TrafficPhase.Turning)
            {
                target = intersection;

                bool passed = Vector3.Dot(intersection - position, car.transform.forward) < 0f;
                if (passed || Distance2D(position, intersection) < GameConfig.RoadHalfWidth)
                {
                    ApplyTurn(agent);
                    target = LaneWaypoint(agent);
                }
            }
            else
            {
                target = LaneWaypoint(agent);
            }

            Vector3 toTarget = target - position;
            toTarget.y = 0f;
            if (toTarget.sqrMagnitude < 0.01f) return;

            Vector3 forward = Vector3.ProjectOnPlane(car.transform.forward, Vector3.up).normalized;
            float angle = Vector3.SignedAngle(forward, toTarget.normalized, Vector3.up);
            float steer = Mathf.Clamp(angle / 25f, -1f, 1f);

            float throttle = 1f;
            bool brake = false;

            if (ShouldStopAtLight(agent, position))
            {
                throttle = -0.8f;
                brake = true;
            }
            else if (CarAhead(car, position, forward))
            {
                throttle = -0.5f;
            }
            else if (Mathf.Abs(angle) > 55f)
            {
                throttle = 0.35f;
            }
            else if (Mathf.Abs(angle) > 110f)
            {
                // Разворот на тупике улицы — едем почти на месте.
                throttle = 0.2f;
            }

            car.SetAiInput(throttle, steer, brake);
        }

        /// <summary>Продолжает движение по той же улице.</summary>
        private void AdvanceStraight(TrafficAgent agent)
        {
            int length = CityLayout.RoadAxes.Length;
            int next = agent.NextIndex + agent.Step;

            if (next < 0 || next >= length)
            {
                // Дорога кончилась — разворачиваемся.
                agent.Step = -agent.Step;
                agent.NextIndex = Mathf.Clamp(agent.NextIndex + agent.Step, 0, length - 1);
                agent.TurnDecided = false;
                agent.WillTurn = false;
                return;
            }

            agent.NextIndex = next;
            agent.TurnDecided = false;
            agent.WillTurn = false;
        }

        /// <summary>Поворачивает на поперечную улицу.</summary>
        private void ApplyTurn(TrafficAgent agent)
        {
            int length = CityLayout.RoadAxes.Length;

            int oldRoad = agent.RoadIndex;
            int oldNext = agent.NextIndex;

            int newStep = _random.Next(2) == 0 ? 1 : -1;
            int newNext = oldRoad + newStep;
            if (newNext < 0 || newNext >= length)
            {
                newStep = -newStep;
                newNext = oldRoad + newStep;
            }

            // Новая дорога — та, которую машина пересекала.
            agent.RoadIndex = oldNext;
            agent.AlongX = !agent.AlongX;
            agent.Step = newStep;
            agent.NextIndex = Mathf.Clamp(newNext, 0, length - 1);
            agent.Phase = TrafficPhase.Approach;
            agent.TurnDecided = false;
            agent.WillTurn = false;
        }

        /// <summary>Светофор на перекрёстке, к которому едет машина.</summary>
        private TrafficLightGroup FindLight(TrafficAgent agent)
        {
            if (_lights.Count == 0) return null;

            Vector3 target = IntersectionPoint(agent);

            TrafficLightGroup best = null;
            float bestDistance = float.MaxValue;
            foreach (TrafficLightGroup light in _lights)
            {
                if (light == null) continue;
                float distance = (light.transform.position - target).sqrMagnitude;
                if (distance >= bestDistance) continue;
                bestDistance = distance;
                best = light;
            }

            return best;
        }

        private bool ShouldStopAtLight(TrafficAgent agent, Vector3 position)
        {
            TrafficLightGroup light = FindLight(agent);
            if (light == null) return false;

            float distance = Distance2D(position, light.transform.position);
            if (distance > 13f || distance < 5.5f) return false;

            // Дорога, по которой едет машина, — это RoadIndex.
            return !light.AllowsMovement(agent.RoadIndex);
        }

        private bool CarAhead(VehicleController car, Vector3 position, Vector3 forward)
        {
            foreach (VehicleController other in Cars)
            {
                if (other == null || other == car) continue;
                if (IsAhead(other, position, forward)) return true;
            }

            foreach (VehicleController other in Obstacles)
            {
                if (other == null || other == car) continue;
                if (IsAhead(other, position, forward)) return true;
            }

            return false;
        }

        /// <summary>
        /// Машина считается «впереди», только если она в той же полосе:
        /// иначе трафик реагировал бы на встречные машины и соседние улицы.
        /// </summary>
        private static bool IsAhead(VehicleController other, Vector3 position, Vector3 forward)
        {
            Vector3 delta = other.transform.position - position;
            delta.y = 0f;
            float distance = delta.magnitude;
            if (distance > 14f || distance < 0.01f) return false;

            Vector3 direction = delta / distance;
            if (Vector3.Dot(direction, forward) < 0.75f) return false;

            if (!CityLayout.IsOnRoad(other.transform.position)) return false;

            // Боковое отклонение в метрах: попутная машина в соседней полосе не мешает.
            Vector3 lateral = direction - forward * Vector3.Dot(direction, forward);
            return lateral.magnitude * distance <= GameConfig.TrafficLaneCheckWidth;
        }

        private static float Distance2D(Vector3 a, Vector3 b)
        {
            float dx = a.x - b.x;
            float dz = a.z - b.z;
            return Mathf.Sqrt(dx * dx + dz * dz);
        }

        /// <summary>Возвращает машину в ряд — после угона или перезагрузки.</summary>
        public void Release(VehicleController car)
        {
            foreach (TrafficAgent agent in _agents)
            {
                if (agent.Car != car) continue;
                agent.Car = null;
            }
            Cars.Remove(car);
        }
    }
}
