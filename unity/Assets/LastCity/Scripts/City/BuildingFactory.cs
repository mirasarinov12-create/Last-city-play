using UnityEngine;

namespace LastCity
{
    /// <summary>Описание одного здания.</summary>
    public struct BuildingSpec
    {
        public Vector3 Center;
        public float Width;
        public float Depth;
        public float Height;
        public Color WallColor;
        public bool ShopFront;
        public int Floors;
    }

    /// <summary>
    /// Делает стилизованные здания из коробок: стены, карниз, крыша, окна, вывеска.
    /// Никаких 3D-файлов — всё считается кодом.
    /// </summary>
    public static class BuildingFactory
    {
        private static readonly Color[] ResidentialColors =
        {
            new Color(0.86f, 0.79f, 0.66f), new Color(0.74f, 0.70f, 0.64f),
            new Color(0.80f, 0.60f, 0.48f), new Color(0.68f, 0.74f, 0.72f),
            new Color(0.90f, 0.85f, 0.72f)
        };

        private static readonly Color[] DowntownColors =
        {
            new Color(0.62f, 0.66f, 0.72f), new Color(0.50f, 0.55f, 0.63f),
            new Color(0.72f, 0.70f, 0.66f), new Color(0.42f, 0.50f, 0.60f),
            new Color(0.78f, 0.74f, 0.68f)
        };

        private static readonly Color[] IndustrialColors =
        {
            new Color(0.55f, 0.54f, 0.52f), new Color(0.46f, 0.48f, 0.50f),
            new Color(0.64f, 0.58f, 0.48f)
        };

        private static readonly Color[] CivicColors =
        {
            new Color(0.84f, 0.80f, 0.72f), new Color(0.70f, 0.76f, 0.80f)
        };

        /// <summary>Подбирает цвет стен под тип квартала.</summary>
        public static Color WallColorFor(DistrictKind kind, System.Random random)
        {
            switch (kind)
            {
                case DistrictKind.Downtown: return DowntownColors[random.Next(DowntownColors.Length)];
                case DistrictKind.Industrial: return IndustrialColors[random.Next(IndustrialColors.Length)];
                case DistrictKind.Civic: return CivicColors[random.Next(CivicColors.Length)];
                default: return ResidentialColors[random.Next(ResidentialColors.Length)];
            }
        }

        /// <summary>Случайные размеры здания для квартала.</summary>
        public static BuildingSpec RandomSpec(DistrictKind kind, Vector3 center, System.Random random, float lotHalf)
        {
            var spec = new BuildingSpec { Center = center, WallColor = Color.white };

            switch (kind)
            {
                case DistrictKind.Downtown:
                    spec.Width = Mathf.Lerp(12f, 20f, (float)random.NextDouble());
                    spec.Depth = Mathf.Lerp(12f, 20f, (float)random.NextDouble());
                    spec.Height = Mathf.Lerp(20f, 44f, (float)random.NextDouble());
                    spec.Floors = Mathf.Max(4, Mathf.RoundToInt(spec.Height / 3.4f));
                    spec.ShopFront = true;
                    break;

                case DistrictKind.Industrial:
                    spec.Width = Mathf.Lerp(20f, 30f, (float)random.NextDouble());
                    spec.Depth = Mathf.Lerp(16f, 26f, (float)random.NextDouble());
                    spec.Height = Mathf.Lerp(7f, 11f, (float)random.NextDouble());
                    spec.Floors = 2;
                    break;

                case DistrictKind.Civic:
                    spec.Width = Mathf.Lerp(14f, 22f, (float)random.NextDouble());
                    spec.Depth = Mathf.Lerp(12f, 18f, (float)random.NextDouble());
                    spec.Height = Mathf.Lerp(11f, 18f, (float)random.NextDouble());
                    spec.Floors = Mathf.Max(3, Mathf.RoundToInt(spec.Height / 3.4f));
                    break;

                default: // Residential
                    spec.Width = Mathf.Lerp(10f, 16f, (float)random.NextDouble());
                    spec.Depth = Mathf.Lerp(10f, 16f, (float)random.NextDouble());
                    spec.Height = Mathf.Lerp(9f, 17f, (float)random.NextDouble());
                    spec.Floors = Mathf.Max(2, Mathf.RoundToInt(spec.Height / 3.4f));
                    spec.ShopFront = random.NextDouble() < 0.35;
                    break;
            }

            spec.Width = Mathf.Min(spec.Width, lotHalf * 2f);
            spec.Depth = Mathf.Min(spec.Depth, lotHalf * 2f);
            return spec;
        }

