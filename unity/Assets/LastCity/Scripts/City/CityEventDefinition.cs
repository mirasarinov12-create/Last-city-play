using UnityEngine;

namespace LastCity
{
    /// <summary>Где происходит городское событие.</summary>
    public enum CityEventPlace
    {
        /// <summary>Прямо на улице, к машине удобно подъехать.</summary>
        Road,

        /// <summary>В парке — пешком, пешеходная зона.</summary>
        Plaza,

        /// <summary>У дороги на тротуаре, рядом со зданием.</summary>
        Sidewalk,

        /// <summary>На остановке автобуса — там теряют сумки и пакеты.</summary>
        BusStop,

        /// <summary>В промзоне — куча хлама, которую нужно разобрать.</summary>
        Industrial
    }

    /// <summary>
    /// Описание городского события: что случилось, сколько это живёт
    /// и что игрок получит за помощь.
    /// </summary>
    public class CityEventDefinition
    {
        public string Id;
        public string Title;
        public string Prompt;
        public string DoneText;

        /// <summary>Деньги за выполнение.</summary>
        public int Reward;

        /// <summary>Сколько здоровья восстанавливается (0 — не восстанавливается).</summary>
        public float Heal;

        /// <summary>Сколько секунд живёт событие, пока его не выполнили.</summary>
        public float Duration;

        public Color Color = new Color(1f, 0.66f, 0f);
        public CityEventPlace Place = CityEventPlace.Road;
    }

    /// <summary>
    /// Каталог городских событий. Состав перенесён из браузерной версии:
    /// потерянный груз, уличный музыкант, забытая сумка, помощь водителю
    /// и уличная ярмарка.
    /// </summary>
    public static class CityEventCatalog
    {
        public static readonly CityEventDefinition[] All =
        {
            new CityEventDefinition
            {
                Id = "cargo",
                Title = "Потерянный груз",
                Prompt = "Поднять и отвезти груз",
                DoneText = "Груз возвращён!",
                Reward = 200,
                Heal = 0f,
                Duration = 45f,
                Color = new Color(1f, 0.67f, 0f),
                Place = CityEventPlace.Road
            },
            new CityEventDefinition
            {
                Id = "busker",
                Title = "Уличный музыкант",
                Prompt = "Поддержать музыканта",
                DoneText = "Вы поддержали уличного музыканта!",
                Reward = 120,
                Heal = 15f,
                Duration = 50f,
                Color = new Color(0.66f, 0.33f, 0.97f),
                Place = CityEventPlace.Plaza
            },
            new CityEventDefinition
            {
                Id = "parcel",
                Title = "Забытая сумка",
                Prompt = "Отдать сумку пассажиру",
                DoneText = "Сумка возвращена пассажиру!",
                Reward = 180,
                Heal = 0f,
                Duration = 45f,
                Color = new Color(0.22f, 0.74f, 0.97f),
                Place = CityEventPlace.BusStop
            },
            new CityEventDefinition
            {
                Id = "roadside",
                Title = "Помощь водителю",
                Prompt = "Помочь водителю завести машину",
                DoneText = "Вы помогли водителю завести машину!",
                Reward = 220,
                Heal = 0f,
                Duration = 50f,
                Color = new Color(0.97f, 0.45f, 0.09f),
                Place = CityEventPlace.Road
            },
            new CityEventDefinition
            {
                Id = "scrap",
                Title = "Расчистить свалку",
                Prompt = "Выехать на свалку и разбить кучу хлама",
                DoneText = "Свалка расчищена!",
                Reward = 260,
                Heal = 0f,
                Duration = 60f,
                Color = new Color(0.75f, 0.52f, 0.25f),
                Place = CityEventPlace.Industrial
            },
            new CityEventDefinition
            {
                Id = "market",
                Title = "Уличная ярмарка",
                Prompt = "Заглянуть на ярмарку",
                DoneText = "Заглянули на ярмарку!",
                Reward = 150,
                Heal = 20f,
                Duration = 45f,
                Color = new Color(0.13f, 0.77f, 0.37f),
                Place = CityEventPlace.Plaza
            }
        };
    }
}
