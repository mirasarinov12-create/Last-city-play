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
        }

        public List<VehicleController> Cars { get; } = new List<VehicleController>();

        /// <summary>Неподвижные машины (например, машина игрока на парковке) — трафик их объезжает.</summary>
        public List<VehicleController> Obstacles { get; } = new List<VehicleController>();

        private readonly List<TrafficAgent> _agents = new List<TrafficAgent>();
        private readonly List<TrafficLightGroup> _lights = new List<TrafficLightGroup>();
        private Transform _parent;

        public void Initialize(Transform parent, CityBuilder city)
        {
            _parent = parent;
            if (city != null) _lights.AddRange(city.TrafficLights);
        }

        /// <summary>Создаёт машины трафика на улицах.</summary>
        public void Spawn(int count, int seed)
        {
            var random = new System.Random(seed);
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
                Vector3 position = Waypoint(agent);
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

        /// <summary>Точка, к которой едет машина.</summary>
        private Vector3 Waypoint(TrafficAgent agent)
        {
            int length = CityLayout.RoadAxes.Length;
            float along = CityLayout.RoadAxes[Mathf.Clamp(agent.NextIndex, 0, length - 1)];

            if (agent.AlongX)
            {
                // Едет вдоль X, дорога задаётся координатой Z.
                return new Vector3(along, 0.1f, CityLayout.RoadAxes[agent.RoadIndex] + agent.Step * LaneOffset);
            }

            // Едет вдоль Z, дорога задаётся координатой X.
            return new Vector3(CityLayout.RoadAxes[agent.RoadIndex] - agent.Step * LaneOffset, 0.1f, along);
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

            float distance = Vector3.Distance(new Vector3(position.x, 0f, position.z),
                                             new Vector3(Waypoint(agent).x, 0f, Waypoint(agent).z));

            if (distance < 6f)
            {
                ChooseNext(agent);
            }

            Vector3 waypoint = Waypoint(agent);
            Vector3 toTarget = waypoint - position;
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

            car.SetAiInput(throttle, steer, brake);
        }

        /// <summary>Выбирает следующий перекрёсток: прямо или поворот.</summary>
        private void ChooseNext(TrafficAgent agent)
        {
            int length = CityLayout.RoadAxes.Length;
            int next = agent.NextIndex + agent.Step;

            if (next < 0 || next >= length)
            {
                // Дорога кончилась — разворачиваемся.
                agent.Step = -agent.Step;
                agent.NextIndex = Mathf.Clamp(agent.NextIndex + agent.Step, 0, length - 1);
                return;
            }

            if (UnityEngine.Random.value >= 0.35f)
            {
                agent.NextIndex = next;
                return;
            }

            // Поворот на поперечную улицу.
            int newStep = UnityEngine.Random.value < 0.5f ? 1 : -1;
            int newNext = next + newStep;
            if (newNext < 0 || newNext >= length)
            {
                newStep = -newStep;
                newNext = next + newStep;
            }
            if (newNext == next)
            {
                agent.NextIndex = next;
                return;
            }

            agent.RoadIndex = next;
            agent.AlongX = !agent.AlongX;
            agent.Step = newStep;
            agent.NextIndex = newNext;
        }

        /// <summary>Светофор на перекрёстке, к которому едет машина.</summary>
        private TrafficLightGroup FindLight(TrafficAgent agent)
        {
            if (_lights.Count == 0) return null;

            float x = agent.AlongX ? CityLayout.RoadAxes[agent.NextIndex] : CityLayout.RoadAxes[agent.RoadIndex];
            float z = agent.AlongX ? CityLayout.RoadAxes[agent.RoadIndex] : CityLayout.RoadAxes[agent.NextIndex];
            Vector3 target = new Vector3(x, 0f, z);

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

            float distance = Vector3.Distance(new Vector3(position.x, 0f, position.z),
                                             new Vector3(light.transform.position.x, 0f, light.transform.position.z));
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

        private static bool IsAhead(VehicleController other, Vector3 position, Vector3 forward)
        {
            Vector3 delta = other.transform.position - position;
            delta.y = 0f;
            float distance = delta.magnitude;
            if (distance > 14f || distance < 0.01f) return false;
            return Vector3.Dot(delta.normalized, forward) >= 0.75f;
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
