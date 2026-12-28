using System.Collections.Generic;
using UnityEngine;

namespace LastCity
{
    /// <summary>
    /// Промзона: вместо обычных домов — цеха, трубы, цистерны и кучи хлама.
    ///
    /// Хлам не декорация: в него можно въехать на машине, и он разлетится.
    /// Всё создаётся кодом, внешних 3D-файлов нет.
    /// </summary>
    public class IndustrialZoneBuilder : MonoBehaviour
    {
        private static readonly Color ConcreteColor = new Color(0.42f, 0.42f, 0.40f);
        private static readonly Color RustColor = new Color(0.44f, 0.26f, 0.16f);
        private static readonly Color MetalColor = new Color(0.52f, 0.55f, 0.58f);
        private static readonly Color TankColor = new Color(0.60f, 0.62f, 0.58f);

        private System.Random _random;
        private Transform _root;

        /// <summary>
        /// Строит промзону для квартала.
        /// </summary>
        public void Build(District district, Transform parent, System.Random random)
        {
            if (district == null || parent == null) return;

            _random = random ?? new System.Random(1);

            var host = new GameObject("Industrial_" + district.Name);
            host.transform.SetParent(parent, false);
            host.transform.position = district.Center;
            _root = host.transform;

            BuildFactoryHall(district);
            BuildChimney(district);
            BuildStorageTanks(district);
            BuildScrapPiles(district);
            BuildFence(district);
        }

        /// <summary>
        /// Цех: длинный корпус с пилообразной крышей и воротами.
        /// </summary>
        private void BuildFactoryHall(District district)
        {
            float half = CityLayout.LotHalfSize;
            float width = Mathf.Min(half * 1.5f, 16f);
            float depth = Mathf.Min(half * 1.1f, 12f);
            float height = 7.5f;

            float offsetX = (float)(_random.NextDouble() * 2.0 - 1.0) * half * 0.25f;
            float offsetZ = (float)(_random.NextDouble() * 2.0 - 1.0) * half * 0.2f;

            var shell = new MeshAccumulator();
            var metal = new MeshAccumulator();

            Vector3 center = new Vector3(offsetX, 0f, offsetZ);

            // Корпус цеха.
            shell.AddBox(center + new Vector3(0f, height * 0.5f, 0f), new Vector3(width, height, depth), Quaternion.identity);

            // Пилообразная крыша: несколько пластин с наклоном.
            int teeth = 4;
            float tooth = depth / teeth;
            for (int i = 0; i < teeth; i++)
            {
                float z = center.z - depth * 0.5f + tooth * (i + 0.5f);
                metal.AddBox(center + new Vector3(0f, height + 0.55f, z), new Vector3(width + 0.5f, 0.22f, tooth * 1.02f),
                    Quaternion.Euler(-14f, 0f, 0f));
            }

            // Ворота с двух сторон.
            for (int side = -1; side <= 1; side += 2)
            {
                metal.AddBox(center + new Vector3(side * (width * 0.5f + 0.06f), 2.1f, 0f), new Vector3(0.12f, 4.2f, 5.2f), Quaternion.identity);
                metal.AddBox(center + new Vector3(side * (width * 0.5f + 0.06f), 4.35f, 0f), new Vector3(0.16f, 0.35f, 5.6f), Quaternion.identity);
            }

            // Окна цеха — редкие и высокие.
            for (int i = -1; i <= 1; i++)
            {
                metal.AddBox(center + new Vector3(i * width * 0.28f, 5.6f, depth * 0.5f + 0.06f), new Vector3(2.4f, 1.4f, 0.12f), Quaternion.identity);
            }

            GameObject shellObject = ProcGeometry.Create(shell.ToMesh("FactoryShell"), MaterialLibrary.Solid(ConcreteColor, 0.1f), "FactoryShell", _root);
            shellObject.isStatic = true;

            GameObject metalObject = ProcGeometry.Create(metal.ToMesh("FactoryMetal"), MaterialLibrary.Solid(MetalColor, 0.35f, 0.6f), "FactoryMetal", _root);
            metalObject.isStatic = true;

            // Корпус цеха — твёрдый: сквозь стену не проехать.
            AddSolidBox(center + new Vector3(0f, height * 0.5f, 0f), new Vector3(width, height, depth), "FactoryBody");

            // Ворота — отдельным объектом с твёрдым телом, чтобы машина врезалась.
            AddSolidBox(center + new Vector3(width * 0.5f, 2.1f, 0f), new Vector3(0.3f, 4.2f, 5.2f), "FactoryDoor");
        }