        /// <summary>
        /// Создаёт здание. Возвращает корневой объект.
        /// Окна собираются в отдельный меш с общим «светящимся» материалом,
        /// чтобы ночью их можно было включить разом для всего города.
        /// </summary>
        public static GameObject Build(BuildingSpec spec, Transform parent, Material wallMaterial,
                                       Material windowMaterial, MeshAccumulator windowAccumulator)
        {
            var root = new GameObject($"Building_{spec.Center.x:0}_{spec.Center.z:0}");
            if (parent != null) root.transform.SetParent(parent, false);
            root.transform.position = spec.Center;

            float w = spec.Width;
            float d = spec.Depth;
            float h = spec.Height;

            var structure = new MeshAccumulator();

            // Основной объём.
            structure.AddBox(new Vector3(0f, h * 0.5f, 0f), new Vector3(w, h, d), Quaternion.identity);
            // Карниз по крыше.
            structure.AddBox(new Vector3(0f, h + 0.45f, 0f), new Vector3(w + 0.7f, 0.9f, d + 0.7f), Quaternion.identity);
            // Технический блок на крыше.
            structure.AddBox(new Vector3(w * 0.18f, h + 1.9f, -d * 0.16f), new Vector3(w * 0.34f, 2.0f, d * 0.3f), Quaternion.identity);
            // Труба.
            structure.AddBox(new Vector3(-w * 0.24f, h + 1.7f, d * 0.2f), new Vector3(0.5f, 1.6f, 0.5f), Quaternion.identity);

            // Входная группа.
            structure.AddBox(new Vector3(0f, 1.6f, d * 0.5f + 0.25f), new Vector3(3.2f, 3.2f, 0.5f), Quaternion.identity);

            if (spec.ShopFront)
            {
                // Козырёк над входом.
                structure.AddBox(new Vector3(0f, 3.5f, d * 0.5f + 0.9f), new Vector3(4.2f, 0.25f, 1.8f), Quaternion.identity);
            }

            GameObject body = ProcGeometry.Create(structure.ToMesh("BuildingBody"), wallMaterial, "Structure", root.transform);
            var collider = body.AddComponent<BoxCollider>();
            collider.size = new Vector3(w, h, d);
            collider.center = new Vector3(0f, h * 0.5f, 0f);

            // Окна.
            AddWindows(spec, windowAccumulator);

            // Витрина магазина на первом этаже.
            if (spec.ShopFront && windowMaterial != null)
            {
                var glass = new MeshAccumulator();
                glass.AddWindow(new Vector3(0f, 1.9f, d * 0.5f + 0.08f), Vector3.right, Vector3.up, w * 0.7f, 2.6f);
                GameObject shop = ProcGeometry.Create(glass.ToMesh("ShopFront"), windowMaterial, "ShopFront", root.transform);
                shop.transform.localPosition = Vector3.zero;
            }

            return root;
        }

        private static void AddWindows(BuildingSpec spec, MeshAccumulator accumulator)
        {
            if (accumulator == null) return;

            float w = spec.Width;
            float d = spec.Depth;
            float floorHeight = 3.4f;
            float windowWidth = 1.5f;
            float windowHeight = 1.7f;
            float gap = 2.3f;

            int floors = Mathf.Max(1, spec.Floors);
            for (int floor = 0; floor < floors; floor++)
            {
                float y = 4.6f + floor * floorHeight;
                if (y + windowHeight * 0.5f > spec.Height - 0.8f) break;
                if (floor == 0 && spec.ShopFront) continue;

                // Северная и южная стены (по Z).
                for (float x = -w * 0.5f + gap * 0.5f; x <= w * 0.5f - gap * 0.4f; x += gap)
                {
                    accumulator.AddWindow(new Vector3(x, y, d * 0.5f + 0.06f), Vector3.right, Vector3.up, windowWidth, windowHeight);
                    accumulator.AddWindow(new Vector3(x, y, -d * 0.5f - 0.06f), Vector3.right, Vector3.up, windowWidth, windowHeight);
                }

                // Западная и восточная стены (по X).
                for (float z = -d * 0.5f + gap * 0.5f; z <= d * 0.5f - gap * 0.4f; z += gap)
                {
                    accumulator.AddWindow(new Vector3(w * 0.5f + 0.06f, y, z), Vector3.forward, Vector3.up, windowWidth, windowHeight);
                    accumulator.AddWindow(new Vector3(-w * 0.5f - 0.06f, y, z), Vector3.forward, Vector3.up, windowWidth, windowHeight);
                }
            }
        }
    }
}
