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
        private Image _menuPanel;
        private RectTransform _menuList;

        private MinimapRenderer _minimap;
        private MobileControls _touchControls;

        private GameState _state;
        private EconomyService _economy;
        private MissionManager _missions;
        private PlayerInteractor _interactor;
        private PlayerCamera _camera;

        private UiButton _cameraButton;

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
            _shopPanel = UiFactory.CreatePanel(_canvas.transform, "ShopPanel", new Color(0.05f, 0.06f, 0.09f, 0.94f));
            UiFactory.Place(_shopPanel.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(760f, 620f));

            Text title = UiFactory.CreateText(_shopPanel.transform, "Title", "АВТОСАЛОН", 42, TextAnchor.UpperCenter, Color.white);
            UiFactory.Place(title.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -26f), new Vector2(600f, 54f));

            _shopInfoText = UiFactory.CreateText(_shopPanel.transform, "Info", string.Empty, 24, TextAnchor.UpperLeft, new Color(0.8f, 0.85f, 0.9f));
            UiFactory.Place(_shopInfoText.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(30f, -92f), new Vector2(700f, 30f));

            _shopList = (RectTransform)new GameObject("List", typeof(RectTransform)).transform;
            _shopList.SetParent(_shopPanel.transform, false);
            UiFactory.Place(_shopList, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(30f, -134f), new Vector2(700f, 420f));

            UiButton close = CreateTextButton(_shopPanel.transform, "Закрыть", new Vector2(0.5f, 0f), new Vector2(0f, 30f), new Vector2(240f, 54f),
                () => CloseShop());
            close.Label.fontSize = 26;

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

            float y = 0f;
            for (int i = 0; i < VehicleCatalog.All.Length; i++)
            {
                VehicleDefinition definition = VehicleCatalog.All[i];
                bool owned = _state != null && _state.OwnedCarIndex == i;
                bool affordable = _state != null && _state.Money >= definition.Price;

                string label = owned
                    ? $"{definition.Name}  —  уже в гараже"
                    : $"{definition.Name}  —  ${definition.Price}";

                UiButton button = CreateTextButton(_shopList, label, new Vector2(0f, 1f), new Vector2(0f, -y), new Vector2(700f, 48f),
                    () => BuyCar(i));
                button.Label.fontSize = 24;
                button.Label.color = owned ? new Color(0.6f, 0.9f, 0.6f) : (affordable ? Color.white : new Color(0.75f, 0.55f, 0.55f));
                button.SetInteractable(!owned && affordable);

                y += 54f;
            }

            if (current != null)
            {
                UiButton refuel = CreateTextButton(_shopList, "Заправить (полный бак)", new Vector2(0f, 1f), new Vector2(0f, -y), new Vector2(700f, 48f),
                    () => Refuel());
                refuel.Label.fontSize = 24;
                y += 54f;

                UiButton repair = CreateTextButton(_shopList, "Починить машину", new Vector2(0f, 1f), new Vector2(0f, -y), new Vector2(700f, 48f),
                    () => Repair());
                repair.Label.fontSize = 24;
                y += 54f;
            }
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
            UiFactory.Place(_menuPanel.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(560f, 540f));

            Text title = UiFactory.CreateText(_menuPanel.transform, "Title", "LAST CITY", 46, TextAnchor.UpperCenter, Color.white);
            UiFactory.Place(title.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -28f), new Vector2(500f, 60f));

            Text subtitle = UiFactory.CreateText(_menuPanel.transform, "Sub", "ОТКРЫТЫЙ ГОРОД · 3D", 24, TextAnchor.UpperCenter, new Color(0.7f, 0.8f, 0.9f));
            UiFactory.Place(subtitle.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -88f), new Vector2(500f, 32f));

            _menuList = (RectTransform)new GameObject("List", typeof(RectTransform)).transform;
            _menuList.SetParent(_menuPanel.transform, false);
            UiFactory.Place(_menuList, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -140f), new Vector2(460f, 330f));

            CreateTextButton(_menuList, "Продолжить", new Vector2(0.5f, 1f), new Vector2(0f, 0f), new Vector2(460f, 50f), () => CloseMenu());

            _cameraButton = CreateTextButton(_menuList, "Камера: от 3-го лица", new Vector2(0.5f, 1f), new Vector2(0f, -58f),
                new Vector2(460f, 50f), () => ToggleCamera());
            _cameraButton.Label.fontSize = 24;

            CreateTextButton(_menuList, "Автосалон", new Vector2(0.5f, 1f), new Vector2(0f, -116f), new Vector2(460f, 50f), () =>
            {
                CloseMenu();
                OpenShop();
            });
            CreateTextButton(_menuList, "Сохранить", new Vector2(0.5f, 1f), new Vector2(0f, -174f), new Vector2(460f, 50f), () => SaveGame());
            CreateTextButton(_menuList, "Сбросить прогресс", new Vector2(0.5f, 1f), new Vector2(0f, -232f), new Vector2(460f, 50f), () => ResetProgress());

            _menuPanel.gameObject.SetActive(false);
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
            UpdateSpeed();
            UpdateClock();
            UpdateToast();
            UpdateCameraButton();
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
            _shopPanel.gameObject.SetActive(true);
            RefreshShop();
        }

        public void CloseShop()
        {
            _shopOpen = false;
            _shopPanel.gameObject.SetActive(false);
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

        private void BuyCar(int index)
        {
            if (_economy == null) return;
            string message;
            if (_economy.BuyCar(index, out message))
            {
                OnMessage(message);
                RefreshShop();
            }
            else
            {
                OnMessage(message);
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
