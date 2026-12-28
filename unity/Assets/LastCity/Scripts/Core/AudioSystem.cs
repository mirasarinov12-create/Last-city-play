using UnityEngine;

namespace LastCity
{
    /// <summary>
    /// Звук в игре.
    ///
    /// Все звуки делаются кодом прямо при запуске: в проекте нет ни одного
    /// звукового файла, поэтому их нельзя потерять при переносе проекта
    /// и не нужно искать в архивах. Набор звуков перенесён из браузерной
    /// версии: сигнал, щелчок, удар, взрыв и гром.
    /// </summary>
    public class AudioSystem : MonoBehaviour
    {
        /// <summary>Система звука, которая сейчас работает в сцене.</summary>
        public static AudioSystem Instance { get; private set; }

        /// <summary>Включён ли звук (переключатель в меню).</summary>
        public bool SoundEnabled = true;

        private AudioSource _ui;
        private AudioSource _world;
        private AudioSource _engine;
        private AudioSource _rain;
        private AudioSource _city;
        private AudioSource _siren;

        private float _birdTimer;
        private float _sirenTimer;
        private bool _sirenHigh;
        private bool _inVehicle;

        // Кэш: искать объекты каждый кадр дорого.
        private GameState _state;
        private PlayerInteractor _interactor;
        private PoliceSystem _police;

        private AudioClip _horn;
        private AudioClip _click;
        private AudioClip _impact;
        private AudioClip _explosion;
        private AudioClip _thunder;
        private AudioClip _bird;
        private AudioClip _sirenHigh;
        private AudioClip _sirenLow;

        private void Awake()
        {
            Instance = this;

            _horn = Build("Horn", HornSamples());
            _click = Build("Click", Tone(1800, 880f, 0.35f, 6f));
            _impact = Build("Impact", Noise(9000, 0.8f, 7f, 7));
            _explosion = Build("Explosion", ExplosionSamples());
            _thunder = Build("Thunder", ThunderSamples());
            _bird = Build("Bird", BirdSamples());
            _sirenHigh = Build("SirenHigh", Tone(6000, 780f, 0.25f, 2.2f));
            _sirenLow = Build("SirenLow", Tone(6000, 620f, 0.25f, 2.2f));

            _ui = CreateSource("UI", false);
            _world = CreateSource("World", true);
            _engine = CreateSource("Engine", false);
            _engine.clip = Build("EngineLoop", EngineSamples(), true);
            _engine.loop = true;
            _engine.volume = 0f;
            _engine.Play();

            _rain = CreateSource("Rain", false);
            _rain.clip = Build("RainLoop", RainSamples(), true);
            _rain.loop = true;
            _rain.volume = 0f;
            _rain.Play();

            // Фон города: тихий гул, который есть всегда.
            _city = CreateSource("CityBed", false);
            _city.clip = Build("CityBedLoop", CityBedSamples(), true);
            _city.loop = true;
            _city.volume = 0f;
            _city.Play();

            // Сирена полиции: два чередующихся тона.
            _siren = CreateSource("Siren", true);
            _siren.clip = _sirenHigh;
            _siren.volume = 0f;
            _siren.minDistance = 20f;
            _siren.maxDistance = 140f;

            GameEvents.Horn += OnHorn;
            GameEvents.VehicleStateChanged += OnVehicleStateChanged;
        }

        private void OnDestroy()
        {
            GameEvents.Horn -= OnHorn;
            GameEvents.VehicleStateChanged -= OnVehicleStateChanged;
            if (Instance == this) Instance = null;
        }

        /// <summary>Создаёт источник звука.</summary>
        private AudioSource CreateSource(string name, bool spatial)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);