        /// <summary>
        /// Труба: высокая цилиндрическая труба с усами на бетонном основании.
        /// </summary>
        private void BuildChimney(District district)
        {
            float half = CityLayout.LotHalfSize;

            float x = (float)(_random.NextDouble() * 2.0 - 1.0) * half * 0.8f;
            float z = (float)(_random.NextDouble() * 2.0 - 1.0) * half * 0.8f;

            // Труба не должна стоять на дороге.
            Vector3 world = district.Center + new Vector3(x, 0f, z);
            if (CityLayout.IsOnRoad(world)) return;

            float height = 13f + (float)_random.NextDouble() * 5f;
            float radius = 1.5f;

            var concrete = new MeshAccumulator();
            concrete.AddBox(new Vector3(0f, 0.35f, 0f), new Vector3(radius * 2.6f, 0.7f, radius * 2.6f), Quaternion.identity);

            GameObject baseObject = ProcGeometry.Create(
                ProcGeometry.Box(new Vector3(radius * 2.6f, 0.7f, radius * 2.6f)),
                MaterialLibrary.Solid(ConcreteColor, 0.1f), "ChimneyBase", _root);
            baseObject.transform.localPosition = new Vector3(x, 0.35f, z);
            baseObject.isStatic = true;

            GameObject stack = ProcGeometry.Create(
                ProcGeometry.Cylinder(radius, height, 14, false),
                MaterialLibrary.Solid(RustColor, 0.12f), "Chimney", _root);
            stack.transform.localPosition = new Vector3(x, 0.7f + height * 0.5f, z);
            stack.isStatic = true;

            // Кольца на трубе.
            for (int i = 1; i <= 3; i++)
            {
                float t = i / 4f;
                GameObject ring = ProcGeometry.Create(
                    ProcGeometry.Cylinder(radius * 1.14f, 0.3f, 14, false),
                    MaterialLibrary.Solid(MetalColor, 0.3f, 0.5f), "ChimneyRing", _root);
                ring.transform.localPosition = new Vector3(x, 0.7f + height * t, z);
                ring.isStatic = true;
            }

            AddSolidBox(new Vector3(x, 0.35f, z), new Vector3(radius * 2.6f, 0.7f, radius * 2.6f), "ChimneyBase");
            AddSolidBox(new Vector3(x, 0.7f + height * 0.5f, z), new Vector3(radius * 2f, height, radius * 2f), "ChimneyStack");
        }

        /// <summary>
        /// Цистерны: вертикальные баки с лестницами и обвязкой.
        /// </summary>
        private void BuildStorageTanks(District district)
        {
            float half = CityLayout.LotHalfSize;
            int count = 2 + _random.Next(2);

            for (int i = 0; i < count; i++)
            {
                float x = (float)(_random.NextDouble() * 2.0 - 1.0) * half * 0.75f;
                float z = (float)(_random.NextDouble() * 2.0 - 1.0) * half * 0.75f;

                Vector3 world = district.Center + new Vector3(x, 0f, z);
                if (CityLayout.IsOnRoad(world)) continue;

                float radius = 2.2f + (float)_random.NextDouble() * 0.8f;
                float height = 4.5f + (float)_random.NextDouble() * 2.5f;

                GameObject tank = ProcGeometry.Create(
                    ProcGeometry.Cylinder(radius, height, 16, false),
                    MaterialLibrary.Solid(TankColor, 0.28f, 0.35f), "StorageTank", _root);
                tank.transform.localPosition = new Vector3(x, height * 0.5f, z);
                tank.isStatic = true;

                // Крышка и ножки.
                GameObject cap = ProcGeometry.Create(
                    ProcGeometry.Cylinder(radius * 0.92f, 0.35f, 16, false),
                    MaterialLibrary.Solid(MetalColor, 0.3f, 0.5f), "TankCap", _root);
                cap.transform.localPosition = new Vector3(x, height + 0.15f, z);
                cap.isStatic = true;

                var legs = new MeshAccumulator();
                for (int l = 0; l < 4; l++)
                {
                    float angle = Mathf.PI * 0.25f + l * Mathf.PI * 0.5f;
                    legs.AddBox(
                        new Vector3(x + Mathf.Cos(angle) * radius * 0.75f, 0.3f, z + Mathf.Sin(angle) * radius * 0.75f),
                        new Vector3(0.24f, 0.6f, 0.24f), Quaternion.identity);
                }

                GameObject legObject = ProcGeometry.Create(legs.ToMesh("TankLegs"), MaterialLibrary.Solid(MetalColor, 0.3f, 0.5f), "TankLegs", _root);
                legObject.isStatic = true;

                AddSolidBox(new Vector3(x, height * 0.5f, z), new Vector3(radius * 2f, height, radius * 2f), "StorageTank");
            }
        }

