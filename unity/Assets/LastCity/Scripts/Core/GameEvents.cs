using System;

namespace LastCity
{
    /// <summary>
    /// Простая шина событий: система подписывается один раз, а игровые модули
    /// просто сообщают «что случилось», не зная, кто слушает.
    /// </summary>
    public static class GameEvents
    {
        /// <summary>Изменились деньги. Параметр: новая сумма.</summary>
        public static event Action<int> MoneyChanged;

        /// <summary>Изменилось здоровье. Параметр: новое значение 0..100.</summary>
        public static event Action<float> HealthChanged;

        /// <summary>Игрок умер.</summary>
        public static event Action PlayerDied;

        /// <summary>Игрок возродился.</summary>
        public static event Action PlayerRespawned;

        /// <summary>Короткое сообщение в HUD.</summary>
        public static event Action<string> MessagePosted;

        /// <summary>Изменился уровень розыска (0..3).</summary>
        public static event Action<int> WantedChanged;

        /// <summary>Сменилось активное задание (null — заданий нет).</summary>
        public static event Action<string> MissionChanged;

        /// <summary>Игрок сел в машину или вышел.</summary>
        public static event Action<bool> VehicleStateChanged;

        /// <summary>Изменилась текущая машина игрока.</summary>
        public static event Action<VehicleController> CurrentVehicleChanged;

        /// <summary>Игрок купил машину — параметр: индекс в каталоге.</summary>
        public static event Action<int> CarPurchased;

        /// <summary>Игрок сигналит: позиция машины и её направление.</summary>
        public static event Action<Vector3, Vector3> Horn;

        /// <summary>Игрок подошёл к патрулю и хочет открыть протокол.</summary>
        public static event Action PoliceProtocolRequested;

        public static void RaiseMoneyChanged(int value) => MoneyChanged?.Invoke(value);
        public static void RaiseHealthChanged(float value) => HealthChanged?.Invoke(value);
        public static void RaisePlayerDied() => PlayerDied?.Invoke();
        public static void RaisePlayerRespawned() => PlayerRespawned?.Invoke();
        public static void RaiseMessage(string text) => MessagePosted?.Invoke(text);
        public static void RaiseWantedChanged(int level) => WantedChanged?.Invoke(level);
        public static void RaiseMissionChanged(string text) => MissionChanged?.Invoke(text);
        public static void RaiseVehicleStateChanged(bool inVehicle) => VehicleStateChanged?.Invoke(inVehicle);
        public static void RaiseCurrentVehicleChanged(VehicleController vehicle) => CurrentVehicleChanged?.Invoke(vehicle);
        public static void RaiseCarPurchased(int index) => CarPurchased?.Invoke(index);
        public static void RaiseHorn(Vector3 position, Vector3 direction) => Horn?.Invoke(position, direction);
        public static void RaisePoliceProtocolRequested() => PoliceProtocolRequested?.Invoke();
    }
}