            var source = go.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.spatialBlend = spatial ? 1f : 0f;
            source.rolloffMode = AudioRolloffMode.Linear;
            source.minDistance = 8f;
            source.maxDistance = 90f;
            return source;
        }

        // ---------------------------------------------------------------- звуки

        /// <summary>Сигнал: две ноты, как у настоящей машины.</summary>
        public void PlayHorn()
        {
            if (!SoundEnabled || _horn == null) return;
            _ui.PlayOneShot(_horn, 0.8f);
        }

        /// <summary>Щелчок интерфейса.</summary>
        public void PlayClick()
        {
            if (!SoundEnabled || _click == null) return;
            _ui.PlayOneShot(_click, 0.5f);
        }

        /// <summary>Удар: чем сильнее, тем громче.</summary>
        public void PlayImpact(Vector3 position, float strength)
        {
            if (!SoundEnabled || _impact == null) return;

            _world.transform.position = position;
            _world.PlayOneShot(_impact, Mathf.Clamp(strength / 12f, 0.15f, 1f));
        }

        /// <summary>Взрыв.</summary>
        public void PlayExplosion(Vector3 position)
        {
            if (!SoundEnabled || _explosion == null) return;

            _world.transform.position = position;
            _world.PlayOneShot(_explosion, 1f);
        }

        /// <summary>Гром.</summary>
        public void PlayThunder()
        {
            if (!SoundEnabled || _thunder == null) return;
            _ui.PlayOneShot(_thunder, 0.7f);
        }

        /// <summary>
        /// Звук двигателя машины игрока: тон и громкость зависят от скорости.
        /// </summary>
        public void SetEngine(float speed, float maxSpeed)
        {
            if (_engine == null) return;

            if (!SoundEnabled || maxSpeed <= 0.1f)
            {
                _engine.volume = 0f;
                return;
            }

            float ratio = Mathf.Clamp01(Mathf.Abs(speed) / maxSpeed);
            _engine.pitch = 0.75f + ratio * 0.9f;
            _engine.volume = Mathf.Lerp(0.06f, 0.22f, ratio);
        }

        /// <summary>Шум дождя: чем сильнее дождь, тем громче.</summary>
        public void SetRain(float wetness)
        {
            if (_rain == null) return;

            if (!SoundEnabled)
            {
                _rain.volume = 0f;
                return;
            }

            _rain.volume = Mathf.Clamp01(wetness) * 0.3f;
        }

        private void Update()
        {
            float dt = Time.deltaTime;

            // Фон города играет всегда, пока звук включён.
            if (_city != null)
            {
                float target = SoundEnabled ? 0.05f : 0f;
                _city.volume = Mathf.MoveTowards(_city.volume, target, dt * 0.4f);
            }

            if (!SoundEnabled) return;

            UpdateBirds(dt);
            UpdateSiren(dt);
        }

        private void OnVehicleStateChanged(bool inVehicle)
        {
            _inVehicle = inVehicle;
        }

        /// <summary>Птицы: редкий короткий щелчок где-то в городе.</summary>
        private void UpdateBirds(float dt)
        {
            _birdTimer -= dt;
            if (_birdTimer > 0f) return;

            _birdTimer = UnityEngine.Random.Range(7f, 15f);
            if (_bird == null) return;

            _ui.PlayOneShot(_bird, 0.5f);
        }

        /// <summary>
        /// Сирена полиции: играет, когда есть розыск и патруль рядом.
        /// Тона чередуются, как в браузерной версии.
        /// </summary>
        private void UpdateSiren(float dt)
        {
            if (_siren == null) return;

            bool chasing = false;

            if (_state == null && GameBootstrap.Instance != null) _state = GameBootstrap.Instance.State;
            if (_interactor == null) _interactor = UnityCompat.FindFirst<PlayerInteractor>();
            if (_police == null) _police = UnityCompat.FindFirst<PoliceSystem>();

            if (_state != null && _state.WantedLevel > 0 && _interactor != null && _police != null)
            {
                Vector3 position = _interactor.CurrentVehicle != null
                    ? _interactor.CurrentVehicle.transform.position
                    : _interactor.transform.position;

                foreach (VehicleController patrol in _police.Patrols)
                {
                    if (patrol == null) continue;
                    if (Vector3.Distance(patrol.transform.position, position) > 120f) continue;

                    chasing = true;
                    _siren.transform.position = patrol.transform.position;
                    break;
                }
            }

            if (!chasing)
            {
                _siren.volume = Mathf.MoveTowards(_siren.volume, 0f, dt * 2f);
                return;
            }

            _sirenTimer -= dt;
            if (_sirenTimer > 0f) return;

            _sirenTimer = 0.42f;
            _sirenHigh = !_sirenHigh;
            _siren.clip = _sirenHigh ? _sirenHigh : _sirenLow;
            _siren.volume = 0.5f;
            _siren.Play();
        }

        private void OnHorn(Vector3 position, Vector3 direction)
        {
            PlayHorn();
        }

        // ---------------------------------------------------------------- генерация звука

        /// <summary>Создаёт клип из набора samples.</summary>
        private static AudioClip Build(string name, float[] samples, bool loop = false)
        {
            AudioClip clip = AudioClip.Create(name, samples.Length, 1, 44100, false);
            clip.SetData(samples, 0);
            return clip;
        }

        /// <summary>Простой тон с затуханием.</summary>
        private static float[] Tone(int samples, float frequency, float volume, float decay)
        {
            var data = new float[samples];
            for (int i = 0; i < samples; i++)
            {
                float phase = (float)i / 44100f * frequency * Mathf.PI * 2f;
                float envelope = Mathf.Exp(-decay * (float)i / samples);
                data[i] = Mathf.Sin(phase) * volume * envelope;
            }
            return data;
        }

        /// <summary>Шум с простым фильтром — звук получается глуше и «глуше».</summary>
        private static float[] Noise(int samples, float volume, float decay, int seed)
        {
            var random = new System.Random(seed);
            var data = new float[samples];
            float last = 0f;

            for (int i = 0; i < samples; i++)
            {
                float white = (float)(random.NextDouble() * 2.0 - 1.0);
                last = last * 0.86f + white * 0.14f;

                float envelope = Mathf.Exp(-decay * (float)i / samples);
                data[i] = last * volume * envelope;
            }

            return data;
        }

        /// <summary>Сигнал: две ноты одна за другой.</summary>
        private static float[] HornSamples()
        {
            const int rate = 44100;
            int samples = (int)(rate * 0.42f);
            var data = new float[samples];

            for (int i = 0; i < samples; i++)
            {
                float t = (float)i / rate;

                // Две ноты: сначала ниже, потом выше.
                float frequency = t < 0.18f ? 330f : 495f;
                float phase = (float)i / rate * frequency * Mathf.PI * 2f;

                // Мягкая атака и затухание, чтобы сигнал не щёлкал.
                float envelope = Mathf.Min(1f, t * 24f) * Mathf.Exp(-1.6f * t);

                float value = Mathf.Sin(phase) * 0.55f + Mathf.Sin(phase * 2f) * 0.18f;
                data[i] = value * envelope;
            }

            return data;
        }

        /// <summary>Взрыв: шум с длинным хвостом и низкий гул.</summary>
        private static float[] ExplosionSamples()
        {
            const int rate = 44100;
            int samples = (int)(rate * 0.9f);
            var data = new float[samples];
            var random = new System.Random(31);
            float last = 0f;

            for (int i = 0; i < samples; i++)
            {
                float t = (float)i / rate;
                float white = (float)(random.NextDouble() * 2.0 - 1.0);
                last = last * 0.9f + white * 0.1f;

                float envelope = Mathf.Exp(-3.2f * t);
                float rumble = Mathf.Sin((float)i / rate * 55f * Mathf.PI * 2f) * Mathf.Exp(-2.4f * t);

                data[i] = (last * 1.6f + rumble * 0.8f) * envelope;
            }

            return data;
        }

        /// <summary>Гром: раскатистый низкий шум.</summary>
        private static float[] ThunderSamples()
        {
            const int rate = 44100;
            int samples = (int)(rate * 1.6f);
            var data = new float[samples];
            var random = new System.Random(97);
            float last = 0f;

            for (int i = 0; i < samples; i++)
            {
                float t = (float)i / rate;
                float white = (float)(random.NextDouble() * 2.0 - 1.0);
                last = last * 0.97f + white * 0.03f;

                float envelope = Mathf.Min(1f, t * 9f) * Mathf.Exp(-1.5f * t);
                data[i] = last * 9f * envelope;
            }

            return data;
        }

        /// <summary>Фон двигателя: ровный цикл, который можно крутитьpitch.</summary>
        private static float[] EngineSamples()
        {
            const int rate = 44100;
            int samples = (int)(rate * 0.5f);
            var data = new float[samples];

            for (int i = 0; i < samples; i++)
            {
                float t = (float)i / samples;

                float value = Mathf.Sin(t * Mathf.PI * 2f * 40f) * 0.55f;
                value += Mathf.Sin(t * Mathf.PI * 2f * 80f) * 0.25f;
                value += Mathf.Sin(t * Mathf.PI * 2f * 120f) * 0.12f;
                data[i] = value;
            }

            return data;
        }

        /// <summary>Птица: короткий высокий посвист.</summary>
        private static float[] BirdSamples()
        {
            const int rate = 44100;
            int samples = (int)(rate * 0.16f);
            var data = new float[samples];

            for (int i = 0; i < samples; i++)
            {
                float t = (float)i / samples;
                float frequency = 1750f + 650f * t;
                float envelope = Mathf.Sin(t * Mathf.PI);
                data[i] = Mathf.Sin((float)i / rate * frequency * Mathf.PI * 2f) * 0.018f * envelope;
            }

            return data;
        }

        /// <summary>Фон города: очень тихий шум с редким гудением.</summary>
        private static float[] CityBedSamples()
        {
            const int rate = 44100;
            int samples = (int)(rate * 1.5f);
            var data = new float[samples];
            var random = new System.Random(53);
            float last = 0f;

            for (int i = 0; i < samples; i++)
            {
                float white = (float)(random.NextDouble() * 2.0 - 1.0);
                last = last * 0.94f + white * 0.06f;

                float hum = Mathf.Sin((float)i / rate * 62f * Mathf.PI * 2f) * 0.08f;
                data[i] = last * 0.5f + hum;
            }

            int fade = samples / 10;
            for (int i = 0; i < fade; i++)
            {
                float k = (float)i / fade;
                int end = samples - fade + i;
                data[end] = Mathf.Lerp(data[end], data[i], k);
            }

            return data;
        }

        /// <summary>Шум дождя: ровный цикл без щелчков на стыке.</summary>
        private static float[] RainSamples()
        {
            const int rate = 44100;
            int samples = (int)(rate * 1.2f);
            var data = new float[samples];
            var random = new System.Random(13);
            float last = 0f;

            for (int i = 0; i < samples; i++)
            {
                float white = (float)(random.NextDouble() * 2.0 - 1.0);
                last = last * 0.72f + white * 0.28f;
                data[i] = last * 0.5f;
            }

            // Склеиваем начало и конец, иначе цикл будет «щёлкать».
            int fade = samples / 10;
            for (int i = 0; i < fade; i++)
            {
                float k = (float)i / fade;
                int end = samples - fade + i;
                data[end] = Mathf.Lerp(data[end], data[i], k);
            }

            return data;
        }
    }
}
