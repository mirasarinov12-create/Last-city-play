using UnityEngine;

namespace LastCity
{
    /// <summary>
    /// Все настройки игры в одном месте.
    /// Меняешь числа здесь — меняется поведение игры. Никаких «магических» чисел в коде.
    /// </summary>
    public static class GameConfig
    {
        // ---------- Мир ----------
        public const float CellPitch = 60f;       // расстояние между центрами соседних улиц
        public const float RoadHalfWidth = 7f;    // половина ширины проезжей части
        public const float SidewalkWidth = 4.5f;  // ширина тротуара
        public const float GroundSize = 420f;     // размер земельного полотна
        public const int RoadAxisCount = 4;       // 4 улицы по каждой оси -> 9 кварталов

        // ---------- Игрок ----------
        public const float PlayerWalkSpeed = 3.4f;
        public const float PlayerRunSpeed = 6.6f;
        public const float PlayerAcceleration = 20f;
        public const float PlayerAirControl = 0.35f;
        public const float PlayerJumpHeight = 1.15f;
        public const float Gravity = -24f;
        public const float PlayerRadius = 0.45f;
        public const float PlayerHeight = 1.75f;
        public const float InteractRange = 3.4f;

        // ---------- Камера ----------
        public const float CameraDistance = 6.4f;
        public const float CameraHeight = 2.0f;
        public const float CameraMinPitch = -38f;
        public const float CameraMaxPitch = 64f;
        public const float CameraSensitivity = 0.18f;
        public const float CameraMinDistance = 2.2f;
        public const float CameraMaxDistance = 11f;

        // Камера от первого лица: высота глаз, наклон и угол обзора.
        public const float CameraFirstPersonHeight = 1.66f;
        public const float CameraFirstPersonMinPitch = -78f;
        public const float CameraFirstPersonMaxPitch = 78f;
        public const float CameraFirstPersonFov = 72f;
        public const float CameraThirdPersonFov = 65f;

        // ---------- Машины ----------
        public const float CarHealthMax = 100f;
        public const float TrafficSpeedLimitKmh = 60f;
        public const float InteriorSpeedLimitKmh = 35f;
        public const float EnterExitRadius = 4.6f;

        // ---------- Трафик ----------
        /// <summary>Расстояние до центра перекрёстка, на котором решается поворот.</summary>
        public const float TrafficTurnDecisionDistance = 13f;

        /// <summary>Насколько близко машина должна подъехать к точке полосы, чтобы считать её пройденной.</summary>
        public const float TrafficLaneReachDistance = 3.2f;

        /// <summary>Вероятность повернуть на перекрёстке.</summary>
        public const float TrafficTurnChance = 0.35f;

        /// <summary>Ширина полосы, в которой машина считается «впереди».</summary>
        public const float TrafficLaneCheckWidth = 2.6f;

        // ---------- Взаимодействие ----------
        /// <summary>Насколько сбоку от машины можно дотянуться до объекта (косинус угла).</summary>
        public const float InteractCarMinDot = -0.35f;

        /// <summary>Насколько далеко от центра машины ищется объект взаимодействия.</summary>
        public const float InteractCarReach = 8f;

        // ---------- Городские события ----------
        /// <summary>Через сколько секунд после старта появляется первое событие.</summary>
        public const float CityEventFirstDelay = 25f;

        /// <summary>Минимальная пауза между событиями.</summary>
        public const float CityEventMinInterval = 50f;

        /// <summary>Максимальная пауза между событиями.</summary>
        public const float CityEventMaxInterval = 95f;

        // ---------- Сигнал ----------
        /// <summary>На каком расстоянии прохожие слышат сигнал.</summary>
        public const float HornReactionRadius = 18f;

        /// <summary>Ближе этого расстояния прохожие отходят от машины.</summary>
        public const float HornDodgeDistance = 7.5f;

        /// <summary>Сколько секунд прохожий отходит в сторону.</summary>
        public const float HornDodgeDuration = 2.4f;

        /// <summary>Сколько секунд прохожий смотрит на машину.</summary>
        public const float HornLookDuration = 1.5f;

        /// <summary>Скорость, с которой прохожий отходит в сторону.</summary>
        public const float HornDodgeSpeed = 2.2f;

        /// <summary>Пауза между сигналами, чтобы сигнал не срабатывал каждый кадр.</summary>
        public const float HornCooldown = 0.8f;

