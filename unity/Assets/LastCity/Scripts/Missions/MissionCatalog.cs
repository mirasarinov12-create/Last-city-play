using UnityEngine;

namespace LastCity
{
    /// <summary>
    /// Каталог заданий для первого играбельного района.
    /// Все точки стоят на тротуарах или прямо на перекрёстках — до них можно дойти и доехать.
    /// </summary>
    public static class MissionCatalog
    {
        public static MissionDefinition[] All
        {
            get
            {
                return new[]
                {
                    new MissionDefinition
                    {
                        Name = "Доставка",
                        Description = "Заберите посылку у промзоны и отвезите её в жилой квартал.",
                        Payment = 500,
                        RequiresVehicle = false,
                        TimeLimit = 0f,
                        MarkerColor = new Color(0.23f, 0.69f, 1f),
                        StartPoint = new Vector3(-60f, 0f, 39.5f),
                        Waypoints = new[]
                        {
                            new Vector3(-60f, 0f, 39.5f),
                            new Vector3(-60f, 0f, -39.5f),
                            new Vector3(60f, 0f, -39.5f)
                        }
                    },

                    new MissionDefinition
                    {
                        Name = "Такси",
                        Description = "Подвезите пассажира из центра в дальний район.",
                        Payment = 600,
                        RequiresVehicle = true,
                        TimeLimit = 150f,
                        MarkerColor = new Color(1f, 0.82f, 0.19f),
                        StartPoint = new Vector3(0f, 0f, -39.5f),
                        Waypoints = new[]
                        {
                            new Vector3(0f, 0f, -39.5f),
                            new Vector3(60f, 0f, -39.5f),
                            new Vector3(60f, 0f, 39.5f)
                        }
                    },

                    new MissionDefinition
                    {
                        Name = "Гонка",
                        Description = "Пройдите контрольные точки по всему району.",
                        Payment = 1000,
                        RequiresVehicle = true,
                        TimeLimit = 120f,
                        MarkerColor = new Color(1f, 0.31f, 0.25f),
                        StartPoint = new Vector3(-30f, 0f, 30f),
                        Waypoints = new[]
                        {
                            new Vector3(30f, 0f, 30f),
                            new Vector3(90f, 0f, 30f),
                            new Vector3(90f, 0f, 90f),
                            new Vector3(-30f, 0f, 90f),
                            new Vector3(-30f, 0f, 30f)
                        }
                    },

                    new MissionDefinition
                    {
                        Name = "Экскурсия",
                        Description = "Осмотрите заправку, парк и деловой квартал.",
                        Payment = 450,
                        RequiresVehicle = false,
                        TimeLimit = 0f,
                        MarkerColor = new Color(0.25f, 0.88f, 0.56f),
                        StartPoint = new Vector3(60f, 0f, -39.5f),
                        Waypoints = new[]
                        {
                            new Vector3(20.75f, 0f, -60f),
                            new Vector3(60f, 0f, -39.5f),
                            new Vector3(20.75f, 0f, 0f)
                        }
                    }
                };
            }
        }
    }
}
