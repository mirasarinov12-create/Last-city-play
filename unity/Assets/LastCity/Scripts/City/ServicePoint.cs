using UnityEngine;

namespace LastCity
{
    /// <summary>Тип точки обслуживания.</summary>
    public enum ServicePointType
    {
        CarShop,
        FuelStation,
        Hospital,
        Market,
        PoliceStation
    }

    /// <summary>
    /// Место, где игрок может что-то купить или починить: автосалон, заправка,
    /// больница, маркет, полиция. Это обычный класс данных, а не MonoBehaviour.
    /// </summary>
    public class ServicePoint
    {
        public ServicePointType Type;
        public string Name;
        public Vector3 Position;
        public Vector3 Facing;
        public GameObject Root;

        /// <summary>Сколько стоит заправить машину полностью.</summary>
        public float FullFuelPrice => GameConfig.FuelTankCapacity * GameConfig.FuelPricePerLiter;

        public ServicePoint(ServicePointType type, string name, Vector3 position, Vector3 facing)
        {
            Type = type;
            Name = name;
            Position = position;
            Facing = facing.normalized;
        }

        public float DistanceTo(Vector3 point) => Vector3.Distance(Position, point);
    }
}
