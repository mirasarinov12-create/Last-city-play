using System.Collections.Generic;
using UnityEngine;

namespace LastCity
{
    /// <summary>Тип квартала — от него зависит, что там стоит.</summary>
    public enum DistrictKind
    {
        Residential,
        Downtown,
        Industrial,
        Park,
        Civic
    }

    /// <summary>Один квартал города.</summary>
    public class District
    {
        public int Column;
        public int Row;
        public Vector3 Center;
        public DistrictKind Kind;
        public string Name;
    }

    /// <summary>
    /// Планировка города: где идут улицы, где стоят кварталы и точки обслуживания.
    /// Чистые данные — без объектов Unity. Их читают и строитель города, и трафик, и полиция.
    /// </summary>
    public static class CityLayout
    {
        /// <summary>Координаты улиц по каждой оси: -90, -30, 30, 90.</summary>
        public static readonly float[] RoadAxes = { -90f, -30f, 30f, 90f };

        private static List<District> _districts;
        private static List<ServicePoint> _servicePoints;

        /// <summary>Кварталы (9 штук: 3×3).</summary>
        public static List<District> Districts
        {
            get
            {
                if (_districts == null) BuildLayout();
                return _districts;
            }
        }

        /// <summary>Магазины, заправки, больница, полиция.</summary>
        public static List<ServicePoint> ServicePoints
        {
            get
            {
                if (_servicePoints == null) BuildLayout();
                return _servicePoints;
            }
        }

        /// <summary>Сторона квартала (участок под здания), 46 метров.</summary>
        public static float BlockSize => GameConfig.CellPitch - GameConfig.RoadHalfWidth * 2f;

        /// <summary>Половина участка под здания (без тротуара).</summary>
        public static float LotHalfSize => BlockSize * 0.5f - GameConfig.SidewalkWidth;

        /// <summary>Центр квартала по индексам.</summary>
        public static Vector3 BlockCenter(int column, int row)
        {
            float x = (RoadAxes[column] + RoadAxes[column + 1]) * 0.5f;
            float z = (RoadAxes[row] + RoadAxes[row + 1]) * 0.5f;
            return new Vector3(x, 0f, z);
        }

        /// <summary>Границы участка квартала по X.</summary>
        public static void GetLotBounds(int column, out float minX, out float maxX)
        {
            Vector3 center = BlockCenter(column, 0);
            minX = center.x - LotHalfSize;
            maxX = center.x + LotHalfSize;
        }

        /// <summary>Границы участка квартала по Z.</summary>
        public static void GetLotBounds(int row, out float minZ, out float maxZ)
        {
            Vector3 center = BlockCenter(0, row);
            minZ = center.z - LotHalfSize;
            maxZ = center.z + LotHalfSize;
        }

        /// <summary>Точка на тротуаре рядом с заданной осью.</summary>
        public static float SidewalkOffset(int axisIndex, int side)
        {
            return RoadAxes[axisIndex] + side * (GameConfig.RoadHalfWidth + GameConfig.SidewalkWidth * 0.5f);
        }

        /// <summary>Находится ли точка на проезжей части.</summary>
        public static bool IsOnRoad(Vector3 position)
        {
            for (int i = 0; i < RoadAxes.Length; i++)
            {
                if (Mathf.Abs(position.x - RoadAxes[i]) <= GameConfig.RoadHalfWidth) return true;
                if (Mathf.Abs(position.z - RoadAxes[i]) <= GameConfig.RoadHalfWidth) return true;
            }
            return false;
        }

        /// <summary>Ограничение скорости в метрах в секунду для этой точки.</summary>
        public static float SpeedLimitAt(Vector3 position)
        {
            bool onRoad = false;
            for (int i = 0; i < RoadAxes.Length; i++)
            {
                if (Mathf.Abs(position.x - RoadAxes[i]) <= GameConfig.RoadHalfWidth) { onRoad = true; break; }
                if (Mathf.Abs(position.z - RoadAxes[i]) <= GameConfig.RoadHalfWidth) { onRoad = true; break; }
            }
            return onRoad ? GameConfig.TrafficSpeedLimitKmh / 3.6f : GameConfig.InteriorSpeedLimitKmh / 3.6f;
        }

