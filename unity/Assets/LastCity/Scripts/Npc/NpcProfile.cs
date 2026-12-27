using UnityEngine;

namespace LastCity
{
    /// <summary>Роль прохожего — от неё зависит поведение.</summary>
    public enum NpcRole
    {
        /// <summary>Гуляет по тротуарам.</summary>
        Walker,

        /// <summary>Стоит в группе и разговаривает.</summary>
        Group,

        /// <summary>Идёт к остановке и ждёт автобус.</summary>
        Commuter
    }

    /// <summary>Характер прохожего: скорость, внешний вид, имя.</summary>
    public class NpcProfile
    {
        public string Name;
        public NpcRole Role;
        public float Pace = 1f;
        public float PauseChance = 0.1f;
        public Color Shirt = Color.gray;
        public Color Pants = new Color(0.2f, 0.22f, 0.28f);
        public Color Skin = new Color(0.85f, 0.68f, 0.55f);
        public float HomeX;
        public float HomeZ;
    }

    /// <summary>Готовый набор прохожих.</summary>
    public static class NpcCatalog
    {
        public static readonly string[] Names =
        {
            "Арман", "Данияр", "Алия", "Мира", "Тимур", "София", "Ерлан", "Амина",
            "Ильяс", "Диана", "Карим", "Айгерим", "Руслан", "Жанна", "Даулет", "Асель"
        };

        public static readonly Color[] Shirts =
        {
            new Color(0.23f, 0.51f, 0.96f), new Color(0.96f, 0.62f, 0.04f), new Color(0.06f, 0.73f, 0.51f),
            new Color(0.93f, 0.28f, 0.60f), new Color(0.90f, 0.90f, 0.86f), new Color(0.55f, 0.36f, 0.96f),
            new Color(0.08f, 0.72f, 0.66f), new Color(0.85f, 0.45f, 0.20f)
        };

        public static readonly Color[] Pants =
        {
            new Color(0.16f, 0.18f, 0.24f), new Color(0.28f, 0.26f, 0.24f),
            new Color(0.20f, 0.28f, 0.34f), new Color(0.32f, 0.30f, 0.26f)
        };

        public static readonly Color[] Skins =
        {
            new Color(0.92f, 0.76f, 0.62f), new Color(0.80f, 0.62f, 0.48f),
            new Color(0.62f, 0.46f, 0.34f), new Color(0.95f, 0.82f, 0.70f)
        };
    }
}
