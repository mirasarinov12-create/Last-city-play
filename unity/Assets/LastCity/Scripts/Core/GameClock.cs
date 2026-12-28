using UnityEngine;

namespace LastCity
{
    /// <summary>
    /// Игровые часы и свет. Время идёт быстрее реального, поэтому смена дня
    /// заметна, но не надоедает за пять минут игры.
    /// </summary>
    public class GameClock : MonoBehaviour
    {
        /// <summary>Часы в игре: 0..24, где дробная часть — минуты.</summary>
        public float Hour = 16.8f;

        /// <summary>Сколько игровых часов проходит за одну реальную секунду.</summary>
        public float HoursPerSecond = 0.035f;

        private Light _sun;
        private Light _fill;
        private Color _dayAmbient = new Color(0.55f, 0.62f, 0.74f);
        private Color _nightAmbient = new Color(0.10f, 0.12f, 0.20f);
        private Color _daySun = new Color(1f, 0.94f, 0.84f);
        private Color _nightSun = new Color(0.32f, 0.40f, 0.62f);

        /// <summary>0 — глубокая ночь, 1 — полдень. Используется для окон и фонарей.</summary>
        public float Daylight { get; private set; } = 1f;

        public bool IsNight => Daylight < 0.28f;

        /// <summary>Солнце сцены: к нему применяются тени из настроек графики.</summary>
        public Light Sun => _sun;

        /// <summary>Насколько погода приглушает солнце: 0 — ясно, 1 — пасмурно.</summary>
        public float WeatherDim { get; set; }

        /// <summary>Вспышка молнии: добавляется к общему свету.</summary>
        public float Flash { get; set; }

        public void Configure(Light sun, Light fill)
        {
            _sun = sun;
            _fill = fill;

            // Второй источник — «луна»: он светит сбоку и остаётся включённым ночью.
            if (_fill != null) _fill.transform.rotation = Quaternion.Euler(52f, 35f, 0f);

            ApplyLighting();
        }

        private void Update()
        {
            Hour += HoursPerSecond * Time.deltaTime;
            if (Hour >= 24f) Hour -= 24f;
            ApplyLighting();
        }

        private void ApplyLighting()
        {
            // 0.0 — полночь, 6.0 — рассвет, 12.0 — полдень, 18.0 — закат, 22.0 — ночь
            float sunAngle = (Hour - 6f) / 12f * Mathf.PI; // 0..PI в течение дня
            float height = Mathf.Sin(sunAngle);
            Daylight = Mathf.Clamp01((height + 0.18f) / 0.55f);

            // Погода приглушает свет: в дождь и в облачную погоду солнце тусклое.
            float dim = Mathf.Clamp01(WeatherDim);

            if (_sun != null)
            {
                // Днём солнце высоко над горизонтом, ночью уходит под него и гаснет.
                _sun.transform.rotation = Quaternion.Euler(Mathf.Lerp(-24f, 74f, Daylight), -48f, 0f);
                _sun.color = Color.Lerp(_nightSun, _daySun, Daylight);
                _sun.intensity = Mathf.Lerp(0f, 2.1f, Daylight) * (1f - 0.6f * dim);
                _sun.enabled = _sun.intensity > 0.02f;
            }

            if (_fill != null)
            {
                _fill.intensity = Mathf.Lerp(0.22f, 0.55f, Daylight) * (1f - 0.35f * dim);
            }

            Color ambient = Color.Lerp(_nightAmbient, _dayAmbient, Daylight) * (1f - 0.45f * dim);
            Color flash = new Color(0.55f, 0.60f, 0.75f) * Mathf.Max(0f, Flash);
            ambient += flash;

            RenderSettings.ambientLight = ambient;
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = Color.Lerp(_nightAmbient, _dayAmbient, Daylight) * (1f - 0.45f * dim) + flash;
            RenderSettings.ambientEquatorColor = Color.Lerp(_nightAmbient, _dayAmbient * 0.9f, Daylight) * (1f - 0.45f * dim) + flash;
            RenderSettings.ambientGroundColor = Color.Lerp(_nightAmbient * 0.6f, _dayAmbient * 0.55f, Daylight) * (1f - 0.45f * dim);
        }

        public string FormatClock()
        {
            int h = Mathf.FloorToInt(Hour) % 24;
            int m = Mathf.FloorToInt((Hour - Mathf.Floor(Hour)) * 60f);
            return $"{h:00}:{m:00}";
        }
    }
}
