using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace LastCity
{
    /// <summary>
    /// Кнопка интерфейса, которая работает и мышью, и пальцем.
    /// Своя реализация вместо стандартного Button — так не нужен EventSystem
    /// и кнопки одинаково работают на компьютере и телефоне.
    /// </summary>
    public class UiButton
    {
        public RectTransform Rect;
        public Image Background;
        public Text Label;
        public Action OnClick;

        /// <summary>Вызывается в момент нажатия (удержание кнопки).</summary>
        public Action OnPress;

        /// <summary>Вызывается в момент отпускания кнопки.</summary>
        public Action OnRelease;

        /// <summary>Кнопка нажата прямо сейчас (для подсветки).</summary>
        public bool IsPressed;

        /// <summary>Кнопка активна (не нажата и не заблокирована).</summary>
        public bool Enabled = true;

        public void SetInteractable(bool value)
        {
            Enabled = value;
            if (Background != null)
            {
                Background.color = value ? new Color(1f, 1f, 1f, 1f) : new Color(1f, 1f, 1f, 0.4f);
            }
        }
    }

    /// <summary>
    /// Распределяет нажатия мыши и пальцев по кнопкам интерфейса.
    /// </summary>
    public class UiInputRouter
    {
        public readonly List<UiButton> Buttons = new List<UiButton>();

        private readonly Dictionary<int, UiButton> _touchButtons = new Dictionary<int, UiButton>();
        private UiButton _mouseButton;

        public void Register(UiButton button)
        {
            if (button != null) Buttons.Add(button);
        }

        public void Clear()
        {
            Buttons.Clear();
            _touchButtons.Clear();
            _mouseButton = null;
        }

        /// <summary>Проверяет ввод. Вызывается раз в кадр.</summary>
        public void Process()
        {
#if ENABLE_INPUT_SYSTEM
            var mouse = Mouse.current;
            if (mouse != null)
            {
                if (mouse.leftButton.wasPressedThisFrame)
                {
                    _mouseButton = FindAt(mouse.position.ReadValue());
                    if (_mouseButton != null)
                    {
                        _mouseButton.IsPressed = true;
                        _mouseButton.OnPress?.Invoke();
                    }
                }
                else if (mouse.leftButton.wasReleasedThisFrame)
                {
                    if (_mouseButton != null && _mouseButton.IsPressed)
                    {
                        if (_mouseButton.Enabled)
                        {
                            _mouseButton.OnClick?.Invoke();
                            if (AudioSystem.Instance != null) AudioSystem.Instance.PlayClick();
                        }
                        _mouseButton.OnRelease?.Invoke();
                        _mouseButton.IsPressed = false;
                    }
                    _mouseButton = null;
                }
            }

            var touchscreen = Touchscreen.current;
            if (touchscreen != null)
            {
                foreach (var touch in touchscreen.touches)
                {
                    int id = touch.touchId.ReadValue();
                    if (!touch.press.isPressed)
                    {
                        if (_touchButtons.TryGetValue(id, out UiButton released))
                        {
                            if (released.IsPressed)
                            {
                                if (released.Enabled) released.OnClick?.Invoke();
                                released.OnRelease?.Invoke();
                                released.IsPressed = false;
                            }
                            _touchButtons.Remove(id);
                        }
                        continue;
                    }

                    if (_touchButtons.ContainsKey(id)) continue;

                    UiButton hit = FindAt(touch.position.ReadValue());
                    if (hit == null) continue;
                    hit.IsPressed = true;
                    hit.OnPress?.Invoke();
                    _touchButtons[id] = hit;
                }
            }
#endif
        }

        /// <summary>Находит активную кнопку под точкой экрана.</summary>
        public UiButton FindAt(Vector2 screenPosition)
        {
            foreach (UiButton button in Buttons)
            {
                // Скрытая кнопка не должна ловить нажатия: на телефоне экранные
                // кнопки прячутся при открытии меню, а «Выход» — когда игрок не за рулём.
                if (button == null || button.Rect == null || !button.Enabled) continue;
                if (!button.Rect.gameObject.activeInHierarchy) continue;

                Vector2 local;
                if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(button.Rect, screenPosition, null, out local))
                {
                    continue;
                }

                if (button.Rect.rect.Contains(local)) return button;
            }
            return null;
        }
    }
}
