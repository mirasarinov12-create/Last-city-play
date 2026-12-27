using UnityEngine;

namespace LastCity
{
    /// <summary>
    /// Описание машины: как она выглядит и как едет.
    /// Все значения в нормальных единицах: скорость — м/с, ускорение — м/с².
    /// </summary>
    public class VehicleDefinition
    {
        public string Name;
        public int Price;
        public Color Color;
        public float Acceleration;   // м/с²
        public float MaxSpeed;        // м/с
        public float TurnRate;        // рад/с
        public float Grip;            // 0..1, насколько сильно держит дорогу
        public float BrakeForce;      // м/с²
        public float Length = 4.4f;
        public float Width = 1.9f;
        public float Height = 1.45f;
        public float WheelRadius = 0.36f;
        public float ColorVariation = 0.08f;
    }

    /// <summary>Каталог машин автосалона.</summary>
    public static class VehicleCatalog
    {
        /// <summary>
        /// Городской автобус. Он не продаётся и не катается по маршруту игрока —
        /// это часть живого города, поэтому он живёт отдельно от каталога.
        /// </summary>
        public static readonly VehicleDefinition Bus = new VehicleDefinition
        {
            Name = "Автобус",
            Price = 0,
            Color = new Color(0.92f, 0.62f, 0.18f),
            Acceleration = 4.5f,
            MaxSpeed = 8f,
            TurnRate = 1.4f,
            Grip = 0.72f,
            BrakeForce = 11f,
            Length = 11f,
            Width = 2.5f,
            Height = 3.1f,
            WheelRadius = 0.52f
        };

        public static readonly VehicleDefinition[] All =
        {
            new VehicleDefinition { Name = "Седан",       Price = 0,    Color = new Color(0.23f, 0.47f, 0.85f), Acceleration = 9f,  MaxSpeed = 30f, TurnRate = 2.2f, Grip = 0.85f, BrakeForce = 16f, Length = 4.5f, Width = 1.85f, Height = 1.45f },
            new VehicleDefinition { Name = "Компакт",     Price = 900,  Color = new Color(0.95f, 0.63f, 0.03f), Acceleration = 8f,  MaxSpeed = 28f, TurnRate = 2.5f, Grip = 0.80f, BrakeForce = 15f, Length = 3.9f, Width = 1.70f, Height = 1.45f },
            new VehicleDefinition { Name = "Фургон",      Price = 1200, Color = new Color(0.91f, 0.89f, 0.85f), Acceleration = 6.5f, MaxSpeed = 26f, TurnRate = 1.9f, Grip = 0.72f, BrakeForce = 13f, Length = 5.2f, Width = 2.00f, Height = 2.25f },
            new VehicleDefinition { Name = "Внедорожник", Price = 2200, Color = new Color(0.25f, 0.54f, 0.33f), Acceleration = 8.5f, MaxSpeed = 33f, TurnRate = 2.0f, Grip = 0.92f, BrakeForce = 16f, Length = 4.7f, Width = 2.00f, Height = 1.95f },
            new VehicleDefinition { Name = "Маслкар",     Price = 3200, Color = new Color(0.77f, 0.07f, 0.08f), Acceleration = 12f, MaxSpeed = 44f, TurnRate = 2.3f, Grip = 0.90f, BrakeForce = 18f, Length = 4.4f, Width = 1.95f, Height = 1.20f },
            new VehicleDefinition { Name = "Спорткар",    Price = 4000, Color = new Color(0.88f, 0.21f, 0.18f), Acceleration = 15f, MaxSpeed = 50f, TurnRate = 2.6f, Grip = 0.95f, BrakeForce = 20f, Length = 4.4f, Width = 1.95f, Height = 1.18f },
            new VehicleDefinition { Name = "Премиум",     Price = 5500, Color = new Color(0.11f, 0.13f, 0.20f), Acceleration = 13f, MaxSpeed = 45f, TurnRate = 2.4f, Grip = 0.93f, BrakeForce = 19f, Length = 4.9f, Width = 1.95f, Height = 1.40f },
            new VehicleDefinition { Name = "Гиперкар",    Price = 9000, Color = new Color(0.91f, 0.93f, 0.95f), Acceleration = 19f, MaxSpeed = 58f, TurnRate = 2.8f, Grip = 0.97f, BrakeForce = 24f, Length = 4.6f, Width = 2.05f, Height = 1.12f }
        };

        public static VehicleDefinition Get(int index)
        {
            if (All == null || All.Length == 0) return null;
            return All[Mathf.Clamp(index, 0, All.Length - 1)];
        }

        public static int IndexOf(VehicleDefinition definition)
        {
            if (definition == null) return -1;
            for (int i = 0; i < All.Length; i++)
            {
                if (All[i] == definition) return i;
            }
            return -1;
        }
    }
}
