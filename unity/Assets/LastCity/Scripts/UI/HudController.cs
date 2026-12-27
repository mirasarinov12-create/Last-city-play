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
        private Text _promptText;
        private Text _toastText;
        private Text _speedText;
        private Text _shopInfoText;

        private Image _shopPanel;
        private RectTransform _shopList;
        private RawImage _carPreviewImage;
        private Camera _carPreviewCamera;
        private RenderTexture _carPreviewTexture;
        private Transform _carPreviewStage;
        private Transform _carPreviewModel;
        private Text _carPreviewName;
        private Text _carPreviewStats;
        private UiButton _buySelectedCarButton;
        private int _selectedCarIndex;
        private Image _menuPanel;
        private RectTransform _menuList;

        private MinimapRenderer _minimap;
        private MobileControls _touchControls;

        private GameState _state;
        private EconomyService _economy;
        private MissionManager _missions;
        private PlayerInteractor _interactor;

        private float _toastTimer;
        private bool _shopOpen;
        private bool _menuOpen;

        public void Initialize(GameState state, EconomyService economy, MissionManager missions)
        {
            _state = state;
            _economy = economy;
            _missions = missions;

            _canvas = UiFactory.CreateCanvas("HUD", transform, 10);
            BuildTopBar();
            BuildPromptArea();
            BuildShopPanel();
            BuildMenuPanel();

            _minimap = gameObject.AddComponent<MinimapRenderer>();
            _minimap.Initialize(_canvas.transform);

            _touchControls = gameObject.AddComponent<MobileControls>();
            _touchControls.Initialize(_canvas, Router, OpenMenu);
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

            _speedText = UiFactory.CreateText(_canvas.transform, "Speed", string.Empty, 34, TextAnchor.LowerRight, new Color(1f, 0.9f, 0.5f));
            UiFactory.Place(_speedText.rectTransform, new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-240f, 240f), new Vector2(200f, 44f));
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
            _shopPanel = UiFactory.CreatePanel(_canvas.transform, "ShopPanel", new Color(0.035f, 0.045f, 0.065f, 0.98f));
            UiFactory.Place(_shopPanel.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1220f, 760f));

            Text title = UiFactory.CreateText(_shopPanel.transform, "Title", "АВТОСАЛОН  /  ВЫБЕРИ СВОЙ АВТОМОБИЛЬ", 38, TextAnchor.UpperCenter, Color.white);
            UiFactory.Place(title.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -24f), new Vector2(1120f, 54f));

            _shopInfoText = UiFactory.CreateText(_shopPanel.transform, "Info", string.Empty, 23, TextAnchor.UpperLeft, new Color(0.72f, 0.82f, 0.92f));
            UiFactory.Place(_shopInfoText.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(30f, -88f), new Vector2(420f, 34f));

            Image listPanel = UiFactory.CreatePanel(_shopPanel.transform, "VehicleListPanel", new Color(0.075f, 0.09f, 0.12f, 0.98f));
            UiFactory.Place(listPanel.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(28f, -132f), new Vector2(410f, 530f));

            Text listTitle = UiFactory.CreateText(listPanel.transform, "ListTitle", "КАТАЛОГ", 24, TextAnchor.MiddleLeft, new Color(0.55f, 0.78f, 0.95f));
            UiFactory.Place(listTitle.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(18f, -18f), new Vector2(360f, 36f));

            _shopList = (RectTransform)new GameObject("List", typeof(RectTransform)).transform;
            _shopList.SetParent(listPanel.transform, false);
            UiFactory.Place(_shopList, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(14f, -62f), new Vector2(382f, 440f));

            Image previewPanel = UiFactory.CreatePanel(_shopPanel.transform, "VehiclePreviewPanel", new Color(0.075f, 0.09f, 0.12f, 0.98f));
            UiFactory.Place(previewPanel.rectTransform, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-28f, -132f), new Vector2(750f, 530f));

            Text previewHeading = UiFactory.CreateText(previewPanel.transform, "PreviewHeading", "ОБЗОР АВТОМОБИЛЯ", 23, TextAnchor.MiddleLeft, new Color(0.55f, 0.78f, 0.95f));
            UiFactory.Place(previewHeading.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(20f, -16f), new Vector2(690f, 34f));

            _carPreviewImage = new GameObject("Car3DPreview", typeof(RectTransform)).AddComponent<RawImage>();
            _carPreviewImage.transform.SetParent(previewPanel.transform, false);
            _carPreviewImage.color = Color.white;
            _carPreviewImage.raycastTarget = false;
            UiFactory.Place(_carPreviewImage.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -58f), new Vector2(700f, 330f));

            _carPreviewName = UiFactory.CreateText(previewPanel.transform, "VehicleName", "Седан", 32, TextAnchor.MiddleCenter, Color.white);
            UiFactory.Place(_carPreviewName.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -402f), new Vector2(690f, 42f));

            _carPreviewStats = UiFactory.CreateText(previewPanel.transform, "VehicleStats", string.Empty, 21, TextAnchor.MiddleCenter, new Color(0.75f, 0.82f, 0.9f));
            UiFactory.Place(_carPreviewStats.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -445f), new Vector2(690f, 34f));

            _buySelectedCarButton = CreateTextButton(previewPanel.transform, "КУПИТЬ АВТОМОБИЛЬ", new Vector2(0f, 1f), new Vector2(165f, -462f), new Vector2(420f, 58f),
                () => BuySelectedCar());
            _buySelectedCarButton.Label.alignment = TextAnchor.MiddleCenter;
            _buySelectedCarButton.Label.fontSize = 26;
            _buySelectedCarButton.Background.color = new Color(0.12f, 0.36f, 0.27f, 1f);

            UiButton close = CreateTextButton(_shopPanel.transform, "ЗАКРЫТЬ", new Vector2(0f, 1f), new Vector2(30f, -672f), new Vector2(250f, 58f),
                () => CloseShop());
            close.Label.alignment = TextAnchor.MiddleCenter;
            close.Label.fontSize = 25;

            CreatePreviewStage();
            _shopPanel.gameObject.SetActive(false);
        }

        private void CreatePreviewStage()
        {
            _carPreviewTexture = new RenderTexture(768, 384, 16, RenderTextureFormat.ARGB32)
            {
                name = "LAST_CITY_CarPreview",
                antiAliasing = 2,
                useMipMap = false,
                autoGenerateMips = false
            };
            _carPreviewTexture.Create();
            _carPreviewImage.texture = _carPreviewTexture;

            _carPreviewStage = new GameObject("CarPreviewStage").transform;
            _carPreviewStage.position = new Vector3(0f, -500f, 0f);

            GameObject cameraObject = new GameObject("CarPreviewCamera");
            cameraObject.transform.SetParent(_carPreviewStage, false);
            cameraObject.transform.localPosition = new Vector3(5.2f, 2.8f, 7.2f);
            cameraObject.transform.LookAt(_carPreviewStage.position + new Vector3(0f, 1f, 0f));
            _carPreviewCamera = cameraObject.AddComponent<Camera>();
            _carPreviewCamera.clearFlags = CameraClearFlags.SolidColor;
            _carPreviewCamera.backgroundColor = new Color(0.035f, 0.055f, 0.08f, 1f);
            _carPreviewCamera.fieldOfView = 30f;
            _carPreviewCamera.nearClipPlane = 0.1f;
            _carPreviewCamera.farClipPlane = 100f;
            _carPreviewCamera.cullingMask = 1 << 31;
            _carPreviewCamera.targetTexture = _carPreviewTexture;
            _carPreviewCamera.enabled = false;

            GameObject keyLightObject = new GameObject("CarPreviewKeyLight");
            keyLightObject.transform.SetParent(_carPreviewStage, false);
            keyLightObject.transform.rotation = Quaternion.Euler(38f, -32f, 0f);
            Light keyLight = keyLightObject.AddComponent<Light>();
            keyLight.type = LightType.Directional;
            keyLight.intensity = 1.5f;
            keyLight.color = new Color(1f, 0.91f, 0.78f);
            keyLight.cullingMask = 1 << 31;

            GameObject fillLightObject = new GameObject("CarPreviewFillLight");
            fillLightObject.transform.SetParent(_carPreviewStage, false);
            fillLightObject.transform.rotation = Quaternion.Euler(18f, 145f, 0f);
            Light fillLight = fillLightObject.AddComponent<Light>();
            fillLight.type = LightType.Directional;
            fillLight.intensity = 0.65f;
            fillLight.color = new Color(0.55f, 0.72f, 1f);
            fillLight.cullingMask = 1 << 31;
        }

        private void SetPreviewLayer(Transform root, int layer)
        {
            root.gameObject.layer = layer;
            foreach (Transform child in root) SetPreviewLayer(child, layer);
        }

        private void ShowVehiclePreview(int index)
        {
            VehicleDefinition definition = VehicleCatalog.Get(index);
            if (definition == null) return;

            if (_carPreviewModel != null) Destroy(_carPreviewModel.gameObject);
            GameObject model = VehicleFactory.Create(definition, _carPreviewStage);
            _carPreviewModel = model.transform;
            _carPreviewModel.localPosition = Vector3.zero;
            _carPreviewModel.localRotation = Quaternion.Euler(0f, -22f, 0f);
            SetPreviewLayer(_carPreviewModel, 31);

            bool owned = _state != null && _state.OwnedCarIndex == index;
            bool affordable = _state != null && _state.Money >= definition.Price;
            _carPreviewName.text = definition.Name.ToUpperInvariant() + (owned ? "  ·  В ГАРАЖЕ" : string.Empty);
            _carPreviewStats.text = "МАКС. СКОРОСТЬ  " + Mathf.RoundToInt(definition.MaxSpeed * 3.6f) +
                " КМ/Ч     ·     РАЗГОН  " + definition.Acceleration.ToString("0.0") +
                " М/С²     ·     ЦЕНА  " + (definition.Price == 0 ? "БЕСПЛАТНО" : "$" + definition.Price);

            if (owned)
            {
                _buySelectedCarButton.Label.text = "УЖЕ В ГАРАЖЕ";
                _buySelectedCarButton.SetInteractable(false);
            }
            else
            {
                _buySelectedCarButton.Label.text = affordable
                    ? "КУПИТЬ  ·  $" + definition.Price
                    : "НЕДОСТАТОЧНО СРЕДСТВ  ·  $" + definition.Price;
                _buySelectedCarButton.SetInteractable(affordable);
            }
        }

        private void SelectCar(int index)
        {
            _selectedCarIndex = Mathf.Clamp(index, 0, VehicleCatalog.All.Length - 1);
            RefreshShop();
        }

        private void RefreshShop()
        {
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
            string info = "БАЛАНС  $" + (_state != null ? _state.Money : 0);
            if (current != null) info += "    ·    ТОПЛИВО  " + current.Fuel.ToString("0") + " Л    ·    СОСТОЯНИЕ  " + current.Health.ToString("0") + "%";
            _shopInfoText.text = info;

            for (int i = 0; i < VehicleCatalog.All.Length; i++)
            {
                VehicleDefinition definition = VehicleCatalog.All[i];
                int selectedIndex = i;
                bool owned = _state != null && _state.OwnedCarIndex == i;
                bool selected = i == _selectedCarIndex;
                string status = owned ? "  ·  В ГАРАЖЕ" : "  ·  $" + definition.Price;
                string label = (selected ? "▶  " : "    ") + definition.Name + status;
                UiButton button = CreateTextButton(_shopList, label, new Vector2(0f, 1f),
                    new Vector2(0f, -i * 52f), new Vector2(382f, 46f), () => SelectCar(selectedIndex));
                button.Label.fontSize = 20;
                button.Label.color = selected ? Color.white : (owned ? new Color(0.55f, 0.88f, 0.62f) : new Color(0.78f, 0.84f, 0.9f));
                button.Background.color = selected ? new Color(0.12f, 0.31f, 0.43f, 1f) : new Color(0.12f, 0.15f, 0.19f, 1f);
            }

            if (current != null)
            {
                UiButton repair = CreateTextButton(_shopList, "ПОЧИНИТЬ ТЕКУЩУЮ МАШИНУ", new Vector2(0f, 1f),
                    new Vector2(0f, -VehicleCatalog.All.Length * 52f - 8f), new Vector2(382f, 46f), () => Repair());
                repair.Label.fontSize = 19;
                repair.Label.alignment = TextAnchor.MiddleCenter;
            }

            ShowVehiclePreview(_selectedCarIndex);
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
            UiFactory.Place(_menuPanel.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(560f, 460f));

            Text title = UiFactory.CreateText(_menuPanel.transform, "Title", "LAST CITY", 46, TextAnchor.UpperCenter, Color.white);
            UiFactory.Place(title.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -28f), new Vector2(500f, 60f));

            Text subtitle = UiFactory.CreateText(_menuPanel.transform, "Sub", "ОТКРЫТЫЙ ГОРОД · 3D", 24, TextAnchor.UpperCenter, new Color(0.7f, 0.8f, 0.9f));
            UiFactory.Place(subtitle.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -88f), new Vector2(500f, 32f));

            _menuList = (RectTransform)new GameObject("List", typeof(RectTransform)).transform;
            _menuList.SetParent(_menuPanel.transform, false);
            UiFactory.Place(_menuList, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -140f), new Vector2(460f, 260f));

            CreateTextButton(_menuList, "Продолжить", new Vector2(0.5f, 1f), new Vector2(0f, 0f), new Vector2(460f, 50f), () => CloseMenu());
            CreateTextButton(_menuList, "Автосалон", new Vector2(0.5f, 1f), new Vector2(0f, -58f), new Vector2(460f, 50f), () =>
            {
                CloseMenu();
                OpenShop();
            });
            CreateTextButton(_menuList, "Сохранить", new Vector2(0.5f, 1f), new Vector2(0f, -116f), new Vector2(460f, 50f), () => SaveGame());
            CreateTextButton(_menuList, "Сбросить прогресс", new Vector2(0.5f, 1f), new Vector2(0f, -174f), new Vector2(460f, 50f), () => ResetProgress());

            _menuPanel.gameObject.SetActive(false);
        }

        // ---------------------------------------------------------------- действия

        private void Update()
        {
            Router.Process();

            if (_interactor == null) _interactor = UnityCompat.FindFirst<PlayerInteractor>();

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

            if (_shopOpen && _carPreviewModel != null)
            {
                _carPreviewModel.Rotate(Vector3.up, 12f * Time.deltaTime, Space.World);
            }

            UpdatePrompt();
            UpdateMission();
            UpdateSpeed();
            UpdateClock();
            UpdateToast();
        }

        private void UpdatePrompt()
        {
            string prompt = _interactor != null ? _interactor.Prompt : string.Empty;
            _promptText.text = string.IsNullOrEmpty(prompt) ? string.Empty : "[E] " + prompt;
        }

        private void UpdateMission()
        {
            if (_missions == null) return;
            _missionText.text = _missions.StatusLine();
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
            _selectedCarIndex = _state != null ? Mathf.Clamp(_state.OwnedCarIndex, 0, VehicleCatalog.All.Length - 1) : 0;
            _shopPanel.gameObject.SetActive(true);
            if (_carPreviewCamera != null) _carPreviewCamera.enabled = true;
            RefreshShop();
        }

        public void CloseShop()
        {
            _shopOpen = false;
            _shopPanel.gameObject.SetActive(false);
            if (_carPreviewCamera != null) _carPreviewCamera.enabled = false;
        }

        private void OnDestroy()
        {
            GameEvents.MoneyChanged -= OnMoneyChanged;
            GameEvents.HealthChanged -= OnHealthChanged;
            GameEvents.WantedChanged -= OnWantedChanged;
            GameEvents.MessagePosted -= OnMessage;

            if (_carPreviewCamera != null) _carPreviewCamera.targetTexture = null;
            if (_carPreviewTexture != null)
            {
                _carPreviewTexture.Release();
                Destroy(_carPreviewTexture);
            }
            if (_carPreviewStage != null) Destroy(_carPreviewStage.gameObject);
        }

        public void OpenMenu()
        {
            _menuOpen = true;
            _menuPanel.gameObject.SetActive(true);
        }

        public void CloseMenu()
        {
            _menuOpen = false;
            _menuPanel.gameObject.SetActive(false);
        }

        public bool IsWindowOpen => _shopOpen || _menuOpen;

        // ---------------------------------------------------------------- покупки

        private void BuySelectedCar()
        {
            if (_economy == null) return;
            string message;
            if (_economy.BuyCar(_selectedCarIndex, out message))
            {
                if (GameBootstrap.Instance != null)
                {
                    GameBootstrap.Instance.SpawnPlayerCar(_state.OwnedCarIndex);
                }
                OnMessage(message);
                RefreshShop();
            }
            else
            {
                OnMessage(message);
                RefreshShop();
            }
        }

        private void Refuel()
        {
            if (_economy == null) return;
            string message;
            _economy.Refuel(out message);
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
