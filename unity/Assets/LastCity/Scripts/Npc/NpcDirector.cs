using System.Collections.Generic;
using UnityEngine;

namespace LastCity
{
    /// <summary>
    /// Создаёт прохожих и следит за ними. Количество уменьшается на слабых телефонах.
    /// </summary>
    public class NpcDirector : MonoBehaviour
    {
        public List<NpcAgent> Agents { get; } = new List<NpcAgent>();

        /// <summary>Сигнал машины: прохожие рядом реагируют на него.</summary>
        private void OnHorn(Vector3 position, Vector3 direction)
        {
            for (int i = 0; i < Agents.Count; i++)
            {
                NpcAgent agent = Agents[i];
                if (agent == null) continue;
                agent.ReactToHorn(position, direction);
            }
        }

        private void OnEnable()
        {
            GameEvents.Horn += OnHorn;
        }

        private void OnDisable()
        {
            GameEvents.Horn -= OnHorn;
        }

        public void Spawn(int count, int seed)
        {
            var random = new System.Random(seed);

            for (int i = 0; i < count; i++)
            {
                var profile = new NpcProfile
                {
                    Name = NpcCatalog.Names[i % NpcCatalog.Names.Length],
                    Shirt = NpcCatalog.Shirts[i % NpcCatalog.Shirts.Length],
                    Pants = NpcCatalog.Pants[i % NpcCatalog.Pants.Length],
                    Skin = NpcCatalog.Skins[i % NpcCatalog.Skins.Length],
                    Pace = 0.85f + (float)random.NextDouble() * 0.5f,
                    PauseChance = 0.1f + (float)random.NextDouble() * 0.2f
                };

                // Каждый пятый прохожий стоит в группе — так улицы выглядят живее.
                bool isGroup = i % 5 == 4;
                profile.Role = isGroup ? NpcRole.Group : NpcRole.Walker;

                var go = new GameObject("NPC_" + profile.Name);
                go.transform.SetParent(transform, false);

                var agent = go.AddComponent<NpcAgent>();
                agent.Initialize(profile, seed + i * 31);

                if (isGroup)
                {
                    // Ставим в круг у точки тротуара.
                    Vector3 p = agent.transform.position;
                    int group = i / 5;
                    float angle = (group % 3) * 1.1f;
                    Vector3 offset = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * 0.9f;
                    agent.transform.position = p + offset;
                    agent.transform.rotation = Quaternion.Euler(0f, angle * Mathf.Rad2Deg + 90f, 0f);
                }

                Agents.Add(agent);
            }
        }

        /// <summary>
        /// Создаёт пассажира у остановки автобуса. Он стоит и ждёт машину.
        /// </summary>
        public NpcAgent SpawnCommuter(BusStop stop, Vector3 position, float yaw, int seed)
        {
            var profile = new NpcProfile
            {
                Name = NpcCatalog.Names[seed % NpcCatalog.Names.Length],
                Shirt = NpcCatalog.Shirts[seed % NpcCatalog.Shirts.Length],
                Pants = NpcCatalog.Pants[seed % NpcCatalog.Pants.Length],
                Skin = NpcCatalog.Skins[seed % NpcCatalog.Skins.Length],
                Pace = 1f,
                Role = NpcRole.Commuter
            };

            var go = new GameObject("NPC_" + profile.Name);
            go.transform.SetParent(transform, false);

            var agent = go.AddComponent<NpcAgent>();
            agent.InitializeCommuter(profile, stop, position, yaw);

            stop.Waiting.Add(agent);
            Agents.Add(agent);
            return agent;
        }

        /// <summary>Убирает всех прохожих — нужно при смене уровня графики.</summary>
        public void Clear()
        {
            foreach (NpcAgent agent in Agents)
            {
                if (agent == null) continue;
                Destroy(agent.gameObject);
            }

            Agents.Clear();
        }

        /// <summary>Пересоздаёт прохожих с нужным количеством.</summary>
        public void Respawn(int count, int seed)
        {
            Clear();
            Spawn(count, seed);
        }

        /// <summary>Все прохожие в радиусе от точки.</summary>
        public List<NpcAgent> Near(Vector3 position, float radius)
        {
            var result = new List<NpcAgent>();
            foreach (NpcAgent agent in Agents)
            {
                if (agent == null) continue;
                if (Vector3.Distance(agent.transform.position, position) <= radius) result.Add(agent);
            }
            return result;
        }
    }
}
