using UnityEngine;

namespace LastCity
{
    /// <summary>
    /// Деньги, покупки, заправка, ремонт и лечение.
    /// Здесь собраны все операции, которые меняют состояние игрока.
    /// </summary>
    public class EconomyService : MonoBehaviour
    {
        public GameState State;

        /// <summary>Цена полного ремонта зависит от повреждений.</summary>
        public float RepairPrice(VehicleController vehicle)
        {
            if (vehicle == null) return 0f;
            float missing = Mathf.Max(0f, GameConfig.CarHealthMax - vehicle.Health);
            return Mathf.RoundToInt(missing * 12f);
        }

        /// <summary>Цена заправки до полного бака.</summary>
        public float RefuelPrice(VehicleController vehicle)
        {
            if (vehicle == null) return 0f;
            float missing = Mathf.Max(0f, GameConfig.FuelTankCapacity - vehicle.Fuel);
            return Mathf.RoundToInt(missing * GameConfig.FuelPricePerLiter);
        }

        public bool BuyCar(int index, out string message)
        {
            message = string.Empty;
            if (State == null) { message = "Нет состояния игры."; return false; }

            VehicleDefinition definition = VehicleCatalog.Get(index);
            if (definition == null) { message = "Такой машины нет."; return false; }

            if (State.OwnedCarIndex == index)
            {
                message = "Эта машина уже в гараже.";
                return false;
            }

            if (!State.TrySpend(definition.Price))
            {
                message = "Не хватает денег.";
                return false;
            }

            State.OwnedCarIndex = index;
            GameEvents.RaiseCarPurchased(index);
            message = $"Куплена машина «{definition.Name}». Она стоит на парковке автосалона.";
            return true;
        }

        public bool Refuel(out string message)
        {
            message = string.Empty;
            VehicleController vehicle = CurrentVehicle();
            if (vehicle == null) { message = "Сначала сядьте в машину."; return false; }

            int price = Mathf.RoundToInt(RefuelPrice(vehicle));
            if (price <= 0) { message = "Бак уже полный."; return false; }
            if (State == null || !State.TrySpend(price)) { message = "Не хватает денег на заправку."; return false; }

            vehicle.Fuel = GameConfig.FuelTankCapacity;
            message = $"Заправлено. −${price}";
            return true;
        }

        public bool Repair(out string message)
        {
            message = string.Empty;
            VehicleController vehicle = CurrentVehicle();
            if (vehicle == null) { message = "Сначала сядьте в машину."; return false; }

            int price = Mathf.RoundToInt(RepairPrice(vehicle));
            if (price <= 0) { message = "Машина в порядке."; return false; }
            if (State == null || !State.TrySpend(price)) { message = "Не хватает денег на ремонт."; return false; }

            vehicle.Health = GameConfig.CarHealthMax;
            message = $"Машина отремонтирована. −${price}";
            return true;
        }

        /// <summary>Лечение в больнице.</summary>
        public bool Heal(out string message)
        {
            message = string.Empty;
            if (State == null) { message = "Нет состояния игры."; return false; }
            if (State.Health >= 99.5f) { message = "Вы и так здоровы."; return false; }

            int price = 120;
            if (!State.TrySpend(price)) { message = "Не хватает денег на лечение."; return false; }

            State.Heal(100f);
            message = $"Выздоровел. −${price}";
            return true;
        }

        private VehicleController CurrentVehicle()
        {
            PlayerInteractor interactor = UnityCompat.FindFirst<PlayerInteractor>();
            return interactor != null ? interactor.CurrentVehicle : null;
        }
    }
}
