using System.Collections.Generic;
using UnityEngine;

namespace LastCity
{
    /// <summary>Режим погоды. Набор и порядок — как в браузерной версии.</summary>
    public enum WeatherMode
    {
        /// <summary>Погода меняется сама: дождь то идёт, то нет.</summary>
        Changing = 0,

        /// <summary>Ясно.</summary>
        Clear = 1,

        /// <summary>Дождь.</summary>
        Rain = 2,

        /// <summary>Облачно: солнце тускнеет, но дождя нет.</summary>
        Cloudy = 3
    }

    /// <summary>
    /// Погода в городе: дождь, мокрый блестящий асфальт, туман и вспышки молний.
    ///
    /// Режимы и условия перенесены из браузерной версии: четыре режима,
    /// в режиме «меняется» дождь идёт примерно треть времени, асфальт
    /// темнеет и становится гладким, солнце тускнеет, а туман становится ближе.
    /// </summary>
    public class WeatherSystem : MonoBehaviour
    {
        /// <summary>Текущий режим погоды.</summary>
        public WeatherMode Mode = WeatherMode.Changing;

        /// <summary>Насколько всё мокрое: 0 — сухо, 1 — ливень.</summary>
        public float Wetness { get; private set; }

        private GameClock _clock;
        private CityBuilder _city;
        private Camera _camera;

        private GameObject _rainObject;
        private Mesh _rainMesh;
        private readonly List<Vector3> _vertices = new List<Vector3>();
        private readonly List<Vector3> _normals = new List<Vector3>();
        private readonly List<Vector2> _uvs = new List<Vector2>();
        private readonly List<int> _triangles = new List<int>();

        private Vector3[] _drops;
        private float[] _speeds;

        private float _cycleTime;
        private float _flashTimer = 8f;
        private float _flash;
        private bool _built;
        private Color _roadBaseColor;
        private bool _roadColorSaved;

        /// <summary>Человеческое название режима.</summary>
        public static string Label(WeatherMode mode)
        {
            switch (mode)
            {
                case WeatherMode.Clear: return "ясно";
                case WeatherMode.Rain: return "дождь";
                case WeatherMode.Cloudy: return "облачно";
                default: return "меняется";
            }
        }

        /// <summary>Следующий режим по кругу — так переключать удобнее на телефоне.</summary>
        public static WeatherMode Next(WeatherMode mode)
        {
            switch (mode)
            {
                case WeatherMode.Changing: return WeatherMode.Clear;
                case WeatherMode.Clear: return WeatherMode.Rain;
                case WeatherMode.Rain: return WeatherMode.Cloudy;
                default: return WeatherMode.Changing;
            }
        }

        public void Initialize(GameClock clock, CityBuilder city)
        {
            _clock = clock;
            _city = city;
        }

        private void Awake()
        {
            if (_built) return;
            _built = true;

            int count = Mathf.Max(20, GameConfig.RainDropCount);
            _drops = new Vector3[count];
            _speeds = new float[count];

            for (int i = 0; i < count; i++)
            {
                _drops[i] = new Vector3(
                    UnityEngine.Random.Range(-GameConfig.RainArea, GameConfig.RainArea),
                    UnityEngine.Random.Range(0f, GameConfig.RainHeight),
                    UnityEngine.Random.Range(-GameConfig.RainArea, GameConfig.RainArea));
                _speeds[i] = UnityEngine.Random.Range(GameConfig.RainFallSpeed * 0.8f, GameConfig.RainFallSpeed * 1.2f);
            }

            for (int i = 0; i < count; i++)
            {
                _vertices.Add(Vector3.zero);
                _vertices.Add(Vector3.zero);
                _vertices.Add(Vector3.zero);
                _vertices.Add(Vector3.zero);

                _normals.Add(Vector3.up);
                _normals.Add(Vector3.up);
                _normals.Add(Vector3.up);
                _normals.Add(Vector3.up);

                _uvs.Add(new Vector2(0f, 0f));
                _uvs.Add(new Vector2(1f, 0f));
                _uvs.Add(new Vector2(1f, 1f));
                _uvs.Add(new Vector2(0f, 1f));

                int v = i * 4;
                _triangles.Add(v);
                _triangles.Add(v + 1);
                _triangles.Add(v + 2);
                _triangles.Add(v);
                _triangles.Add(v + 2);
                _triangles.Add(v + 3);
            }

            _rainMesh = new Mesh { name = "RainMesh" };
            _rainMesh.MarkDynamic();
            _rainMesh.SetVertices(_vertices);
            _rainMesh.SetNormals(_normals);
            _rainMesh.SetUVs(0, _uvs);
            _rainMesh.SetTriangles(_triangles, 0);

            _rainObject = new GameObject("Rain");
            _rainObject.transform.SetParent(transform, false);
            _rainObject.AddComponent<MeshFilter>().sharedMesh = _rainMesh;
            _rainObject.AddComponent<MeshRenderer>().sharedMaterial =
                MaterialLibrary.Marker(new Color(0.67f, 0.77f, 0.91f), 0.5f);
            _rainObject.SetActive(false);
        }

        private void Update()
        {
            float dt = Time.deltaTime;

            UpdateWetness(dt);
            ApplyToCity(dt);
            UpdateRain(dt);
        }

