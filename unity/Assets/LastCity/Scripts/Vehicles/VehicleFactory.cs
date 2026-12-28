using UnityEngine;

namespace LastCity
{
    /// <summary>
    /// Собирает машину из коробок: кузов, стёкла, колёса, фары.
    /// Готовых моделей нет — всё считается кодом.
    /// </summary>
    public static class VehicleFactory
    {
        /// <summary>Создаёт готовую машину и возвращает её объект.</summary>
        public static GameObject Create(VehicleDefinition definition, Transform parent, bool isPolice = false, bool isBus = false)
        {
            var root = new GameObject("Car_" + (definition != null ? definition.Name : "Unknown"));
            if (parent != null) root.transform.SetParent(parent, false);

            float length = isBus ? 11f : definition.Length;
            float width = isBus ? 2.5f : definition.Width;
            float height = isBus ? 3.1f : definition.Height;
            float wheelRadius = isBus ? 0.52f : definition.WheelRadius;

            Color paint = definition != null ? definition.Color : Color.gray;
            if (isPolice) paint = new Color(0.13f, 0.20f, 0.28f);
            if (isBus) paint = new Color(0.92f, 0.62f, 0.18f);

            Material paintMaterial = MaterialLibrary.Solid(paint, 0.65f, 0.25f);
            Material glassMaterial = MaterialLibrary.Transparent(new Color(0.16f, 0.24f, 0.32f), 0.55f);
            Material chromeMaterial = MaterialLibrary.Solid(new Color(0.82f, 0.85f, 0.88f), 0.85f, 0.9f);

            var body = new MeshAccumulator();

            // Нижняя часть кузова.
            body.AddBox(new Vector3(0f, wheelRadius + 0.22f, 0f), new Vector3(width, 0.62f, length), Quaternion.identity);

            // Основной объём.
            body.AddBox(new Vector3(0f, wheelRadius + 0.62f, 0f), new Vector3(width * 0.96f, 0.42f, length * 0.97f), Quaternion.identity);

            // Крыша и салон.
            float cabinLength = length * (isBus ? 0.88f : 0.5f);
            float cabinHeight = isBus ? 1.5f : 0.62f;
            float cabinY = wheelRadius + 0.82f + cabinHeight * 0.5f;
            body.AddBox(new Vector3(0f, cabinY, isBus ? 0f : -length * 0.04f),
                new Vector3(width * 0.84f, cabinHeight, cabinLength), Quaternion.identity);

            // Крыша.
            body.AddBox(new Vector3(0f, cabinY + cabinHeight * 0.5f, isBus ? 0f : -length * 0.04f),
                new Vector3(width * 0.78f, 0.12f, cabinLength * 0.92f), Quaternion.identity);

            // Крылья.
            float axleFront = length * 0.31f;
            float axleRear = -length * 0.31f;
            body.AddBox(new Vector3(width * 0.5f, wheelRadius + 0.1f, axleFront), new Vector3(0.12f, 0.3f, 1.2f), Quaternion.identity);
            body.AddBox(new Vector3(-width * 0.5f, wheelRadius + 0.1f, axleFront), new Vector3(0.12f, 0.3f, 1.2f), Quaternion.identity);
            body.AddBox(new Vector3(width * 0.5f, wheelRadius + 0.1f, axleRear), new Vector3(0.12f, 0.3f, 1.2f), Quaternion.identity);
            body.AddBox(new Vector3(-width * 0.5f, wheelRadius + 0.1f, axleRear), new Vector3(0.12f, 0.3f, 1.2f), Quaternion.identity);

            // Бампера.
            body.AddBox(new Vector3(0f, wheelRadius + 0.25f, length * 0.5f), new Vector3(width * 0.92f, 0.24f, 0.16f), Quaternion.identity);
            body.AddBox(new Vector3(0f, wheelRadius + 0.25f, -length * 0.5f), new Vector3(width * 0.92f, 0.24f, 0.16f), Quaternion.identity);

            GameObject bodyObject = ProcGeometry.Create(body.ToMesh("CarBody"), paintMaterial, "Body", root.transform);

            // Стёкла.
            var glass = new MeshAccumulator();
            glass.AddBox(new Vector3(0f, cabinY, isBus ? 0f : -length * 0.04f + cabinLength * 0.5f),
                new Vector3(width * 0.86f, cabinHeight * 0.82f, 0.1f), Quaternion.identity);
            glass.AddBox(new Vector3(0f, cabinY, isBus ? 0f : -length * 0.04f - cabinLength * 0.5f),
                new Vector3(width * 0.86f, cabinHeight * 0.82f, 0.1f), Quaternion.identity);
            glass.AddBox(new Vector3(width * 0.43f, cabinY, isBus ? 0f : -length * 0.04f),
                new Vector3(0.1f, cabinHeight * 0.8f, cabinLength * 0.9f), Quaternion.identity);
            glass.AddBox(new Vector3(-width * 0.43f, cabinY, isBus ? 0f : -length * 0.04f),
                new Vector3(0.1f, cabinHeight * 0.8f, cabinLength * 0.9f), Quaternion.identity);
            ProcGeometry.Create(glass.ToMesh("CarGlass"), glassMaterial, "Glass", root.transform);

            // Колёса.
            foreach (float side in new[] { -1f, 1f })
            {
                foreach (float axle in new[] { axleFront, axleRear })
                {
                    CreateWheel(root.transform, new Vector3(side * (width * 0.5f - 0.1f), wheelRadius, axle), wheelRadius);
                }
            }

            // Детали кузова: они темнеют от ударов и отрываются.
            if (!isBus) CreatePanels(root.transform, width, length, wheelRadius, paintMaterial);

            // Фары и стопы.
            Material headlight = MaterialLibrary.Emissive(new Color(1f, 0.95f, 0.78f), 1.8f);
            Material taillight = MaterialLibrary.Emissive(new Color(1f, 0.18f, 0.12f), 1.4f);

            var lights = new MeshAccumulator();
            lights.AddBox(new Vector3(width * 0.32f, wheelRadius + 0.42f, length * 0.5f + 0.02f), new Vector3(0.34f, 0.16f, 0.08f), Quaternion.identity);
            lights.AddBox(new Vector3(-width * 0.32f, wheelRadius + 0.42f, length * 0.5f + 0.02f), new Vector3(0.34f, 0.16f, 0.08f), Quaternion.identity);
            ProcGeometry.Create(lights.ToMesh("Headlights"), headlight, "Headlights", root.transform);

            var stops = new MeshAccumulator();
            stops.AddBox(new Vector3(width * 0.32f, wheelRadius + 0.42f, -length * 0.5f - 0.02f), new Vector3(0.34f, 0.16f, 0.08f), Quaternion.identity);
            stops.AddBox(new Vector3(-width * 0.32f, wheelRadius + 0.42f, -length * 0.5f - 0.02f), new Vector3(0.34f, 0.16f, 0.08f), Quaternion.identity);
            ProcGeometry.Create(stops.ToMesh("Taillights"), taillight, "Taillights", root.transform);

            // Зеркала.
            var mirrors = new MeshAccumulator();
            mirrors.AddBox(new Vector3(width * 0.56f, cabinY + 0.05f, length * 0.22f), new Vector3(0.16f, 0.08f, 0.1f), Quaternion.identity);
            mirrors.AddBox(new Vector3(-width * 0.56f, cabinY + 0.05f, length * 0.22f), new Vector3(0.16f, 0.08f, 0.1f), Quaternion.identity);
            ProcGeometry.Create(mirrors.ToMesh("Mirrors"), chromeMaterial, "Mirrors", root.transform);

            return root;
        }