        /// <summary>
        /// Кучи хлама: ящики, бочки и покрышки. В них можно въехать.
        /// </summary>
        private void BuildScrapPiles(District district)
        {
            float half = CityLayout.LotHalfSize;
            int piles = 3 + _random.Next(3);

            for (int i = 0; i < piles; i++)
            {
                float x = (float)(_random.NextDouble() * 2.0 - 1.0) * half * 0.85f;
                float z = (float)(_random.NextDouble() * 2.0 - 1.0) * half * 0.85f;

                Vector3 world = district.Center + new Vector3(x, 0f, z);
                if (CityLayout.IsOnRoad(world)) continue;

                // Куча — один объект с общим коллайдером: части декоративные,
                // и всю кучу разбрасывает одним ударом.
                JunkPile.Create(_root, new Vector3(x, 0f, z), _random, 3 + _random.Next(4));
            }
        }

        /// <summary>
        /// Забор вокруг части промзоны: столбы и растянутая сетка.
        /// </summary>
        private void BuildFence(District district)
        {
            float half = CityLayout.LotHalfSize;
            float fenceX = half * 0.95f;
            float fenceZ = half * 0.95f;

            var posts = new MeshAccumulator();

            for (float x = -fenceX; x <= fenceX; x += 4f)
            {
                posts.AddBox(new Vector3(x, 1.1f, fenceZ), new Vector3(0.12f, 2.2f, 0.12f), Quaternion.identity);
            }

            for (float z = -fenceZ; z <= fenceZ; z += 4f)
            {
                posts.AddBox(new Vector3(fenceX, 1.1f, z), new Vector3(0.12f, 2.2f, 0.12f), Quaternion.identity);
            }

            // Горизонтальные перекладины.
            posts.AddBox(new Vector3(0f, 2.1f, fenceZ), new Vector3(fenceX * 2f, 0.08f, 0.08f), Quaternion.identity);
            posts.AddBox(new Vector3(0f, 1.0f, fenceZ), new Vector3(fenceX * 2f, 0.08f, 0.08f), Quaternion.identity);
            posts.AddBox(new Vector3(fenceX, 2.1f, 0f), new Vector3(0.08f, 0.08f, fenceZ * 2f), Quaternion.identity);
            posts.AddBox(new Vector3(fenceX, 1.0f, 0f), new Vector3(0.08f, 0.08f, fenceZ * 2f), Quaternion.identity);

            GameObject postObject = ProcGeometry.Create(posts.ToMesh("FencePosts"), MaterialLibrary.Solid(MetalColor, 0.3f, 0.5f), "FencePosts", _root);
            postObject.isStatic = true;
        }

        /// <summary>
        /// Твёрдое тело: чтобы в цех, трубу или цистерну можно было врезаться.
        /// </summary>
        private void AddSolidBox(Vector3 localPosition, Vector3 size, string name)
        {
            var host = new GameObject(name);
            host.transform.SetParent(_root, false);
            host.transform.localPosition = localPosition;

            BoxCollider collider = host.AddComponent<BoxCollider>();
            collider.size = size;
        }

    }
}