        /// <summary>Ближайшая точка на сетке улиц (используется полицией для маршрута).</summary>
        public static Vector3 NearestRoadPoint(Vector3 position)
        {
            float bestX = RoadAxes[0];
            float bestZ = RoadAxes[0];
            float bestDist = float.MaxValue;

            foreach (float axis in RoadAxes)
            {
                float dX = Mathf.Abs(position.x - axis);
                float dZ = Mathf.Abs(position.z - axis);
                if (dX < bestDist) { bestDist = dX; bestX = axis; }
                if (dZ < bestDist) { bestDist = dZ; bestZ = axis; }
            }

            return new Vector3(bestX, 0f, bestZ);
        }

        /// <summary>Случайная точка тротуара — пешеходы и NPC ходят в основном тут.</summary>
        public static Vector3 RandomSidewalkPoint(System.Random random)
        {
            int axisIndex = random.Next(RoadAxes.Length);
            int side = random.Next(2) == 0 ? -1 : 1;
            float offset = SidewalkOffset(axisIndex, side);

            if (random.Next(2) == 0)
            {
                float along = RoadAxes[random.Next(RoadAxes.Length)] + (float)(random.NextDouble() - 0.5) * GameConfig.CellPitch;
                return new Vector3(offset, 0.18f, along);
            }
            else
            {
                float along = RoadAxes[random.Next(RoadAxes.Length)] + (float)(random.NextDouble() - 0.5) * GameConfig.CellPitch;
                return new Vector3(along, 0.18f, offset);
            }
        }

        private static void BuildLayout()
        {
            _districts = new List<District>();
            _servicePoints = new List<ServicePoint>();

            var plan = new[]
            {
                // row 0 (юг)
                new { Kind = DistrictKind.Residential, Name = "Северный квартал" },
                new { Kind = DistrictKind.Downtown, Name = "Центральный квартал" },
                new { Kind = DistrictKind.Park, Name = "Городской парк" },
                // row 1 (центр)
                new { Kind = DistrictKind.Residential, Name = "Заречный квартал" },
                new { Kind = DistrictKind.Downtown, Name = "Деловой квартал" },
                new { Kind = DistrictKind.Downtown, Name = "Торговый квартал" },
                // row 2 (север)
                new { Kind = DistrictKind.Industrial, Name = "Промзона" },
                new { Kind = DistrictKind.Civic, Name = "Городской квартал" },
                new { Kind = DistrictKind.Residential, Name = "Вокзальный квартал" }
            };

            for (int row = 0; row < RoadAxes.Length - 1; row++)
            {
                for (int column = 0; column < RoadAxes.Length - 1; column++)
                {
                    int index = row * (RoadAxes.Length - 1) + column;
                    var spec = plan[index];
                    _districts.Add(new District
                    {
                        Column = column,
                        Row = row,
                        Center = BlockCenter(column, row),
                        Kind = spec.Kind,
                        Name = spec.Name
                    });
                }
            }

            // Точки обслуживания стоят на тротуарах центральных кварталов.
            _servicePoints.Add(new ServicePoint(ServicePointType.CarShop, "АВТОСАЛОН", new Vector3(-20.75f, 0f, 0f), new Vector3(1f, 0f, 0f)));
            _servicePoints.Add(new ServicePoint(ServicePointType.FuelStation, "АЗС", new Vector3(20.75f, 0f, -60f), new Vector3(-1f, 0f, 0f)));
            _servicePoints.Add(new ServicePoint(ServicePointType.Hospital, "БОЛЬНИЦА", new Vector3(-20.75f, 0f, 60f), new Vector3(1f, 0f, 0f)));
            _servicePoints.Add(new ServicePoint(ServicePointType.Market, "МАРКЕТ 24/7", new Vector3(0f, 0f, -20.75f), new Vector3(0f, 0f, 1f)));
            _servicePoints.Add(new ServicePoint(ServicePointType.PoliceStation, "ПОЛИЦИЯ", new Vector3(0f, 0f, 20.75f), new Vector3(0f, 0f, -1f)));
        }
    }
}
