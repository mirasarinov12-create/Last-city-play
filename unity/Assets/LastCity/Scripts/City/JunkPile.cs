using System.Collections.Generic;
using UnityEngine;

namespace LastCity
{
    /// <summary>
    /// Куча хлама в промзоне. В неё можно въехать на машине — она разлетается,
    /// и части улетают как осколки.
    /// </summary>
    public class JunkPile : MonoBehaviour
    {
        private static readonly Color WoodColor = new Color(0.40f, 0.30f, 0.18f);
        private static readonly Color RustColor = new Color(0.44f, 0.26f, 0.16f);
        private static readonly Color TireColor = new Color(0.11f, 0.11f, 0.12f);

        /// <summary>Части кучи: ящики, бочки, покрышки.</summary>
        private readonly List<GameObject> _parts = new List<GameObject>();

        /// <summary>Разлетелась ли куча уже — второй раз по тем же местам не бьём.</summary>
        public bool Scattered { get; private set; }

        /// <summary>Сила удара, с которой кучу разбили.</summary>
        public float Impact { get; private set; }

        /// <summary>
        /// Городское событие, которое закрывается этой кучей (если есть).
        /// </summary>
        public CityEventSystem EventSystem;

        /// <summary>Описание события, которое закрывает эта куча.</summary>
        public CityEventDefinition Definition;

        /// <summary>Собирает кучу из частей.</summary>
        public void Build(IEnumerable<GameObject> parts)
        {
            _parts.Clear();
            foreach (GameObject part in parts)
            {
                if (part != null) _parts.Add(part);
            }
        }

        /// <summary>
        /// Создаёт кучу хлама: ящики, бочки и покрышки вокруг точки.
        /// Возвращает объект с общим коллайдером — вся куча разлетается одним ударом.
        /// </summary>
        public static JunkPile Create(Transform parent, Vector3 localPosition, System.Random random, int count)
        {
            var host = new GameObject("JunkPile");
            host.transform.SetParent(parent, false);
            host.transform.localPosition = localPosition;

            var pile = host.AddComponent<JunkPile>();

            var parts = new List<GameObject>();
            for (int i = 0; i < count; i++)
            {
                float x = ((float)random.NextDouble() * 2.0 - 1.0) * 1.3f;
                float z = ((float)random.NextDouble() * 2.0 - 1.0) * 1.3f;
                float y = 0.35f + (float)random.NextDouble() * 0.35f;

                parts.Add(CreatePart(i, x, y, z, host.transform, random));
            }

            BoxCollider collider = host.AddComponent<BoxCollider>();
            collider.size = new Vector3(3.6f, 1.6f, 3.6f);
            collider.center = new Vector3(0f, 0.8f, 0f);

            pile.Build(parts);
            return pile;
        }

        /// <summary>Одна деталь хлама: ящик, бочка или покрышка.</summary>
        private static GameObject CreatePart(int index, float x, float y, float z, Transform parent, System.Random random)
        {
            int kind = index % 3;

            if (kind == 0)
            {
                GameObject crate = ProcGeometry.Create(
                    ProcGeometry.Box(new Vector3(0.9f, 0.7f, 0.9f)),
                    MaterialLibrary.Solid(WoodColor, 0.1f), "JunkCrate", parent);
                crate.transform.localPosition = new Vector3(x, y, z);
                crate.transform.localRotation = Quaternion.Euler(0f, (float)random.NextDouble() * 360f, 0f);
                return crate;
            }

            if (kind == 1)
            {
                GameObject barrel = ProcGeometry.Create(
                    ProcGeometry.Cylinder(0.42f, 1.0f, 12, false),
                    MaterialLibrary.Solid(RustColor, 0.2f, 0.3f), "JunkBarrel", parent);
                barrel.transform.localPosition = new Vector3(x, y, z);
                return barrel;
            }

            GameObject tire = ProcGeometry.Create(
                ProcGeometry.Cylinder(0.55f, 0.35f, 14, false),
                MaterialLibrary.Solid(TireColor, 0.15f), "JunkTire", parent);
            tire.transform.localPosition = new Vector3(x, 0.2f, z);
            tire.transform.localRotation = Quaternion.Euler(90f, (float)random.NextDouble() * 360f, 0f);
            return tire;
        }

        private void OnCollisionEnter(Collision collision)
        {
            if (Scattered) return;

            VehicleController vehicle = collision.gameObject.GetComponent<VehicleController>();
            if (vehicle == null) vehicle = collision.gameObject.GetComponentInParent<VehicleController>();
            if (vehicle == null) return;

            // Мусор не разлетается от лёгкого касания.
            float speed = Mathf.Abs(vehicle.CurrentSpeed);
            if (speed < 4f) return;

            Scatter(collision, speed);
        }

        /// <summary>Разбрасывает части кучи и убирает её с дороги.</summary>
        private void Scatter(Collision collision, float speed)
        {
            Scattered = true;
            Impact = speed;

            Vector3 point = collision.contactCount > 0 ? collision.GetContact(0).point : transform.position;
            Vector3 push = collision.relativeVelocity.normalized;
            if (push.sqrMagnitude < 0.001f) push = transform.forward;

            DebrisSystem debris = UnityCompat.FindFirst<DebrisSystem>();

            for (int i = 0; i < _parts.Count; i++)
            {
                GameObject part = _parts[i];
                if (part == null) continue;

                // Части перестают быть частью кучи и улетают в свободном мире.
                part.transform.SetParent(null, true);

                Vector3 direction = (push + Vector3.up * 0.9f).normalized;
                float scatter = 1.6f + speed * 0.28f;
                Vector3 velocity = direction * scatter +
                                   new Vector3(Random.Range(-1f, 1f), Random.Range(0.4f, 1.4f), Random.Range(-1f, 1f)) * 1.8f;

                if (debris != null)
                {
                    debris.SpawnDebris(part, velocity,
                        new Vector3(Random.Range(-9f, 9f), Random.Range(-9f, 9f), Random.Range(-9f, 9f)),
                        GameConfig.DebrisLifetime);
                }
                else
                {
                    Destroy(part);
                }
            }

            _parts.Clear();

            // Куча больше не мешает проезду.
            BoxCollider collider = GetComponent<BoxCollider>();
            if (collider != null) collider.enabled = false;

            if (AudioSystem.Instance != null) AudioSystem.Instance.PlayImpact(point, speed);
            GameEvents.RaiseMessage("Хлам разлетелся!");

            // Если куча была частью городского события — событие выполнено.
            if (EventSystem != null && Definition != null) EventSystem.Complete(Definition);
        }
    }
}
