using UnityEngine;

namespace LastCity
{
    /// <summary>
    /// Точка входа в игру. Создаёт весь мир: город, игрока, камеру, машины, людей,
    /// полицию, задания и интерфейс. В сцене лежит только один пустой объект с этим скриптом.
    /// </summary>
    [DefaultExecutionOrder(-1000)]
    public class GameBootstrap : MonoBehaviour
    {
        /// <summary>Точка старта — тротуар перед автосалоном.</summary>
        private static readonly Vector3 PlayerStart = new Vector3(-21.3f, 0.3f, 10f);

        public static GameBootstrap Instance { get; private set; }

        public GameState State { get; private set; }

        private CityBuilder _city;
        private PlayerCamera _camera;
        private PlayerController _player;
        private PlayerInteractor _interactor;
        private PlayerAvatar _avatar;
        private TrafficSystem _traffic;
        private BusSystem _bus;
        private NpcDirector _npcs;
        private PoliceSystem _police;
        private PoliceProtocol _protocol;
        private MissionManager _missions;
        private CityEventSystem _cityEvents;
        private EconomyService _economy;
        private HudController _hud;
        private GameClock _clock;
        private WeatherSystem _weather;
        private AudioSystem _audio;
        private RadioSystem _radio;
        private VehicleController _playerCar;
        private Transform _worldRoot;
        private SaveSnapshot _loadedSnapshot;
        private LoadingScreen _loading;

        private void Awake()
        {
            Instance = this;
            Application.targetFrameRate = 60;
            QualitySettings.vSyncCount = 1;

            State = new GameState();
            State.OwnedCarIndex = 0;

            GameEvents.CarPurchased += OnCarPurchased;
            GraphicsQuality.Changed += OnQualityChanged;

            LoadProgress();

            // Уровень графики применяется до сборки мира: от него зависят
            // число машин и прохожих, а также настройки рендера.
            GraphicsQuality.Set(State.Quality);

            // Мир строится по кадрам: на слабом телефоне это занимает время,
            // и без экрана загрузки игра выглядит зависшей.
            StartCoroutine(BuildWorldRoutine());
        }

        /// <summary>Игрок сменил уровень графики — применяем его к живому миру.</summary>
        private void OnQualityChanged(QualityPreset preset)
        {
            State.Quality = preset;
            ApplySunShadows();

            if (_traffic != null) _traffic.Respawn(GraphicsQuality.TrafficCarCount, 4242);
            if (_npcs != null) _npcs.Respawn(GraphicsQuality.PedestrianCount, 777);
            if (_bus != null) _bus.Spawn(3131);
        }

        /// <summary>Тени солнца зависят от уровня графики.</summary>
        private void ApplySunShadows()
        {
            if (_clock == null) return;

            Light sun = _clock.Sun;
            if (sun != null) sun.shadows = GraphicsQuality.SunShadows;
        }

        /// <summary>Купленную машину ставим на парковку автосалона.</summary>
        private void OnCarPurchased(int definitionIndex)
        {
            SpawnPlayerCar(definitionIndex);
        }