        /// <summary>
        /// Насколько мокро: промокает и высыхает плавно, а не рывком.
        /// </summary>
        private void UpdateWetness(float dt)
        {
            if (Mode == WeatherMode.Changing)
            {
                _cycleTime += dt;
                float phase = _cycleTime % GameConfig.WeatherCycle;
                bool raining = phase > GameConfig.WeatherCycle * (1f - GameConfig.WeatherRainShare);
                Wetness = Mathf.MoveTowards(Wetness, raining ? 1f : 0f, GameConfig.WeatherWetSpeed * dt);
            }
            else
            {
                Wetness = Mathf.MoveTowards(Wetness, Mode == WeatherMode.Rain ? 1f : 0f, GameConfig.WeatherWetSpeed * dt);
            }
        }

        /// <summary>
        /// Погода меняет свет, туман и вид асфальта.
        /// </summary>
        private void ApplyToCity(float dt)
        {
            float dim = 0.6f * Mathf.Max(Wetness, Mode == WeatherMode.Cloudy ? 0.75f : 0f);

            if (_clock != null)
            {
                _clock.WeatherDim = dim;
                _clock.Flash = UpdateFlash(dt);
            }

            // Шум дождя: чем сильнее дождь, тем громче.
            if (AudioSystem.Instance != null) AudioSystem.Instance.SetRain(Wetness);

            // Туман в дождь становится ближе — дальние дома пропадают.
            RenderSettings.fogStartDistance = Mathf.Max(8f, GraphicsQuality.FogStartDistance - 50f * Wetness);
            RenderSettings.fogEndDistance = Mathf.Max(20f, GraphicsQuality.FogEndDistance - 140f * Wetness);

            // Асфальт темнеет и становится гладким: мокрый асфальт блестит.
            if (_city != null && _city.RoadMaterial != null)
            {
                Material road = _city.RoadMaterial;

                if (!_roadColorSaved)
                {
                    _roadBaseColor = road.color;
                    _roadColorSaved = true;
                }

                if (road.HasProperty("_Smoothness")) road.SetFloat("_Smoothness", Mathf.Lerp(0.12f, 0.85f, Wetness));
                if (road.HasProperty("_Metallic")) road.SetFloat("_Metallic", 0.55f * Wetness);

                road.color = new Color(
                    _roadBaseColor.r * Mathf.Lerp(1f, 0.75f, Wetness),
                    _roadBaseColor.g * Mathf.Lerp(1f, 0.78f, Wetness),
                    _roadBaseColor.b * Mathf.Lerp(1f, 0.85f, Wetness),
                    _roadBaseColor.a);
            }
        }

        /// <summary>Вспышка молнии: короткая и редкая.</summary>
        private float UpdateFlash(float dt)
        {
            if (Mode != WeatherMode.Rain)
            {
                _flash = Mathf.MoveTowards(_flash, 0f, dt * 6f);
                return _flash;
            }

            _flashTimer -= dt;
            if (_flashTimer <= 0f)
            {
                _flashTimer = UnityEngine.Random.Range(6f, 18f);
                _flash = 1f;

                if (AudioSystem.Instance != null) AudioSystem.Instance.PlayThunder();
            }

            _flash = Mathf.MoveTowards(_flash, 0f, dt * 6f);
            return _flash * 0.8f;
        }

        /// <summary>
        /// Дождь: капли падают вокруг камеры. Это одна сетка — так дождь
        /// не съедает память телефона.
        /// </summary>
        private void UpdateRain(float dt)
        {
            if (_rainObject == null || _drops == null) return;

            bool show = Wetness > 0.05f;
            if (_rainObject.activeSelf != show) _rainObject.SetActive(show);
            if (!show) return;

            if (_camera == null) _camera = Camera.main;
            Vector3 cameraPosition = _camera != null ? _camera.transform.position : transform.position;
            Vector3 center = cameraPosition;

            float fall = GameConfig.RainFallSpeed + Wetness * 6f;
            float area = GameConfig.RainArea;

            for (int i = 0; i < _drops.Length; i++)
            {
                Vector3 drop = _drops[i];
                drop.y -= fall * dt;

                // Дождь всегда идёт вокруг игрока: ушедшие капли возвращаются.
                if (drop.y < 0f)
                {
                    drop = new Vector3(
                        center.x + UnityEngine.Random.Range(-area, area),
                        GameConfig.RainHeight + UnityEngine.Random.Range(0f, 4f),
                        center.z + UnityEngine.Random.Range(-area, area));
                }
                else if (Mathf.Abs(drop.x - center.x) > area || Mathf.Abs(drop.z - center.z) > area)
                {
                    drop.x = center.x + UnityEngine.Random.Range(-area, area);
                    drop.z = center.z + UnityEngine.Random.Range(-area, area);
                }

                _drops[i] = drop;

                // Полоса дождя всегда повёрнута к камере — иначе её не видно.
                Vector3 toCamera = cameraPosition - drop;
                toCamera.y = 0f;
                if (toCamera.sqrMagnitude < 0.001f) toCamera = Vector3.forward;
                toCamera.Normalize();

                Vector3 width = Vector3.Cross(Vector3.up, toCamera).normalized * GameConfig.RainStreakWidth;
                Vector3 length = Vector3.up * GameConfig.RainStreakLength;

                int v = i * 4;
                _vertices[v] = drop - width;
                _vertices[v + 1] = drop + width;
                _vertices[v + 2] = drop + length + width;
                _vertices[v + 3] = drop + length - width;

                _normals[v] = toCamera;
                _normals[v + 1] = toCamera;
                _normals[v + 2] = toCamera;
                _normals[v + 3] = toCamera;
            }

            _rainMesh.SetVertices(_vertices);
            _rainMesh.SetNormals(_normals);
            _rainMesh.bounds = new Bounds(center, new Vector3(GameConfig.RainArea * 2.4f, GameConfig.RainHeight * 2f, GameConfig.RainArea * 2.4f));
        }
    }
}
