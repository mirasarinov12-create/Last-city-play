using UnityEngine;
using UnityEngine.UI;

namespace LastCity
{
    /// <summary>
    /// Экран загрузки: показывается, пока мир строится по кадрам.
    ///
    /// Без него на слабых телефонах игра выглядит «зависшей»: весь город
    /// создаётся кодом и на старте это занимает заметное время.
    /// </summary>
    public class LoadingScreen : MonoBehaviour
    {
        /// <summary>Высота полосы прогресса.</summary>
        private const float BarHeight = 26f;

        private Canvas _canvas;
        private Image _fill;
        private Text _status;
        private Text _percent;

        /// <summary>Создаёт экран загрузки поверх сцены.</summary>
        public static LoadingScreen Create(Transform parent)
        {
            var host = new GameObject("LoadingScreen");
            host.transform.SetParent(parent, false);

            var screen = host.AddComponent<LoadingScreen>();
            screen.BuildUi();
            return screen;
        }

        private void BuildUi()
        {
            _canvas = UiFactory.CreateCanvas("LoadingCanvas", transform, 100);

            Image backdrop = UiFactory.CreatePanel(_canvas.transform, "Backdrop", new Color(0.03f, 0.04f, 0.06f, 1f));
            UiFactory.Stretch(backdrop.rectTransform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);

            Text title = UiFactory.CreateText(_canvas.transform, "Title", "LAST CITY", 96, TextAnchor.MiddleCenter, Color.white);
            UiFactory.Place(title.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 150f), new Vector2(900f, 120f));

            Text subtitle = UiFactory.CreateText(_canvas.transform, "Subtitle", "ОТКРЫТЫЙ ГОРОД", 34, TextAnchor.MiddleCenter, new Color(0.55f, 0.68f, 0.82f));
            UiFactory.Place(subtitle.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 78f), new Vector2(900f, 44f));

            Image barBackground = UiFactory.CreatePanel(_canvas.transform, "BarBackground", new Color(0.12f, 0.14f, 0.18f, 1f));
            UiFactory.Place(barBackground.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 10f), new Vector2(760f, BarHeight));

            _fill = UiFactory.CreatePanel(barBackground.transform, "BarFill", new Color(0.35f, 0.72f, 0.95f, 1f));
            UiFactory.Stretch(_fill.rectTransform, Vector2.zero, Vector2.one, new Vector2(2f, 2f), new Vector2(-2f, -2f));
            _fill.type = Image.Type.Filled;
            _fill.fillMethod = Image.FillMethod.Horizontal;
            _fill.fillOrigin = (int)Image.OriginHorizontal.Left;
            _fill.fillAmount = 0f;

            _status = UiFactory.CreateText(_canvas.transform, "Status", string.Empty, 30, TextAnchor.MiddleCenter, new Color(0.8f, 0.86f, 0.92f));
            UiFactory.Place(_status.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -30f), new Vector2(900f, 40f));

            _percent = UiFactory.CreateText(_canvas.transform, "Percent", "0%", 26, TextAnchor.MiddleCenter, new Color(0.55f, 0.62f, 0.7f));
            UiFactory.Place(_percent.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -62f), new Vector2(400f, 34f));
        }

        /// <summary>Обновляет полосу прогресса и подпись.</summary>
        public void SetProgress(float value, string status)
        {
            float clamped = Mathf.Clamp01(value);
            if (_fill != null) _fill.fillAmount = clamped;
            if (_status != null && !string.IsNullOrEmpty(status)) _status.text = status;
            if (_percent != null) _percent.text = Mathf.RoundToInt(clamped * 100f) + "%";
        }

        /// <summary>Убирает экран загрузки.</summary>
        public void Hide()
        {
            if (_canvas != null) Destroy(_canvas.gameObject);
            _canvas = null;
            _fill = null;
            _status = null;
            _percent = null;
        }
    }
}
