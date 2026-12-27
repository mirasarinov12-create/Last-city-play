using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace LastCity
{
    /// <summary>
    /// Экранное управление для телефона: джойстик слева и кнопки справа.
    /// Джойстик работает и как газ/тормоз, когда игрок сидит в машине.
    /// </summary>
    public class MobileControls : MonoBehaviour
    {
        private const float JoystickRadius = 90f;

        private Image _joystickBase;
        private Image _joystickKnob;
        private RectTransform _joystickRect;
        private UiInputRouter _router;
        private readonly List<UiButton> _buttons = new List<UiButton>();

        private int _joystickTouchId = -1;
        private Vector2 _joystickOrigin;
        private int _lookTouchId = -1;
        private Vector2 _lookLastPosition;
        private bool _enabled = true;

        public bool Visible { get; private set; }

        /// <summary>Вызывается, когда игрок нажимает кнопку меню.</summary>
        public System.Action OnMenuRequested;

        public void Initialize(Canvas canvas, UiInputRouter router, System.Action onMenuRequested = null)
        {
            _router = router;
            OnMenuRequested = onMenuRequested;
            var root = new GameObject("TouchControls", typeof(RectTransform));
            root.transform.SetParent(canvas.transform, false);
            RectTransform rootRect = (RectTransform)root.transform;
            UiFactory.Stretch(rootRect, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);

            // Джойстик.
            _joystickBase = UiFactory.CreateCircle(root.transform, "JoystickBase", new Color(1f, 1f, 1f, 0.16f));
            _joystickRect = _joystickBase.rectTransform;
            UiFactory.Place(_joystickRect, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                GetJoystickRestPosition(), new Vector2(190f, 190f));

            _joystickKnob = UiFactory.CreateCircle(root.transform, "JoystickKnob", new Color(1f, 1f, 1f, 0.45f));
            UiFactory.Place(_joystickKnob.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                GetJoystickRestPosition(), new Vector2(84f, 84f));

            // Кнопки справа.
            CreateButton(root.transform, "Бег", new Vector2(1f, 0f), new Vector2(-120f, 120f), 110f, () =>
            {
                InputService.SetExternalRun(true);
            }, () => InputService.SetExternalRun(false));

            CreateButton(root.transform, "Тормоз", new Vector2(1f, 0f), new Vector2(-235f, 210f), 96f, () =>
            {
                InputService.SetExternalBrake(true);
            }, () => InputService.SetExternalBrake(false));

            CreateButton(root.transform, "E", new Vector2(1f, 0f), new Vector2(-120f, 300f), 104f, () =>
            {
                InputService.SetExternalAction(true);
            });

            CreateButton(root.transform, "Прыжок", new Vector2(1f, 0f), new Vector2(-255f, 330f), 100f, () =>
            {
                InputService.SetExternalJump(true);
            });

            CreateButton(root.transform, "Сигнал", new Vector2(1f, 0f), new Vector2(-255f, 60f), 88f, () =>
            {
                InputService.SetExternalHorn(true);
            });

            // Кнопка меню — на телефоне нет клавиши Esc.
            Image menuBackground = UiFactory.CreateCircle(root.transform, "Button_Меню", new Color(0.12f, 0.14f, 0.18f, 0.55f));
            UiFactory.Place(menuBackground.rectTransform, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-70f, -70f), new Vector2(84f, 84f));

            Text menuLabel = UiFactory.CreateText(menuBackground.transform, "Label", "≡", 44, TextAnchor.MiddleCenter, Color.white);
            UiFactory.Stretch(menuLabel.rectTransform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);

            var menuButton = new UiButton
            {
                Rect = menuBackground.rectTransform,
                Background = menuBackground,
                Label = menuLabel,
                OnClick = () => OnMenuRequested?.Invoke()
            };
            _buttons.Add(menuButton);
            if (_router != null) _router.Register(menuButton);

            SetVisible(false);
        }

        private Vector2 GetJoystickRestPosition()
        {
            RectTransform rootRect = (RectTransform)_joystickRect.parent;
            return new Vector2(-rootRect.rect.width * 0.5f + 150f, -rootRect.rect.height * 0.5f + 170f);
        }

        private void CreateButton(Transform parent, string label, Vector2 anchor, Vector2 position, float size,
                                  System.Action onPress, System.Action onRelease = null)
        {
            Image background = UiFactory.CreateCircle(parent, "Button_" + label, new Color(0.12f, 0.14f, 0.18f, 0.55f));
            UiFactory.Place(background.rectTransform, anchor, new Vector2(0.5f, 0.5f), position, new Vector2(size, size));

            Text text = UiFactory.CreateText(background.transform, "Label", label, 26, TextAnchor.MiddleCenter, Color.white);
            UiFactory.Stretch(text.rectTransform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);

            var button = new UiButton
            {
                Rect = background.rectTransform,
                Background = background,
                Label = text,
                OnPress = onPress,
                OnRelease = onRelease
            };

            _buttons.Add(button);
            if (_router != null) _router.Register(button);
        }

        public void SetVisible(bool visible)
        {
            Visible = visible;
            if (_joystickRect == null) return;
            _joystickRect.gameObject.SetActive(visible);
            if (_joystickKnob != null) _joystickKnob.gameObject.SetActive(visible);
            foreach (UiButton button in _buttons)
            {
                if (button.Rect != null) button.Rect.gameObject.SetActive(visible);
            }
            if (!visible)
            {
                ResetJoystick();
                ReleaseContinuousButtons();
            }
        }

        /// <summary>Джойстик не мешает меню магазина.</summary>
        public void SetEnabled(bool value)
        {
            _enabled = value;
            foreach (UiButton button in _buttons)
            {
                if (button != null) button.Enabled = value;
            }
            if (!value)
            {
                ResetJoystick();
                ReleaseContinuousButtons();
            }
        }

        private void ReleaseContinuousButtons()
        {
            InputService.SetExternalRun(false);
            InputService.SetExternalBrake(false);
            InputService.SetExternalAction(false);
            InputService.SetExternalHorn(false);
        }

        private void ResetJoystick()
        {
            _joystickTouchId = -1;
            InputService.SetExternalMove(Vector2.zero);
            if (_joystickKnob != null)
            {
                UiFactory.Place(_joystickKnob.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                    GetJoystickRestPosition(), new Vector2(84f, 84f));
            }
            if (_joystickRect != null)
            {
                _joystickRect.anchoredPosition = GetJoystickRestPosition();
            }
        }

        private void Update()
        {
#if ENABLE_INPUT_SYSTEM
            var touchscreen = Touchscreen.current;
            if (touchscreen == null) return;

            foreach (var touch in touchscreen.touches)
            {
                int id = touch.touchId.ReadValue();
                Vector2 position = touch.position.ReadValue();
                bool pressed = touch.press.isPressed;

                if (!pressed)
                {
                    if (id == _joystickTouchId) ResetJoystick();
                    if (id == _lookTouchId)
                    {
                        _lookTouchId = -1;
                        InputService.SetExternalLook(Vector2.zero);
                    }
                    continue;
                }

                if (id == _joystickTouchId)
                {
                    MoveJoystickTo(position);
                    UpdateKnob(position);
                    continue;
                }

                if (id == _lookTouchId)
                {
                    Vector2 delta = position - _lookLastPosition;
                    _lookLastPosition = position;
                    InputService.SetExternalLook(delta * 0.28f);
                    continue;
                }

                if (!_enabled || !Visible) continue;
                if (_router != null && _router.FindAt(position) != null) continue;

                // Левая нижняя часть экрана — виртуальный джойстик.
                if (position.x <= Screen.width * 0.45f && position.y <= Screen.height * 0.68f)
                {
                    _joystickTouchId = id;
                    _joystickOrigin = position;
                    MoveJoystickTo(position);
                    continue;
                }

                // Правая часть экрана — поворот камеры.
                if (position.x > Screen.width * 0.5f)
                {
                    _lookTouchId = id;
                    _lookLastPosition = position;
                }
            }
#endif
        }

        private void MoveJoystickTo(Vector2 screenPosition)
        {
            if (_joystickRect == null) return;
            Vector2 local;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(
                    (RectTransform)_joystickRect.parent, screenPosition, null, out local))
            {
                return;
            }

            Vector2 position = new Vector2(local.x, local.y);
            _joystickRect.anchoredPosition = position;
            if (_joystickKnob != null)
            {
                UiFactory.Place(_joystickKnob.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                    position, new Vector2(84f, 84f));
            }
        }

        private void UpdateKnob(Vector2 screenPosition)
        {
            Vector2 delta = screenPosition - _joystickOrigin;
            Vector2 clamped = Vector2.ClampMagnitude(delta, JoystickRadius);
            InputService.SetExternalMove(clamped / JoystickRadius);

            if (_joystickKnob != null)
            {
                Vector2 knobPosition = _joystickOrigin + clamped;
                RectTransform parent = (RectTransform)_joystickRect.parent;
                Vector2 local;
                if (RectTransformUtility.ScreenPointToLocalPointInRectangle(parent, knobPosition, null, out local))
                {
                    UiFactory.Place(_joystickKnob.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                        local, new Vector2(84f, 84f));
                }
            }
        }
    }
}