        /// <summary>
        /// Создаёт детали кузова: каждая держит свой счётчик ударов
        /// и может оторваться при сильном попадании.
        /// </summary>
        private static void CreatePanels(Transform root, float width, float length, float wheelRadius, Material paint)
        {
            float panelY = wheelRadius + 0.62f;

            CreatePanel(root, "PanelFront", new Vector3(width * 0.8f, 0.42f, 0.08f), new Vector3(0f, panelY, length * 0.5f + 0.05f), paint);
            CreatePanel(root, "PanelRear", new Vector3(width * 0.8f, 0.42f, 0.08f), new Vector3(0f, panelY, -length * 0.5f - 0.05f), paint);
            CreatePanel(root, "PanelLeft", new Vector3(0.08f, 0.42f, length * 0.62f), new Vector3(-width * 0.5f - 0.05f, panelY, 0f), paint);
            CreatePanel(root, "PanelRight", new Vector3(0.08f, 0.42f, length * 0.62f), new Vector3(width * 0.5f + 0.05f, panelY, 0f), paint);
        }

        private static void CreatePanel(Transform parent, string name, Vector3 size, Vector3 position, Material material)
        {
            GameObject panel = ProcGeometry.Create(ProcGeometry.Box(size), material, name, parent);
            panel.transform.localPosition = position;
        }

        /// <summary>
        /// Создаёт одно колесо. Отдельный метод нужен, чтобы вернуть
        /// оторванное колесо на место после ремонта.
        /// </summary>
        public static GameObject CreateWheel(Transform parent, Vector3 localPosition, float wheelRadius)
        {
            Material dark = MaterialLibrary.Solid(new Color(0.07f, 0.08f, 0.09f), 0.3f, 0.1f);
            GameObject wheel = ProcGeometry.Create(ProcGeometry.Cylinder(wheelRadius, 0.26f, 12), dark, "Wheel", parent);
            wheel.transform.localPosition = localPosition;
            wheel.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
            return wheel;
        }
    }
}