        /// <summary>
        /// Создаёт мир по шагам, между шагами успевает нарисоваться экран загрузки.
        /// </summary>
        private System.Collections.IEnumerator BuildWorldRoutine()
        {
            _worldRoot = new GameObject("World").transform;
            _worldRoot.SetParent(transform, false);

            _loading = LoadingScreen.Create(transform);
            _loading.SetProgress(0.02f, "Готовим сцену");
            yield return null;

            BuildCamera();
            BuildLighting();
            ApplySunShadows();
            _loading.SetProgress(0.06f, "Включаем свет");
            yield return null;

            // Город — самая тяжёлая часть, строится частями.
            var cityObject = new GameObject("City");
            cityObject.transform.SetParent(_worldRoot, false);
            _city = cityObject.AddComponent<CityBuilder>();
            yield return _city.BuildStaged(20261227, OnCityProgress);

            _loading.SetProgress(0.9f, "Создаём игрока");
            yield return null;
            BuildPlayer();

            _loading.SetProgress(0.93f, "Выпускаем машины");
            yield return null;

            // Трафик.
            var trafficObject = new GameObject("Traffic");
            trafficObject.transform.SetParent(_worldRoot, false);
            _traffic = trafficObject.AddComponent<TrafficSystem>();
            _traffic.Initialize(trafficObject.transform, _city);
            _traffic.Spawn(GraphicsQuality.TrafficCarCount, 4242);

            // Прохожие.
            var npcObject = new GameObject("Pedestrians");
            npcObject.transform.SetParent(_worldRoot, false);
            _npcs = npcObject.AddComponent<NpcDirector>();
            _npcs.Spawn(GraphicsQuality.PedestrianCount, 777);

            // Автобус на круговой линии: остановки, пассажиры и сам автобус.
            var busObject = new GameObject("Bus");
            busObject.transform.SetParent(_worldRoot, false);
            _bus = busObject.AddComponent<BusSystem>();
            _bus.Initialize(busObject.transform, _city, _npcs, _traffic);
            _bus.Spawn(3131);

            _loading.SetProgress(0.96f, "Полиция и задания");
            yield return null;

            // Полиция.
            var policeObject = new GameObject("Police");
            policeObject.transform.SetParent(_worldRoot, false);
            _police = policeObject.AddComponent<PoliceSystem>();
            _police.Initialize(State, policeObject.transform);
            _police.SpawnPatrols(2, 99);

            // Протокол: остановка, штраф и предупреждение.
            var protocolObject = new GameObject("PoliceProtocol");
            protocolObject.transform.SetParent(_worldRoot, false);
            _protocol = protocolObject.AddComponent<PoliceProtocol>();
            _protocol.Initialize(State);

            // Задания.
            var missionObject = new GameObject("Missions");
            missionObject.transform.SetParent(_worldRoot, false);
            _missions = missionObject.AddComponent<MissionManager>();
            _missions.Initialize(State, missionObject.transform);

            // Звук: все звуки делаются кодом, файлов в проекте нет.
            var audioObject = new GameObject("Audio");
            audioObject.transform.SetParent(_worldRoot, false);
            _audio = audioObject.AddComponent<AudioSystem>();
            _audio.SoundEnabled = State.Sound;

            // Радио в машине: музыка тоже делается кодом.
            var radioObject = new GameObject("Radio");
            radioObject.transform.SetParent(_worldRoot, false);
            _radio = radioObject.AddComponent<RadioSystem>();
            _radio.RadioEnabled = State.Radio;
            _radio.SoundEnabled = State.Sound;

            // Погода: дождь, мокрый асфальт, туман.
            var weatherObject = new GameObject("Weather");
            weatherObject.transform.SetParent(_worldRoot, false);
            _weather = weatherObject.AddComponent<WeatherSystem>();
            _weather.Initialize(_clock, _city);
            _weather.Mode = State.Weather;

            // Осколки и оторванные детали.
            var debrisObject = new GameObject("Debris");
            debrisObject.transform.SetParent(_worldRoot, false);
            debrisObject.AddComponent<DebrisSystem>();

            // Городские события: по одному, живут ограниченное время.
            var eventsObject = new GameObject("CityEvents");
            eventsObject.transform.SetParent(_worldRoot, false);
            _cityEvents = eventsObject.AddComponent<CityEventSystem>();
            _cityEvents.Initialize(State, eventsObject.transform, _bus);

            // Экономика.
            var economyObject = new GameObject("Economy");
            economyObject.transform.SetParent(_worldRoot, false);
            _economy = economyObject.AddComponent<EconomyService>();
            _economy.State = State;

            // Машина игрока.
            SpawnPlayerCar(State.OwnedCarIndex);
            RestoreLoadedWorldState();

            _loading.SetProgress(0.99f, "Открываем интерфейс");
            yield return null;

            // Интерфейс.
            var hudObject = new GameObject("HUD");
            hudObject.transform.SetParent(transform, false);
            _hud = hudObject.AddComponent<HudController>();
            _hud.Initialize(State, _economy, _missions, _cityEvents);

            // Точки обслуживания становятся интерактивными (нужен интерфейс для автосалона).
            AttachServicePoints();

            GameEvents.RaiseMoneyChanged(State.Money);
            GameEvents.RaiseHealthChanged(State.Health);

            if (_loading != null)
            {
                _loading.SetProgress(1f, "Готово");
                _loading.Hide();
                _loading = null;
            }
        }

        /// <summary>Прогресс города занимает часть общей полосы загрузки.</summary>
        private void OnCityProgress(float value)
        {
            if (_loading != null) _loading.SetProgress(0.06f + value * 0.82f, "Строим город");
        }

        private void BuildCamera()
        {
            var cameraObject = new GameObject("MainCamera");
            cameraObject.tag = "MainCamera";
            cameraObject.transform.SetParent(_worldRoot, false);

            var camera = cameraObject.AddComponent<Camera>();
            camera.fieldOfView = 65f;
            camera.nearClipPlane = 0.15f;
            camera.farClipPlane = 500f;
            camera.clearFlags = CameraClearFlags.Skybox;

            cameraObject.AddComponent<AudioListener>();

            _camera = cameraObject.AddComponent<PlayerCamera>();
        }

