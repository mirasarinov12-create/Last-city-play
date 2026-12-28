using System.Collections.Generic;
using UnityEngine;

namespace LastCity
{
    /// <summary>
    /// Оторванные детали и осколки: они отлетают, крутятся, падают на землю
    /// и через несколько секунд исчезают.
    ///
    /// Поведение перенесено из браузерной версии: деталь летит по своей
    /// траектории, отскакивает от асфальта и замирает на земле.
    /// </summary>
    public class DebrisSystem : MonoBehaviour
    {
        /// <summary>Один кусок: деталь или осколок.</summary>
        private class Piece
        {
            public GameObject Object;
            public Vector3 Velocity;
            public Vector3 Spin;
            public float Age;
            public float Life;
            public float StartScale = 1f;
            public bool Fading;
        }

        /// <summary>Система, которая сейчас работает в сцене.</summary>
        public static DebrisSystem Instance { get; private set; }

        private readonly List<Piece> _pieces = new List<Piece>();

        private void Awake()
        {
            Instance = this;
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        /// <summary>Отправляет деталь в полёт.</summary>
        public void SpawnDebris(GameObject part, Vector3 velocity, Vector3 spin, float life)
        {
            if (part == null) return;

            _pieces.Add(new Piece
            {
                Object = part,
                Velocity = velocity,
                Spin = spin,
                Life = life,
                StartScale = part.transform.localScale.x
            });
        }

        /// <summary>Искры в точке удара: они разлетаются и гаснут.</summary>
        public void SpawnSparks(Vector3 position, int count)
        {
            Material spark = MaterialLibrary.Emissive(new Color(1f, 0.76f, 0.35f), 2.2f);
            Mesh mesh = ProcGeometry.Box(new Vector3(0.09f, 0.09f, 0.09f));

            for (int i = 0; i < count; i++)
            {
                var go = ProcGeometry.Create(mesh, spark, "Spark", transform);
                go.transform.position = position + new Vector3(
                    UnityEngine.Random.Range(-0.25f, 0.25f),
                    UnityEngine.Random.Range(-0.1f, 0.3f),
                    UnityEngine.Random.Range(-0.25f, 0.25f));

                float angle = UnityEngine.Random.Range(0f, Mathf.PI * 2f);
                float speed = UnityEngine.Random.Range(3.5f, 8f);

                _pieces.Add(new Piece
                {
                    Object = go,
                    Velocity = new Vector3(Mathf.Cos(angle) * speed, UnityEngine.Random.Range(2.5f, 6f), Mathf.Sin(angle) * speed),
                    Spin = new Vector3(
                        UnityEngine.Random.Range(-12f, 12f),
                        UnityEngine.Random.Range(-12f, 12f),
                        UnityEngine.Random.Range(-12f, 12f)),
                    Life = GameConfig.SparkLifetime,
                    Fading = true
                });
            }
        }

        /// <summary>Взрыв разбитой машины.</summary>
        public void SpawnExplosion(Vector3 position)
        {
            ExplosionEffect.Create(position, transform);
        }

        private void Update()
        {
            float dt = Time.deltaTime;

            for (int i = _pieces.Count - 1; i >= 0; i--)
            {
                Piece piece = _pieces[i];

                if (piece.Object == null)
                {
                    _pieces.RemoveAt(i);
                    continue;
                }

                piece.Age += dt;
                if (piece.Age >= piece.Life)
                {
                    Destroy(piece.Object);
                    _pieces.RemoveAt(i);
                    continue;
                }

                if (piece.Fading)
                {
                    // Искра уменьшается и гаснет.
                    float k = 1f - piece.Age / piece.Life;
                    piece.Object.transform.localScale = Vector3.one * (piece.StartScale * k);
                    piece.Velocity += Vector3.down * GameConfig.DebrisGravity * dt;
                    piece.Object.transform.position += piece.Velocity * dt;
                    continue;
                }

                piece.Velocity += Vector3.down * GameConfig.DebrisGravity * dt;
                Vector3 position = piece.Object.transform.position + piece.Velocity * dt;

                if (position.y < GameConfig.DebrisGroundHeight)
                {
                    position.y = GameConfig.DebrisGroundHeight;
                    piece.Velocity = new Vector3(
                        piece.Velocity.x * 0.72f,
                        Mathf.Abs(piece.Velocity.y) * 0.2f,
                        piece.Velocity.z * 0.72f);
                    piece.Spin *= 0.65f;

                    // Скорость упала — деталь замирает на земле.
                    if (piece.Velocity.y < 1.1f)
                    {
                        piece.Velocity = new Vector3(piece.Velocity.x * 0.5f, 0f, piece.Velocity.z * 0.5f);
                        piece.Spin *= 0.4f;
                    }
                }

                piece.Object.transform.position = position;
                piece.Object.transform.Rotate(piece.Spin * dt, Space.World);
            }
        }
    }
}