        /// <summary>Цвет вмятины на кузове.</summary>
        public static readonly Color DamageScarColor = new Color(0.16f, 0.17f, 0.19f);

        // ---------- Автобус ----------
        /// <summary>Скорость автобуса, м/с.</summary>
        public const float BusMaxSpeed = 8f;

        /// <summary>Сколько автобус стоит на остановке, с.</summary>
        public const float BusStopHold = 3.2f;

        /// <summary>За сколько секунд до отправления пассажиры садятся в автобус, с.</summary>
        public const float BusBoardTime = 1.2f;

        /// <summary>Сколько пассажир едет в автобусе, с.</summary>
        public const float BusRideTime = 18f;

        /// <summary>На каком расстоянии автобус считает себя у остановки, м.</summary>
        public const float BusStopDistance = 3.5f;

        /// <summary>На каком расстоянии автобус считает точку маршрута пройденной, м.</summary>
        public const float BusLaneReach = 3.2f;

        /// <summary>Смещение полосы от центра дороги, м.</summary>
        public const float RoadLaneOffset = 2.4f;

        /// <summary>Насколько навес остановки вынесен к краю дороги, м.</summary>
        public const float BusStopOffset = 1.6f;

        // ---------- Повреждения ----------
        /// <summary>С какого удара деталь кузова начинает темнеть (скорость удара, м/с).</summary>
        public const float DamagePanelImpact = 8f;

        /// <summary>Сколько ударов выдерживает деталь кузова до отрыва.</summary>
        public const int DamagePanelMaxHits = 3;

        /// <summary>Сколько искр вылетает при ударе.</summary>
        public const int DamageSparkCount = 6;

        /// <summary>Насколько сильно перекос кузова тянет машину в рулке.</summary>
        public const float DamageSteeringFault = 0.05f;

        /// <summary>Насколько прогибается деталь от ударов, градусы.</summary>
        public const float DamageDentAngle = 4f;

        /// <summary>Сколько живёт оторванная деталь на земле, с.</summary>
        public const float DebrisLifetime = 18f;

        /// <summary>Сколько живёт искра, с.</summary>
        public const float SparkLifetime = 1.4f;

        /// <summary>Сколько длится взрыв, с.</summary>
        public const float ExplosionDuration = 1.05f;

        /// <summary>Ускорение свободного падения для деталей, м/с².</summary>
        public const float DebrisGravity = 18f;

        /// <summary>Высота, на которой деталь лежит на асфальте, м.</summary>
        public const float DebrisGroundHeight = 0.12f;

        // ---------- Погода ----------
        /// <summary>Сколько капель дождя рисуется в сцене.</summary>
        public const int RainDropCount = 220;

        /// <summary>С какой скоростью падает капля, м/с.</summary>
        public const float RainFallSpeed = 26f;

        /// <summary>На какой высоте появляются капли над землёй, м.</summary>
        public const float RainHeight = 22f;

        /// <summary>Размер области вокруг игрока, в которой идёт дождь, м.</summary>
        public const float RainArea = 34f;

        /// <summary>Длина полосы дождя, м.</summary>
        public const float RainStreakLength = 0.9f;

        /// <summary>Ширина полосы дождя, м.</summary>
        public const float RainStreakWidth = 0.035f;

        /// <summary>С какой скоростью асфальт промокает и высыхает.</summary>
        public const float WeatherWetSpeed = 0.5f;

        /// <summary>Длина цикла погоды в режиме «меняется», с.</summary>
        public const float WeatherCycle = 120f;

        /// <summary>Какую часть цикла идёт дождь.</summary>
        public const float WeatherRainShare = 0.34f;

        // ---------- NPC ----------
        public const int PedestrianCount = 26;
        public const int TrafficCarCount = 8;
        public const float NpcTalkRange = 3.6f;

        // ---------- Экономика ----------
        public const int StartingMoney = 2500;
        public const float FuelPricePerLiter = 1.6f;
        public const float FuelTankCapacity = 55f;

        // ---------- Розыск ----------
        public const int MaxWantedLevel = 3;
        public const float WantedDecaySeconds = 32f;

        // ---------- Сохранение ----------
        public const string SaveFileName = "lastcity_save.json";
        public const string SaveBackupFileName = "lastcity_save.bak.json";
    }
}
