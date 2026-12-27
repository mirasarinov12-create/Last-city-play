using UnityEngine;

namespace LastCity
{
    /// <summary>Уровень графики. Подбирается под телефон игрока.</summary>
    public enum QualityPreset
    {
        /// <summary>Для слабых устройств: меньше объектов, без теней, ниже разрешение.</summary>
        Low = 0,

        /// <summary>Компромисс, который подходит большинству телефонов.</summary>
        Medium = 1,

        /// <summary>Всё включено: тени, дальний туман, полное число машин и людей.</summary>
        High = 2
    }

    /// <summary>
    /// Настройки графики под слабые устройства.
    ///
    /// Всё, что здесь собрано, меняется на лету и не требует перезапуска:
    /// частота кадров, тени, масштаб рендера, дальность тумана и число
    /// машин с прохожими. Пресет выбирается в меню и сохраняется вместе
    /// с прогрессом.
    /// </summary>
    public static class GraphicsQuality
    {
        /// <summary>Текущий уровень графики.</summary>
        public static QualityPreset Current { get; private set; } = QualityPreset.Medium;

        /// <summary>Сработало при смене уровня графики.</summary>
        public static event System.Action<QualityPreset> Changed;

        /// <summary>Человеческое название уровня.</summary>
        public static string Label(QualityPreset preset)
        {
            switch (preset)
            {
                case QualityPreset.Low: return "Низкое";
                case QualityPreset.High: return "Высокое";
                default: return "Среднее";
            }
        }

        /// <summary>Следующий уровень по кругу — так переключать удобнее на телефоне.</summary>
        public static QualityPreset Next()
        {
            switch (Current)
            {
                case QualityPreset.Low: return QualityPreset.Medium;
                case QualityPreset.High: return QualityPreset.Low;
                default: return QualityPreset.High;
            }
        }

        /// <summary>Меняет уровень графики и применяет его.</summary>
        public static void Set(QualityPreset preset)
        {
            bool changed = Current != preset;
            Current = preset;
            ApplyRenderSettings();
            if (changed) Changed?.Invoke(preset);
        }

        /// <summary>Применяет настройки рендера: кадры, тени, разрешение и туман.</summary>
        public static void ApplyRenderSettings()
        {
            bool mobile = Application.isMobilePlatform;

            // На телефоне вертикальная синхронизация ограничивает игру 30 кадрами,
            // поэтому на Android её выключают и упираются в targetFrameRate.
            QualitySettings.vSyncCount = mobile ? 0 : 1;

            switch (Current)
            {
                case QualityPreset.Low:
                    Application.targetFrameRate = 30;
                    ScalableBufferManager.ResizeBuffers(0.7f, 0.7f);
                    break;

                case QualityPreset.High:
                    Application.targetFrameRate = 60;
                    ScalableBufferManager.ResizeBuffers(1f, 1f);
                    break;

                default:
                    Application.targetFrameRate = 60;
                    ScalableBufferManager.ResizeBuffers(0.85f, 0.85f);
                    break;
            }

            RenderSettings.fogStartDistance = FogStartDistance;
            RenderSettings.fogEndDistance = FogEndDistance;
        }

        /// <summary>Число теней у солнца: на слабом устройстве их лучше убрать.</summary>
        public static LightShadows SunShadows =>
            Current == QualityPreset.Low ? LightShadows.None : LightShadows.Soft;

        /// <summary>Сколько машин в трафике при этом уровне графики.</summary>
        public static int TrafficCarCount
        {
            get
            {
                switch (Current)
                {
                    case QualityPreset.Low: return 4;
                    case QualityPreset.High: return GameConfig.TrafficCarCount;
                    default: return 6;
                }
            }
        }

        /// <summary>Сколько прохожих на улицах при этом уровне графики.</summary>
        public static int PedestrianCount
        {
            get
            {
                bool mobile = Application.isMobilePlatform;
                switch (Current)
                {
                    case QualityPreset.Low: return mobile ? 8 : 12;
                    case QualityPreset.High: return GameConfig.PedestrianCount;
                    default: return mobile ? 14 : 18;
                }
            }
        }
    }
}
