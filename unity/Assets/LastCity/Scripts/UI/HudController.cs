using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace LastCity
{
    /// <summary>
    /// Интерфейс игры: деньги, здоровье, часы, розыск, задание, подсказки,
    /// мини-карта, магазин машин и простое меню.
    /// </summary>
    public class HudController : MonoBehaviour
    {
        public UiInputRouter Router { get; } = new UiInputRouter();

        private Canvas _canvas;
        private Text _moneyText;
        private Text _hpText;
        private Image _hpFill;
        private Text _clockText;
        private Text _wantedText;
        private Text _missionText;
        private Text _eventText;
        private Text _promptText;
        private Text _toastText;
        private Text _speedText;
        private Text _shopInfoText;

        private Image _shopPanel;
        private RectTransform _shopList;
        private Image _menuPanel;
        private RectTransform _menuList;

        private CarShowroom _showroom;
        private RawImage _carPreviewImage;
        private Text _carPreviewName;
        private Text _carPreviewStats;
        private UiButton _buySelectedCarButton;
        private int _selectedCarIndex;

        private MinimapRenderer _minimap;
        private MobileControls _touchControls;

        private GameState _state;
        private EconomyService _economy;
        private MissionManager _missions;
        private CityEventSystem _cityEvents;
        private PlayerInteractor _interactor;
        private PlayerCamera _camera;

        private UiButton _cameraButton;
        private UiButton _qualityButton;
        private UiButton _fpsButton;
        private UiButton _weatherButton;
        private UiButton _soundButton;
        private Text _fpsText;
        private bool _showFps;
        private float _smoothedFps;

        private float _toastTimer;
        private bool _shopOpen;
        private bool _menuOpen;

        public void Initialize(GameState state, EconomyService economy, MissionManager missions, CityEventSystem cityEvents = null)
        {
            _state = state;
            _economy = economy;
            _missions = missions;
            _cityEvents = cityEvents;

            _canvas = UiFactory.CreateCanvas("HUD", transform, 10);
            BuildTopBar();
            BuildPromptArea();
            BuildShopPanel();
            BuildMenuPanel();

            _minimap = gameObject.AddComponent<MinimapRenderer>();
            _minimap.Initialize(_canvas.transform);

            _touchControls = gameObject.AddComponent<MobileControls>();
            _touchControls.Initialize(_canvas, Router, ToggleMenu);
            bool touchDevice = Application.isMobilePlatform;
            _touchControls.SetVisible(touchDevice);
            if (!touchDevice) _touchControls.SetEnabled(false);

            GameEvents.MoneyChanged += OnMoneyChanged;
            GameEvents.HealthChanged += OnHealthChanged;
            GameEvents.WantedChanged += OnWantedChanged;
            GameEvents.MessagePosted += OnMessage;

            OnMoneyChanged(_state != null ? _state.Money : 0);
            OnHealthChanged(_state != null ? _state.Health : 100f);
            OnWantedChanged(_state != null ? _state.WantedLevel : 0);
        }

        // ---------------------------------------------------------------- верхняя панель

        private void BuildTopBar()
        {
            Image panel = UiFactory.CreatePanel(_canvas.transform, "TopBar", new Color(0f, 0f, 0f, 0.35f));
            UiFactory.Place(panel.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 0f), new Vector2(520f, 150f));

            _moneyText = UiFactory.CreateText(panel.transform, "Money", "$0", 40, TextAnchor.UpperLeft, new Color(0.55f, 0.95f, 0.55f));
            UiFactory.Place(_moneyText.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(24f, -18f), new Vector2(320f, 48f));

            Image hpBackground = UiFactory.CreatePanel(panel.transform, "HpBackground", new Color(0.1f, 0.1f, 0.12f, 0.9f));
            UiFactory.Place(hpBackground.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(24f, -74f), new Vector2(300f, 24f));

            _hpFill = UiFactory.CreatePanel(hpBackground.transform, "HpFill", new Color(0.85f, 0.25f, 0.30f));
            UiFactory.Stretch(_hpFill.rectTransform, Vector2.zero, Vector2.one, new Vector2(2f, 2f), new Vector2(-2f, -2f));
            _hpFill.type = Image.Type.Filled;
            _hpFill.fillMethod = Image.FillMethod.Horizontal;
            _hpFill.fillOrigin = (int)Image.OriginHorizontal.Left;
            _hpFill.fillAmount = 1f;

            _hpText = UiFactory.CreateText(panel.transform, "HpText", "❤ 100", 24, TextAnchor.UpperLeft, Color.white);
            UiFactory.Place(_hpText.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(336f, -74f), new Vector2(160f, 30f));

            _clockText = UiFactory.CreateText(_canvas.transform, "Clock", "16:48", 30, TextAnchor.UpperRight, Color.white);
            UiFactory.Place(_clockText.rectTransform, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-24f, -20f), new Vector2(200f, 40f));

            _wantedText = UiFactory.CreateText(_canvas.transform, "Wanted", string.Empty, 28, TextAnchor.UpperRight, new Color(1f, 0.45f, 0.4f));
            UiFactory.Place(_wantedText.rectTransform, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-24f, -66f), new Vector2(320f, 36f));

            _missionText = UiFactory.CreateText(_canvas.transform, "Mission", string.Empty, 28, TextAnchor.UpperCenter, new Color(0.65f, 0.9f, 1f));
            UiFactory.Place(_missionText.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -26f), new Vector2(760f, 40f));

            _eventText = UiFactory.CreateText(_canvas.transform, "CityEvent", string.Empty, 24, TextAnchor.UpperCenter, new Color(1f, 0.82f, 0.45f));
            UiFactory.Place(_eventText.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -70f), new Vector2(760f, 34f));

            _speedText = UiFactory.CreateText(_canvas.transform, "Speed", string.Empty, 34, TextAnchor.LowerRight, new Color(1f, 0.9f, 0.5f));
            UiFactory.Place(_speedText.rectTransform, new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-240f, 240f), new Vector2(200f, 44f));

            // Счётчик кадров: включается в меню, нужен для проверки на телефоне.
            _fpsText = UiFactory.CreateText(_canvas.transform, "Fps", string.Empty, 24, TextAnchor.UpperLeft, new Color(0.6f, 0.95f, 0.75f));
            UiFactory.Place(_fpsText.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(24f, -186f), new Vector2(240f, 32f));
            _fpsText.gameObject.SetActive(false);
        }

        private void BuildPromptArea()
        {
            _toastText = UiFactory.CreateText(_canvas.transform, "Toast", string.Empty, 30, TextAnchor.LowerCenter, new Color(1f, 0.95f, 0.75f));
            UiFactory.Place(_toastText.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 250f), new Vector2(900f, 44f));

            _promptText = UiFactory.CreateText(_canvas.transform, "Prompt", string.Empty, 32, TextAnchor.LowerCenter, Color.white);
            UiFactory.Place(_promptText.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 200f), new Vector2(900f, 44f));
        }

        // ---------------------------------------------------------------- магазин

        private void BuildShopPanel()
        {
            _shopPanel = UiFactory.CreatePanel(_canvas.transform, "ShopPanel", new Color(0.035f, 0.045f, 0.065f, 0.97f));
            UiFactory.Place(_shopPanel.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1220f, 760f));

            Text title = UiFactory.CreateText(_shopPanel.transform, "Title", "АВТОСАЛОН  ·  ВЫБЕРИ АВТОМОБИЛЬ", 38, TextAnchor.UpperCenter, Color.white);
            UiFactory.Place(title.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -22f), new Vector2(1120f, 52f));

            _shopInfoText = UiFactory.CreateText(_shopPanel.transform, "Info", string.Empty, 22, TextAnchor.UpperLeft, new Color(0.72f, 0.82f, 0.92f));
            UiFactory.Place(_shopInfoText.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(28f, -84f), new Vector2(560f, 30f));

            // Список машин слева.
            Image listPanel = UiFactory.CreatePanel(_shopPanel.transform, "VehicleListPanel", new Color(0.075f, 0.09f, 0.12f, 0.98f));
            UiFactory.Place(listPanel.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(26f, -124f), new Vector2(410f, 560f));

            Text listTitle = UiFactory.CreateText(listPanel.transform, "ListTitle", "КАТАЛОГ", 23, TextAnchor.MiddleLeft, new Color(0.55f, 0.78f, 0.95f));
            UiFactory.Place(listTitle.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(18f, -14f), new Vector2(360f, 32f));

            _shopList = (RectTransform)new GameObject("List", typeof(RectTransform)).transform;
            _shopList.SetParent(listPanel.transform, false);
            UiFactory.Place(_shopList, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(14f, -54f), new Vector2(382f, 440f));

            // Витрина справа: живой трёхмерный обзор выбранной машины.
            Image previewPanel = UiFactory.CreatePanel(_shopPanel.transform, "VehiclePreviewPanel", new Color(0.075f, 0.09f, 0.12f, 0.98f));
            UiFactory.Place(previewPanel.rectTransform, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-26f, -124f), new Vector2(756f, 560f));

            Text previewHeading = UiFactory.CreateText(previewPanel.transform, "PreviewHeading", "ОБЗОР АВТОМОБИЛЯ", 23, TextAnchor.MiddleLeft, new Color(0.55f, 0.78f, 0.95f));
            UiFactory.Place(previewHeading.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(20f, -14f), new Vector2(690f, 32f));

            _carPreviewImage = new GameObject("Car3DPreview", typeof(RectTransform)).AddComponent<RawImage>();
            _carPreviewImage.transform.SetParent(previewPanel.transform, false);
            _carPreviewImage.color = Color.white;
            _carPreviewImage.raycastTarget = false;
            UiFactory.Place(_carPreviewImage.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -52f), new Vector2(700f, 320f));

            _carPreviewName = UiFactory.CreateText(previewPanel.transform, "VehicleName", string.Empty, 32, TextAnchor.MiddleCenter, Color.white);
            UiFactory.Place(_carPreviewName.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -380f), new Vector2(690f, 42f));

            _carPreviewStats = UiFactory.CreateText(previewPanel.transform, "VehicleStats", string.Empty, 20, TextAnchor.MiddleCenter, new Color(0.75f, 0.82f, 0.9f));
            UiFactory.Place(_carPreviewStats.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -426f), new Vector2(690f, 30f));

            Text hint = UiFactory.CreateText(previewPanel.transform, "Hint", "ЗАПРАВКА — ТОЛЬКО НА АЗС  ·  РЕМОНТ — В АВТОСАЛОНЕ", 18, TextAnchor.MiddleCenter, new Color(0.6f, 0.66f, 0.72f));
            UiFactory.Place(hint.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -460f), new Vector2(690f, 26f));

            // Кнопка внутри панели: низ на 12 пикселей выше её края.
            _buySelectedCarButton = CreateTextButton(previewPanel.transform, "КУПИТЬ АВТОМОБИЛЬ", new Vector2(0.5f, 0f), new Vector2(-220f, 68f),
                new Vector2(440f, 56f), () => BuySelectedCar());
            _buySelectedCarButton.Label.alignment = TextAnchor.MiddleCenter;
            _buySelectedCarButton.Label.fontSize = 25;
            _buySelectedCarButton.Background.color = new Color(0.12f, 0.36f, 0.27f, 1f);

            UiButton close = CreateTextButton(_shopPanel.transform, "Закрыть", new Vector2(0f, 0f), new Vector2(26f, 66f), new Vector2(240f, 54f),
                () => CloseShop());
            close.Label.alignment = TextAnchor.MiddleCenter;
            close.Label.fontSize = 25;

            _showroom = gameObject.AddComponent<CarShowroom>();
            _showroom.Initialize(_carPreviewImage);

            _shopPanel.gameObject.SetActive(false);
        }

        private void RefreshShop()
        {
            // Удаляем старые кнопки списка.
            for (int i = _shopList.childCount - 1; i >= 0; i--)
            {
                Transform child = _shopList.GetChild(i);
                UiButton button = null;
                foreach (UiButton candidate in Router.Buttons)
                {
                    if (candidate.Rect != null && candidate.Rect.transform == child) { button = candidate; break; }
                }
                if (button != null) Router.Buttons.Remove(button);
                Destroy(child.gameObject);
            }

            VehicleController current = CurrentVehicle();
            string info = $"Баланс: ${(_state != null ? _state.Money : 0)}";
            if (current != null)
            {
                info += $"   ·   Топливо: {current.Fuel:0} л   ·   Кузов: {current.Health:0}%";
            }
            _shopInfoText.text = info;

            for (int i = 0; i < VehicleCatalog.All.Length; i++)
            {
                VehicleDefinition definition = VehicleCatalog.All[i];
                int index = i;
                bool owned = _state != null && _state.OwnedCarIndex == i;
                bool selected = i == _selectedCarIndex;

                string label = (selected ? "▶  " : "    ") + definition.Name +
                               (owned ? "  ·  В ГАРАЖЕ" : $"  ·  ${definition.Price}");

                UiButton button = CreateTextButton(_shopList, label, new Vector2(0f, 1f), new Vector2(0f, -i * 50f),
                    new Vector2(382f, 44f), () => SelectCar(index));
                button.Label.fontSize = 21;
                button.Label.color = selected
                    ? Color.white
                    : (owned ? new Color(0.55f, 0.88f, 0.62f) : new Color(0.78f, 0.84f, 0.9f));
                button.Background.color = selected
                    ? new Color(0.12f, 0.31f, 0.43f, 1f)
                    : new Color(0.12f, 0.15f, 0.19f, 1f);
            }

            float listBottom = VehicleCatalog.All.Length * 50f + 6f;
            if (current != null)
            {
                UiButton repair = CreateTextButton(_shopList, "Починить машину", new Vector2(0f, 1f), new Vector2(0f, -listBottom),
                    new Vector2(382f, 44f), () => Repair());
                repair.Label.fontSize = 20;
                repair.Label.alignment = TextAnchor.MiddleCenter;
            }

            UpdatePreview();
        }

        /// <summary>Выбор машины в каталоге — только обзор, покупка отдельным действием.</summary>
        private void SelectCar(int index)
        {
            if (VehicleCatalog.All.Length == 0) return;
            _selectedCarIndex = Mathf.Clamp(index, 0, VehicleCatalog.All.Length - 1);
            RefreshShop();
        }

        /// <summary>Обновляет витрину и кнопку покупки под выбранную машину.</summary>
        private void UpdatePreview()
        {
            VehicleDefinition definition = VehicleCatalog.Get(_selectedCarIndex);
            if (definition == null) return;

            if (_showroom != null) _showroom.Show(definition);

            bool owned = _state != null && _state.OwnedCarIndex == _selectedCarIndex;
            bool affordable = _state != null && _state.Money >= definition.Price;

            if (_carPreviewName != null)
            {
                _carPreviewName.text = definition.Name.ToUpperInvariant() + (owned ? "  ·  В ГАРАЖЕ" : string.Empty);
            }

            if (_carPreviewStats != null)
            {
                _carPreviewStats.text = $"МАКС. СКОРОСТЬ  {Mathf.RoundToInt(definition.MaxSpeed * 3.6f)} КМ/Ч" +
                                        $"     ·     РАЗГОН  {definition.Acceleration:0.0} М/С²" +
                                        $"     ·     ЦЕНА  " + (definition.Price == 0 ? "БЕСПЛАТНО" : "$" + definition.Price);
            }

            if (_buySelectedCarButton == null) return;

            if (owned)
            {
                _buySelectedCarButton.Label.text = "УЖЕ В ГАРАЖЕ";
                _buySelectedCarButton.SetInteractable(false);
            }
            else
            {
                _buySelectedCarButton.Label.text = affordable
                    ? $"КУПИТЬ  ·  ${definition.Price}"
                    : $"НЕ ХВАТАЕТ ДЕНЕГ  ·  ${definition.Price}";
                _buySelectedCarButton.SetInteractable(affordable);
            }

            // SetInteractable красит кнопку в белый — возвращаем цвет действия.
            _buySelectedCarButton.Background.color = _buySelectedCarButton.Enabled
                ? new Color(0.12f, 0.36f, 0.27f, 1f)
                : new Color(0.10f, 0.17f, 0.15f, 1f);
        }

        private UiButton CreateTextButton(Transform parent, string label, Vector2 anchor, Vector2 position, Vector2 size,
                                          System.Action onClick)
        {
            Image background = UiFactory.CreatePanel(parent, "Button_" + label, new Color(0.14f, 0.16f, 0.2f, 0.95f));
            UiFactory.Place(background.rectTransform, anchor, new Vector2(0f, 1f), position, size);

            Text text = UiFactory.CreateText(background.transform, "Label", label, 26, TextAnchor.MiddleLeft, Color.white);
            UiFactory.Stretch(text.rectTransform, Vector2.zero, Vector2.one, new Vector2(18f, 0f), new Vector2(-10f, 0f));

            var button = new UiButton
            {
                Rect = background.rectTransform,
                Background = background,
                Label = text,
                OnClick = onClick
            };
            Router.Register(button);
            return button;
        }

        // ---------------------------------------------------------------- меню

        private void BuildMenuPanel()
        {
            _menuPanel = UiFactory.CreatePanel(_canvas.transform, "MenuPanel", new Color(0.04f, 0.05f, 0.08f, 0.94f));
            UiFactory.Place(_menuPanel.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(620f, 690f));

            Text title = UiFactory.CreateText(_menuPanel.transform, "Title", "LAST CITY", 46, TextAnchor.UpperCenter, Color.white);
            UiFactory.Place(title.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -28f), new Vector2(560f, 60f));

            Text subtitle = UiFactory.CreateText(_menuPanel.transform, "Sub", "ОТКРЫТЫЙ ГОРОД · 3D", 24, TextAnchor.UpperCenter, new Color(0.7f, 0.8f, 0.9f));
            UiFactory.Place(subtitle.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -88f), new Vector2(560f, 32f));

            _menuList = (RectTransform)new GameObject("List", typeof(RectTransform)).transform;
            _menuList.SetParent(_menuPanel.transform, false);
            UiFactory.Place(_menuList, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -140f), new Vector2(520f, 480f));

            CreateTextButton(_menuList, "Продолжить", new Vector2(0.5f, 1f), new Vector2(0f, 0f), new Vector2(520f, 50f), () => CloseMenu());

            _cameraButton = CreateTextButton(_menuList, "Камера: от 3-го лица", new Vector2(0.5f, 1f), new Vector2(0f, -58f),
                new Vector2(520f, 50f), () => ToggleCamera());
            _cameraButton.Label.fontSize = 24;

            CreateTextButton(_menuList, "Автосалон", new Vector2(0.5f, 1f), new Vector2(0f, -116f), new Vector2(520f, 50f), () =>
            {
                CloseMenu();
                OpenShop();
            });
            CreateTextButton(_menuList, "Сохранить", new Vector2(0.5f, 1f), new Vector2(0f, -174f), new Vector2(520f, 50f), () => SaveGame());

            // Уровень графики: переключается по кругу, удобно на телефоне.
            _qualityButton = CreateTextButton(_menuList, "Графика: Среднее", new Vector2(0.5f, 1f), new Vector2(0f, -232f),
                new Vector2(520f, 50f), () => CycleQuality());
            _qualityButton.Label.fontSize = 24;

            _fpsButton = CreateTextButton(_menuList, "Счётчик FPS: выкл", new Vector2(0.5f, 1f), new Vector2(0f, -290f),
                new Vector2(520f, 50f), () => ToggleFpsCounter());
            _fpsButton.Label.fontSize = 24;

            // Погода и звук — в одну строку, чтобы меню не росло.
            _weatherButton = CreateTextButton(_menuList, "Погода: меняется", new Vector2(0.5f, 1f), new Vector2(-130f, -348f),
                new Vector2(250f, 50f), () => CycleWeather());
            _weatherButton.Label.fontSize = 22;

            _soundButton = CreateTextButton(_menuList, "Звук: вкл", new Vector2(0.5f, 1f), new Vector2(130f, -348f),
                new Vector2(250f, 50f), () => ToggleSound());
            _soundButton.Label.fontSize = 22;

            CreateTextButton(_menuList, "Сбросить прогресс", new Vector2(0.5f, 1f), new Vector2(0f, -406f), new Vector2(520f, 50f), () => ResetProgress());

            _menuPanel.gameObject.SetActive(false);
        }

        /// <summary>Переключает уровень графики по кругу: низкое → среднее → высокое.</summary>
        private void CycleQuality()
        {
            GraphicsQuality.Set(GraphicsQuality.Next());
            if (_state != null) _state.Quality = GraphicsQuality.Current;
            UpdateQualityButton();
            OnMessage("Графика: " + GraphicsQuality.Label(GraphicsQuality.Current));
        }

        private void UpdateQualityButton()
        {
            if (_qualityButton == null || _qualityButton.Label == null) return;

            string label = "Графика: " + GraphicsQuality.Label(GraphicsQuality.Current);
            if (_qualityButton.Label.text != label) _qualityButton.Label.text = label;
        }

        /// <summary>Счётчик кадров — нужен, чтобы проверить игру на телефоне без редактора.</summary>
        private void ToggleFpsCounter()
        {
            _showFps = !_showFps;
            if (_fpsText != null) _fpsText.gameObject.SetActive(_showFps);
            if (_fpsButton != null && _fpsButton.Label != null)
            {
                _fpsButton.Label.text = _showFps ? "Счётчик FPS: вкл" : "Счётчик FPS: выкл";
            }
        }

        /// <summary>
        /// Переключает погоду по кругу: меняется → ясно → дождь → облачно.
        /// </summary>
        private void CycleWeather()
        {
            WeatherSystem weather = UnityCompat.FindFirst<WeatherSystem>();
            if (weather == null) return;

            weather.Mode = WeatherSystem.Next(weather.Mode);
            if (_state != null) _state.Weather = weather.Mode;

            UpdateWeatherButton();
            OnMessage("Погода: " + WeatherSystem.Label(weather.Mode));
        }

        /// <summary>Включает и выключает звук.</summary>
        private void ToggleSound()
        {
            AudioSystem audio = UnityCompat.FindFirst<AudioSystem>();
            if (audio == null) return;

            audio.SoundEnabled = !audio.SoundEnabled;
            if (_state != null) _state.Sound = audio.SoundEnabled;

            UpdateSoundButton();
            OnMessage(audio.SoundEnabled ? "Звук включён." : "Звук выключен.");
        }

        private void UpdateSoundButton()
        {
            if (_soundButton == null || _soundButton.Label == null) return;

            AudioSystem audio = UnityCompat.FindFirst<AudioSystem>();
            string label = "Звук: " + (audio != null && audio.SoundEnabled ? "вкл" : "выкл");
            if (_soundButton.Label.text != label) _soundButton.Label.text = label;
        }

        private void UpdateWeatherButton()
        {
            if (_weatherButton == null || _weatherButton.Label == null) return;

            WeatherSystem weather = UnityCompat.FindFirst<WeatherSystem>();
            string label = "Погода: " + WeatherSystem.Label(weather != null ? weather.Mode : WeatherMode.Changing);
            if (_weatherButton.Label.text != label) _weatherButton.Label.text = label;
        }

        /// <summary>Переключает вид камеры и обновляет надпись в меню.</summary>
        private void ToggleCamera()
        {
            if (_camera == null) _camera = UnityCompat.FindFirst<PlayerCamera>();
            if (_camera == null) return;

            _camera.ToggleMode();
            UpdateCameraButton();
        }

        private void UpdateCameraButton()
        {
            if (_cameraButton == null || _cameraButton.Label == null) return;

            string label = _camera != null && _camera.IsFirstPerson
                ? "Камера: от 1-го лица"
                : "Камера: от 3-го лица";

            if (_cameraButton.Label.text != label) _cameraButton.Label.text = label;
        }

        // ---------------------------------------------------------------- действия

        private void Update()
        {
            Router.Process();

            if (_interactor == null) _interactor = UnityCompat.FindFirst<PlayerInteractor>();
            if (_camera == null) _camera = UnityCompat.FindFirst<PlayerCamera>();

            // Esc — открыть/закрыть меню.
#if ENABLE_INPUT_SYSTEM
            var keyboard = Keyboard.current;
            if (keyboard != null && keyboard.escapeKey.wasPressedThisFrame)
#else
            if (Input.GetKeyDown(KeyCode.Escape))
#endif
            {
                if (_shopOpen) CloseShop();
                else if (_menuOpen) CloseMenu();
                else OpenMenu();
            }

            if (_menuOpen || _shopOpen)
            {
                if (_touchControls != null) _touchControls.SetEnabled(false);
            }
            else if (_touchControls != null)
            {
                _touchControls.SetEnabled(true);
            }

            // Когда открыто окно, мышь не должна крутить камеру.
            if (_camera != null) _camera.FreeLookAllowed = !(_menuOpen || _shopOpen);

            UpdatePrompt();
            UpdateMission();
            UpdateCityEvent();
            UpdateSpeed();
            UpdateClock();
            UpdateToast();
            UpdateCameraButton();
            UpdateQualityButton();
            UpdateWeatherButton();
            UpdateSoundButton();
            UpdateFpsCounter();
        }

        private void OnDestroy()
        {
            GameEvents.MoneyChanged -= OnMoneyChanged;
            GameEvents.HealthChanged -= OnHealthChanged;
            GameEvents.WantedChanged -= OnWantedChanged;
            GameEvents.MessagePosted -= OnMessage;
        }

        private void UpdatePrompt()
        {
            if (_interactor == null)
            {
                _promptText.text = string.Empty;
                return;
            }

            bool inVehicle = _interactor.CurrentVehicle != null;
            string prompt = _interactor.Prompt;

            if (inVehicle)
            {
                if (string.IsNullOrEmpty(prompt))
                {
                    _promptText.text = "[E] Выйти из машины";
                    return;
                }

                _promptText.text = "[E] " + prompt + "   ·   [F] Выйти из машины";
                return;
            }

            _promptText.text = string.IsNullOrEmpty(prompt) ? string.Empty : "[E] " + prompt;
        }

        private void UpdateMission()
        {
            if (_missions == null) return;
            _missionText.text = _missions.StatusLine();
        }

        /// <summary>Строка активного городского события.</summary>
        private void UpdateCityEvent()
        {
            if (_eventText == null) return;
            _eventText.text = _cityEvents != null ? _cityEvents.StatusLine() : string.Empty;
        }

        private void UpdateSpeed()
        {
            VehicleController current = CurrentVehicle();
            if (current == null)
            {
                _speedText.text = string.Empty;
                return;
            }
            _speedText.text = $"{Mathf.RoundToInt(current.SpeedKmh)} км/ч";
        }

        /// <summary>Плавный счётчик кадров — чтобы видеть просадки на телефоне.</summary>
        private void UpdateFpsCounter()
        {
            if (!_showFps || _fpsText == null) return;

            float instant = 1f / Mathf.Max(0.0001f, Time.unscaledDeltaTime);
            _smoothedFps = Mathf.Lerp(_smoothedFps <= 0f ? instant : _smoothedFps, instant, 0.08f);
            _fpsText.text = Mathf.RoundToInt(_smoothedFps) + " FPS";
        }

        private void UpdateClock()
        {
            GameClock clock = UnityCompat.FindFirst<GameClock>();
            if (clock != null) _clockText.text = clock.FormatClock();
        }

        private void UpdateToast()
        {
            if (_toastTimer <= 0f) return;
            _toastTimer -= Time.deltaTime;
            if (_toastTimer <= 0f) _toastText.text = string.Empty;
        }

        private VehicleController CurrentVehicle()
        {
            return _interactor != null ? _interactor.CurrentVehicle : null;
        }

        // ---------------------------------------------------------------- реакции на события

        private void OnMoneyChanged(int value)
        {
            if (_moneyText != null) _moneyText.text = "$" + value;
        }

        private void OnHealthChanged(float value)
        {
            if (_hpFill != null) _hpFill.fillAmount = Mathf.Clamp01(value / 100f);
            if (_hpFill != null)
            {
                _hpFill.color = value > 55f ? new Color(0.35f, 0.8f, 0.4f) : (value > 25f ? new Color(0.95f, 0.75f, 0.25f) : new Color(0.85f, 0.25f, 0.3f));
            }
            if (_hpText != null) _hpText.text = "❤ " + Mathf.CeilToInt(value);
        }

        private void OnWantedChanged(int level)
        {
            if (_wantedText == null) return;
            _wantedText.text = level > 0 ? "РОЗЫСК " + new string('★', level) : string.Empty;
        }

        private void OnMessage(string text)
        {
            if (_toastText == null) return;
            _toastText.text = text;
            _toastTimer = 4f;
        }

        // ---------------------------------------------------------------- окна

        public void OpenShop()
        {
            _shopOpen = true;
            _selectedCarIndex = _state != null && _state.OwnedCarIndex >= 0
                ? Mathf.Clamp(_state.OwnedCarIndex, 0, VehicleCatalog.All.Length - 1)
                : 0;

            // Сначала собираем витрину, потом показываем окно: так камера
            // сразу смотрит на нужную машину, без лишнего кадра «в пустоту».
            RefreshShop();

            _shopPanel.gameObject.SetActive(true);
            if (_showroom != null) _showroom.SetActive(true);
        }

        public void CloseShop()
        {
            _shopOpen = false;
            _shopPanel.gameObject.SetActive(false);
            // Витрина не рендерится, пока окно закрыто — экономим батарею телефона.
            if (_showroom != null) _showroom.SetActive(false);
        }

        public void OpenMenu()
        {
            _menuOpen = true;
            _menuPanel.gameObject.SetActive(true);
        }

        /// <summary>Кнопка «≡» на телефоне открывает и закрывает окна.</summary>
        private void ToggleMenu()
        {
            if (_shopOpen) CloseShop();
            else if (_menuOpen) CloseMenu();
            else OpenMenu();
        }

        public void CloseMenu()
        {
            _menuOpen = false;
            _menuPanel.gameObject.SetActive(false);
        }

        public bool IsWindowOpen => _shopOpen || _menuOpen;

        // ---------------------------------------------------------------- покупки

        /// <summary>Покупка выбранной машины — отдельное действие после выбора в каталоге.</summary>
        private void BuySelectedCar()
        {
            if (_economy == null) return;
            string message;
            _economy.BuyCar(_selectedCarIndex, out message);
            OnMessage(message);
            RefreshShop();
        }

        private void Repair()
        {
            if (_economy == null) return;
            string message;
            _economy.Repair(out message);
            OnMessage(message);
            RefreshShop();
        }

        private void SaveGame()
        {
            OnMessage(GameBootstrap.Instance != null && GameBootstrap.Instance.SaveNow() ? "Прогресс сохранён." : "Не удалось сохранить.");
        }

        private void ResetProgress()
        {
            if (GameBootstrap.Instance != null) GameBootstrap.Instance.ResetProgress();
            OnMessage("Прогресс сброшен.");
        }
    }
}
