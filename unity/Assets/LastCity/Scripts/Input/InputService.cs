using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace LastCity
{
    /// <summary>
    /// Единая точка ввода: клавиатура, мышь и экранные кнопки сводятся к
    /// простым свойствам. Игровому коду не нужно знать, откуда пришла команда.
    /// </summary>
    public static class InputService
    {
        // Значения от экранных кнопок (виртуальный стик и кнопки).
        private static Vector2 _externalMove;
        private static Vector2 _externalLook;
        private static bool _externalAction;
        private static bool _externalRun;
        private static bool _externalJump;
        private static bool _externalBrake;
        private static bool _externalHorn;
        private static bool _externalCameraToggle;
        private static bool _externalExit;

        /// <summary>Вектор движения: -1..1 по осям X (вправо) и Z (вперёд).</summary>
        public static Vector2 Move { get; private set; }

        /// <summary>Смещение камеры за кадр (мышь или палец).</summary>
        public static Vector2 Look { get; private set; }

        public static bool Run { get; private set; }
        public static bool Jump { get; private set; }
        public static bool Action { get; private set; }
        public static bool Brake { get; private set; }
        public static bool Horn { get; private set; }

        /// <summary>Одноразовый запрос: сменить вид камеры.</summary>
        public static bool CameraToggle { get; private set; }

        /// <summary>Одноразовый запрос: выйти из машины.</summary>
        public static bool Exit { get; private set; }

        /// <summary>Камера управляется мышью только при зажатой правой кнопке.</summary>
        public static bool LookHeld { get; private set; }

        /// <summary>Свободный обзор мышью без зажатой кнопки (вид от первого лица).</summary>
        public static bool FreeLook { get; private set; }

        /// <summary>Колесо мыши: значение прокрутки за кадр.</summary>
        public static float Zoom { get; private set; }

        /// <summary>Разрешён ли ввод с экрана (телефон/планшет).</summary>
        public static bool TouchControlsEnabled { get; set; }

        public static void SetExternalMove(Vector2 value) => _externalMove = value;
        public static void SetExternalLook(Vector2 value) => _externalLook = value;
        public static void SetExternalAction(bool value) => _externalAction = value;
        public static void SetExternalRun(bool value) => _externalRun = value;
        public static void SetExternalJump(bool value) => _externalJump = value;
        public static void SetExternalBrake(bool value) => _externalBrake = value;
        public static void SetExternalHorn(bool value) => _externalHorn = value;
        public static void SetExternalCameraToggle(bool value) => _externalCameraToggle = value;
        public static void SetExternalExit(bool value) => _externalExit = value;

        /// <summary>Включает или выключает свободный обзор мышью.</summary>
        public static void SetFreeLook(bool value) => FreeLook = value;

        public static void Update()
        {
            Vector2 move = _externalMove;
            Vector2 look = _externalLook;
            bool run = _externalRun;
            bool jump = _externalJump;
            bool action = _externalAction;
            bool brake = _externalBrake;
            bool horn = _externalHorn;
            bool cameraToggle = _externalCameraToggle;
            bool exit = _externalExit;
            bool lookHeld = false;
            float zoom = 0f;

#if ENABLE_INPUT_SYSTEM
            var keyboard = Keyboard.current;
            if (keyboard != null)
            {
                if (keyboard.wKey.isPressed || keyboard.upArrowKey.isPressed) move.y += 1f;
                if (keyboard.sKey.isPressed || keyboard.downArrowKey.isPressed) move.y -= 1f;
                if (keyboard.dKey.isPressed || keyboard.rightArrowKey.isPressed) move.x += 1f;
                if (keyboard.aKey.isPressed || keyboard.leftArrowKey.isPressed) move.x -= 1f;

                run |= keyboard.leftShiftKey.isPressed;
                jump |= keyboard.spaceKey.wasPressedThisFrame;
                action |= keyboard.eKey.wasPressedThisFrame;
                // Ручной тормоз в машине: пробел или левый Ctrl.
                // S не используется — он и так означает задний ход.
                brake |= keyboard.spaceKey.isPressed || keyboard.leftCtrlKey.isPressed;
                horn |= keyboard.hKey.wasPressedThisFrame;
                cameraToggle |= keyboard.vKey.wasPressedThisFrame;
                exit |= keyboard.fKey.wasPressedThisFrame;
            }

            var mouse = Mouse.current;
            if (mouse != null)
            {
                lookHeld = mouse.rightButton.isPressed;
                if (lookHeld || FreeLook) look += mouse.delta.ReadValue() * 0.06f;
                zoom = -mouse.scroll.ReadValue().y * 0.02f;
            }
#else
            // Если пакет Input System не установлен, работаем со старым Input.
            if (Input.GetKey(KeyCode.W) || Input.GetKey(KeyCode.UpArrow)) move.y += 1f;
            if (Input.GetKey(KeyCode.S) || Input.GetKey(KeyCode.DownArrow)) move.y -= 1f;
            if (Input.GetKey(KeyCode.D) || Input.GetKey(KeyCode.RightArrow)) move.x += 1f;
            if (Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.LeftArrow)) move.x -= 1f;
            run |= Input.GetKey(KeyCode.LeftShift);
            jump |= Input.GetKeyDown(KeyCode.Space);
            action |= Input.GetKeyDown(KeyCode.E);
            horn |= Input.GetKeyDown(KeyCode.H);
            cameraToggle |= Input.GetKeyDown(KeyCode.V);
            exit |= Input.GetKeyDown(KeyCode.F);
            lookHeld = Input.GetMouseButton(1);
            if (lookHeld || FreeLook) look += new Vector2(Input.GetAxis("Mouse X"), Input.GetAxis("Mouse Y")) * 0.08f;
            zoom = Input.mouseScrollDelta.y * 0.02f;
#endif

            Move = Vector2.ClampMagnitude(move, 1f);
            Look = look;
            Run = run;
            Jump = jump;
            Action = action;
            Brake = brake;
            Horn = horn;
            CameraToggle = cameraToggle;
            Exit = exit;
            LookHeld = lookHeld;
            Zoom = zoom;

            // Одноразовые экранные команды сбрасываем сразу после чтения:
            // так нажатие срабатывает ровно один раз, но не теряется между кадрами
            // (экранные кнопки обрабатываются позже, чем этот метод).
            _externalJump = false;
            _externalAction = false;
            _externalHorn = false;
            _externalCameraToggle = false;
            _externalExit = false;
        }

        /// <summary>Сбрасывает состояние «одноразовых» нажатий. Вызывается в конце кадра.</summary>
        public static void EndFrame()
        {
            Jump = false;
            Action = false;
            Horn = false;
            CameraToggle = false;
            Exit = false;
        }
    }
}