        private void BuildLighting()
        {
            var sunObject = new GameObject("Sun");
            sunObject.transform.SetParent(_worldRoot, false);
            var sun = sunObject.AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.shadows = LightShadows.Soft;
            sun.shadowStrength = 0.65f;

            var fillObject = new GameObject("FillLight");
            fillObject.transform.SetParent(_worldRoot, false);
            var fill = fillObject.AddComponent<Light>();
            fill.type = LightType.Directional;
            fill.intensity = 0.35f;
            fill.color = new Color(0.65f, 0.72f, 0.9f);
            fill.shadows = LightShadows.None;

            var clockObject = new GameObject("Clock");
            clockObject.transform.SetParent(_worldRoot, false);
            _clock = clockObject.AddComponent<GameClock>();
            _clock.Configure(sun, fill);

            // Небо.
            Shader skyShader = Shader.Find("Skybox/Procedural");
            if (skyShader != null)
            {
                var sky = new Material(skyShader) { name = "CitySky", hideFlags = HideFlags.DontSave };
                if (sky.HasProperty("_SunSize")) sky.SetFloat("_SunSize", 0.04f);
                if (sky.HasProperty("_AtmosphereThickness")) sky.SetFloat("_AtmosphereThickness", 0.7f);
                if (sky.HasProperty("_Exposure")) sky.SetFloat("_Exposure", 1.15f);
                RenderSettings.skybox = sky;
            }

            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = new Color(0.62f, 0.68f, 0.76f);
            RenderSettings.fogStartDistance = GraphicsQuality.FogStartDistance;
            RenderSettings.fogEndDistance = GraphicsQuality.FogEndDistance;
        }

        private void BuildPlayer()
        {
            var playerObject = new GameObject("Player");
            playerObject.transform.SetParent(_worldRoot, false);
            playerObject.transform.position = PlayerStart;

            playerObject.AddComponent<CharacterController>();
            _player = playerObject.AddComponent<PlayerController>();
            _avatar = playerObject.AddComponent<PlayerAvatar>();
            _avatar.Build(new Color(0.24f, 0.52f, 0.95f), new Color(0.18f, 0.20f, 0.26f), new Color(0.88f, 0.72f, 0.58f));

            // Отдельный объект для взаимодействий: он не отключается, когда игрок в машине.
            var interactorObject = new GameObject("PlayerInteractor");
            interactorObject.transform.SetParent(_worldRoot, false);
            _interactor = interactorObject.AddComponent<PlayerInteractor>();

            _player.SetCamera(_camera);
            _interactor.Initialize(_player, _camera, _avatar);
            _camera.SetAvatar(_avatar);
            _camera.SetTarget(_player.transform);
        }

        /// <summary>Создаёт (или пересоздаёт) машину игрока на парковке автосалона.</summary>
        public void SpawnPlayerCar(int definitionIndex)
        {
            if (_playerCar != null)
            {
                // Если игрок сидит в этой машине — сначала высаживаем его.
                if (_interactor != null && _interactor.CurrentVehicle == _playerCar)
                {
                    _interactor.ExitVehicle();
                }

                if (_traffic != null) _traffic.Obstacles.Remove(_playerCar);
                Destroy(_playerCar.gameObject);
                _playerCar = null;
            }

            VehicleDefinition definition = VehicleCatalog.Get(definitionIndex);
            if (definition == null) return;

            var carObject = new GameObject("PlayerCar");
            carObject.transform.SetParent(_worldRoot, false);

            VehicleFactory.Create(definition, carObject.transform);
            // Припаркованы у обочины рядом с автосалоном.
            carObject.transform.position = new Vector3(-24.5f, 0.1f, 4f);
            carObject.transform.rotation = Quaternion.Euler(0f, 0f, 0f);

            _playerCar = carObject.AddComponent<VehicleController>();
            _playerCar.Definition = definition;

            // Только машина игрока получает повреждения: она чинится на СТО.
            _playerCar.TakesDamage = true;

            var collider = carObject.AddComponent<BoxCollider>();
            collider.size = new Vector3(definition.Width, definition.Height, definition.Length);
            collider.center = new Vector3(0f, definition.Height * 0.5f, 0f);

            if (_traffic != null) _traffic.Obstacles.Add(_playerCar);
        }

        private void AttachServicePoints()
        {
            foreach (ServicePoint service in CityLayout.ServicePoints)
            {
                var behaviour = service.Root.AddComponent<ServicePointBehaviour>();
                behaviour.Service = service;
                behaviour.Economy = _economy;
                behaviour.Hud = _hud;
            }
        }

        // ---------------------------------------------------------------- цикл

        private void Update()
        {
            InputService.Update();

            if (InputService.Look.sqrMagnitude > 0f && _camera != null)
            {
                _camera.ApplyLook(InputService.Look);
            }

            if (InputService.Zoom != 0f && _camera != null)
            {
                _camera.ApplyZoom(InputService.Zoom * 30f);
            }

            if (InputService.CameraToggle && _camera != null)
            {
                _camera.ToggleMode();
            }

            if (_avatar != null && _player != null && _interactor != null && _interactor.CurrentVehicle == null)
            {
                _avatar.Animate(_player.CurrentSpeed, Time.deltaTime);
            }

            if (_city != null && _clock != null)
            {
                _city.UpdateLighting(_clock.Daylight);
            }
        }

        private void LateUpdate()
        {
            InputService.EndFrame();
        }

        private void OnApplicationPause(bool paused)
        {
            if (paused) SaveNow();
        }

        private void OnApplicationQuit()
        {
            SaveNow();
        }

        // ---------------------------------------------------------------- сохранение

        public bool SaveNow()
        {
            bool wasInOwnCar = _interactor != null && _playerCar != null && _interactor.CurrentVehicle == _playerCar;
            State.WasInVehicle = wasInOwnCar;

            if (_playerCar != null)
            {
                State.Fuel = _playerCar.Fuel;
                State.CarHealth = _playerCar.Health;
            }

            Vector3 playerPosition = wasInOwnCar && _playerCar != null
                ? _playerCar.transform.position
                : (_player != null ? _player.transform.position : Vector3.zero);
            float playerYaw = wasInOwnCar && _playerCar != null
                ? _playerCar.transform.eulerAngles.y
                : (_player != null ? _player.transform.eulerAngles.y : 0f);
            Vector3 carPosition = _playerCar != null ? _playerCar.transform.position : Vector3.zero;
            float carYaw = _playerCar != null ? _playerCar.transform.eulerAngles.y : 0f;

            return SaveSystem.Write(State, playerPosition, playerYaw, carPosition, carYaw, State.OwnedCarIndex);
        }

        /// <summary>Возвращает мир к состоянию из сохранения: позиции, машина, топливо.</summary>
        private void RestoreLoadedWorldState()
        {
            if (_loadedSnapshot == null) return;

            if (_player != null && _loadedSnapshot.PlayerPosition.sqrMagnitude > 0.001f)
            {
                _player.Teleport(_loadedSnapshot.PlayerPosition, _loadedSnapshot.PlayerYaw);
            }

            if (_playerCar != null)
            {
                if (_loadedSnapshot.CarPosition.sqrMagnitude > 0.001f)
                {
                    _playerCar.ResetTo(_loadedSnapshot.CarPosition, _loadedSnapshot.CarYaw);
                }
                _playerCar.RestorePersistentState(State.Fuel, State.CarHealth);
            }

            if (_loadedSnapshot.WasInVehicle && _playerCar != null && _interactor != null)
            {
                _interactor.EnterVehicle(_playerCar);
            }

            _loadedSnapshot = null;
        }

        private void LoadProgress()
        {
            SaveSnapshot snapshot;
            if (!SaveSystem.TryRead(out snapshot) || snapshot == null) return;

            _loadedSnapshot = snapshot;

            State.Money = snapshot.Money;
            State.Health = snapshot.Health;
            State.WantedLevel = snapshot.WantedLevel;
            State.TrafficViolations = snapshot.TrafficViolations;
            State.WarningUsed = snapshot.WarningUsed;
            State.OwnedCarIndex = snapshot.OwnedCarIndex;
            State.Fuel = snapshot.Fuel;
            State.CarHealth = snapshot.CarHealth;
            State.WasInVehicle = snapshot.WasInVehicle;
            State.Quality = snapshot.Quality;
            State.Weather = snapshot.Weather;
            State.Sound = snapshot.Sound;
            State.Radio = snapshot.Radio;

            foreach (string mission in snapshot.CompletedMissions) State.CompletedMissions.Add(mission);

            // Старые сохранения хранили только причины — суммы и оплату в них нет.
            for (int i = 0; i < snapshot.Citations.Length; i++)
            {
                int fine = i < snapshot.CitationFines.Length ? snapshot.CitationFines[i] : 0;
                bool paid = i < snapshot.CitationPaid.Length && snapshot.CitationPaid[i];
                State.AddCitation(snapshot.Citations[i], fine, paid);
            }

            State.FinesPaid = snapshot.FinesPaid;
        }

        public void ResetProgress()
        {
            SaveSystem.Delete();
            State.Reset();
            State.OwnedCarIndex = 0;
            _loadedSnapshot = null;
            SpawnPlayerCar(0);

            if (_weather != null) _weather.Mode = State.Weather;
            if (_audio != null) _audio.SoundEnabled = State.Sound;
            if (_radio != null)
            {
                _radio.RadioEnabled = State.Radio;
                _radio.SoundEnabled = State.Sound;
            }

            if (_player != null) _player.Teleport(PlayerStart, 0f);
            if (_interactor != null && _interactor.CurrentVehicle != null) _interactor.ExitVehicle();

            GameEvents.RaiseMoneyChanged(State.Money);
            GameEvents.RaiseHealthChanged(State.Health);
            GameEvents.RaiseWantedChanged(0);
        }
    }
}
