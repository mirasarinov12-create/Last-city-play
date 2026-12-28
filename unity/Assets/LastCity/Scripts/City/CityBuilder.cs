using System.Collections.Generic;
using UnityEngine;

namespace LastCity
{
    /// <summary>
    /// Строит весь город: землю, улицы, тротуары, дома, фонари, светофоры, деревья,
    /// магазины и точки обслуживания. Всё создаётся кодом — внешних 3D-файлов нет.
    /// </summary>
    public class CityBuilder : MonoBehaviour
    {
        public Material WindowMaterial { get; private set; }
        public Material LampMaterial { get; private set; }
        public List<TrafficLightGroup> TrafficLights { get; } = new List<TrafficLightGroup>();

        /// <summary>Материал асфальта: погода делает его тёмным и блестящим.</summary>
        public Material RoadMaterial { get; private set; }
        public List<ServicePoint> Services { get; } = new List<ServicePoint>();

        private Transform _root;
        private Transform _structureRoot;
        private Transform _propRoot;
        private MeshAccumulator _windows;
        private System.Random _random;

        private static readonly Color AsphaltColor = new Color(0.17f, 0.18f, 0.20f);
        private static readonly Color SidewalkColor = new Color(0.55f, 0.55f, 0.53f);
        private static readonly Color LotColor = new Color(0.33f, 0.35f, 0.31f);
        private static readonly Color GroundColor = new Color(0.24f, 0.26f, 0.24f);
        private static readonly Color MarkingColor = new Color(0.86f, 0.86f, 0.82f);
        private static readonly Color PropDarkColor = new Color(0.16f, 0.17f, 0.19f);
        private static readonly Color PropWoodColor = new Color(0.35f, 0.25f, 0.16f);
        private static readonly Color PropGreenColor = new Color(0.20f, 0.42f, 0.20f);
        private static readonly Color GrassColor = new Color(0.24f, 0.45f, 0.22f);

        /// <summary>
        /// Строит город по шагам, отдавая управление движку между шагами.
        ///
        /// Город — это сотни объектов, и на слабом телефоне его создание
        /// целиком занимает несколько секунд, во время которых игра выглядит
        /// зависшей. Здесь работа разбита на части: между ними движок рисует
        /// кадр, поэтому виден экран загрузки с прогрессом.
        /// </summary>
        public System.Collections.IEnumerator BuildStaged(int seed, System.Action<float> onProgress = null)
        {
            Prepare(seed);

            onProgress?.Invoke(0.06f);
            yield return null;
            BuildGround();

            onProgress?.Invoke(0.14f);
            yield return null;
            BuildRoads();

            onProgress?.Invoke(0.22f);
            yield return null;
            BuildSidewalksAndLots();

            // Кварталы строим по одному — это самая тяжёлая часть города.
            List<District> districts = CityLayout.Districts;
            for (int i = 0; i < districts.Count; i++)
            {
                BuildDistrict(districts[i]);
                onProgress?.Invoke(0.22f + 0.38f * (i + 1) / districts.Count);
                yield return null;
            }

            onProgress?.Invoke(0.64f);
            yield return null;
            BuildStreetFurniture();

            onProgress?.Invoke(0.74f);
            yield return null;
            BuildTrafficLights();

            onProgress?.Invoke(0.82f);
            yield return null;
            BuildServicePoints();

            FlushWindows();
            onProgress?.Invoke(0.88f);
            yield return null;
        }

        /// <summary>Общая подготовка: зёрна случайности, корни объектов и материалы.</summary>
        private void Prepare(int seed)
        {
            _random = new System.Random(seed);
            _root = transform;
            _structureRoot = new GameObject("Structures").transform;
            _structureRoot.SetParent(_root, false);
            _propRoot = new GameObject("Props").transform;
            _propRoot.SetParent(_root, false);

            WindowMaterial = MaterialLibrary.Emissive(new Color(1f, 0.86f, 0.58f), 1.4f);
            LampMaterial = MaterialLibrary.Emissive(new Color(1f, 0.92f, 0.72f), 1.6f);
            _windows = new MeshAccumulator();
        }

        // ---------------------------------------------------------------- земля и улицы

        private void BuildGround()
        {
            var ground = ProcGeometry.Create(
                ProcGeometry.Box(new Vector3(GameConfig.GroundSize, 0.2f, GameConfig.GroundSize)),
                MaterialLibrary.Solid(GroundColor, 0.05f),
                "Ground", _structureRoot);
            ground.transform.position = new Vector3(0f, -0.1f, 0f);
            ground.isStatic = true;
        }

        private void BuildRoads()
        {
            var roads = new MeshAccumulator();
            var markings = new MeshAccumulator();
            float size = GameConfig.GroundSize;
            float half = GameConfig.RoadHalfWidth;

            foreach (float axis in CityLayout.RoadAxes)
            {
                roads.AddBox(new Vector3(axis, 0f, 0f), new Vector3(half * 2f, 0.06f, size), Quaternion.identity);
                roads.AddBox(new Vector3(0f, 0f, axis), new Vector3(size, 0.06f, half * 2f), Quaternion.identity);
            }

            // Разделительная полоса — пунктир.
            for (int i = 0; i < CityLayout.RoadAxes.Length; i++)
            {
                float axis = CityLayout.RoadAxes[i];
                for (float t = -size * 0.5f; t < size * 0.5f; t += 7f)
                {
                    if (IsInsideIntersection(axis, t) || IsInsideIntersection(t, axis)) continue;
                    markings.AddBox(new Vector3(axis, 0.035f, t), new Vector3(0.28f, 0.02f, 3.2f), Quaternion.identity);
                    markings.AddBox(new Vector3(t, 0.035f, axis), new Vector3(3.2f, 0.02f, 0.28f), Quaternion.identity);
                }
            }

            // Зебры на подходах к перекрёсткам.
            foreach (float ax in CityLayout.RoadAxes)
            {
                foreach (float az in CityLayout.RoadAxes)
                {
                    for (int side = -1; side <= 1; side += 2)
                    {
                        for (float stripe = -half + 0.9f; stripe <= half - 0.9f; stripe += 1.25f)
                        {
                            markings.AddBox(new Vector3(ax + stripe, 0.035f, az + side * (half + 1.6f)), new Vector3(0.62f, 0.02f, 2.4f), Quaternion.identity);
                            markings.AddBox(new Vector3(ax + side * (half + 1.6f), 0.035f, az + stripe), new Vector3(2.4f, 0.02f, 0.62f), Quaternion.identity);
                        }
                    }
                }
            }

            RoadMaterial = MaterialLibrary.Solid(AsphaltColor, 0.12f);
            GameObject roadObject = ProcGeometry.Create(roads.ToMesh("Roads"), RoadMaterial, "Roads", _structureRoot);
            roadObject.isStatic = true;

            GameObject markingObject = ProcGeometry.Create(markings.ToMesh("RoadMarkings"), MaterialLibrary.Solid(MarkingColor, 0.1f), "RoadMarkings", _structureRoot);
            markingObject.isStatic = true;
        }

        private static bool IsInsideIntersection(float x, float z)
        {
            foreach (float ax in CityLayout.RoadAxes)
            {
                foreach (float az in CityLayout.RoadAxes)
                {
                    if (Mathf.Abs(x - ax) <= GameConfig.RoadHalfWidth + 1f &&
                        Mathf.Abs(z - az) <= GameConfig.RoadHalfWidth + 1f)
                    {
                        return true;
                    }
                }
            }
            return false;
        }

        private void BuildSidewalksAndLots()
        {
            var sidewalk = new MeshAccumulator();
            var lots = new MeshAccumulator();

            float sidewalkWidth = GameConfig.SidewalkWidth;
            float half = CityLayout.LotHalfSize;
            float slabHeight = 0.2f;

            foreach (District district in CityLayout.Districts)
            {
                Vector3 c = district.Center;
                float outer = half + sidewalkWidth;

                sidewalk.AddBox(new Vector3(c.x, slabHeight * 0.5f, c.z + half + sidewalkWidth * 0.5f), new Vector3(outer * 2f, slabHeight, sidewalkWidth), Quaternion.identity);
                sidewalk.AddBox(new Vector3(c.x, slabHeight * 0.5f, c.z - half - sidewalkWidth * 0.5f), new Vector3(outer * 2f, slabHeight, sidewalkWidth), Quaternion.identity);
                sidewalk.AddBox(new Vector3(c.x - half - sidewalkWidth * 0.5f, slabHeight * 0.5f, c.z), new Vector3(sidewalkWidth, slabHeight, half * 2f), Quaternion.identity);
                sidewalk.AddBox(new Vector3(c.x + half + sidewalkWidth * 0.5f, slabHeight * 0.5f, c.z), new Vector3(sidewalkWidth, slabHeight, half * 2f), Quaternion.identity);

                lots.AddBox(new Vector3(c.x, 0.05f, c.z), new Vector3(half * 2f, 0.1f, half * 2f), Quaternion.identity);
            }

            GameObject sidewalkObject = ProcGeometry.Create(sidewalk.ToMesh("Sidewalks"), MaterialLibrary.Solid(SidewalkColor, 0.08f), "Sidewalks", _structureRoot);
            sidewalkObject.isStatic = true;
            var sidewalkCollider = sidewalkObject.AddComponent<MeshCollider>();
            sidewalkCollider.sharedMesh = sidewalkObject.GetComponent<MeshFilter>().sharedMesh;

            GameObject lotsObject = ProcGeometry.Create(lots.ToMesh("Lots"), MaterialLibrary.Solid(LotColor, 0.05f), "Lots", _structureRoot);
            lotsObject.isStatic = true;
        }

        // ---------------------------------------------------------------- кварталы

        /// <summary>Строит один квартал: парк или набор зданий.</summary>
        private void BuildDistrict(District district)
        {
            if (district.Kind == DistrictKind.Park)
            {
                BuildPark(district);
                return;
            }

            // Промзона устроена иначе: цеха, трубы, цистерны и хлам.
            if (district.Kind == DistrictKind.Industrial)
            {
                BuildIndustrialZone(district);
                return;
            }

            int count = BuildingsInDistrict(district.Kind);
            float lotHalf = CityLayout.LotHalfSize;

            for (int i = 0; i < count; i++)
            {
                Vector3 position = BuildingPosition(district, i, count, lotHalf);

                BuildingSpec spec = BuildingFactory.RandomSpec(district.Kind, position, _random, lotHalf * 0.42f);
                spec.WallColor = BuildingFactory.WallColorFor(district.Kind, _random);
                spec.Center = position;

                Material wallMaterial = MaterialLibrary.Solid(spec.WallColor, 0.12f);
                GameObject building = BuildingFactory.Build(spec, _structureRoot, wallMaterial, WindowMaterial, _windows);
                building.isStatic = true;
            }
        }

        /// <summary>
        /// Промзона: фабричные корпуса, труба, цистерны и кучи хлама.
        /// Обычные дома здесь не строятся.
        /// </summary>
        private void BuildIndustrialZone(District district)
        {
            var zone = new GameObject("IndustrialZoneBuilder").AddComponent<IndustrialZoneBuilder>();
            zone.transform.SetParent(_root, false);
            zone.Build(district, _propRoot, _random);
        }

        private static int BuildingsInDistrict(DistrictKind kind)
        {
            switch (kind)
            {
                case DistrictKind.Downtown: return 2;
                case DistrictKind.Industrial: return 2;
                case DistrictKind.Civic: return 2;
                default: return 4;
            }
        }

        private Vector3 BuildingPosition(District district, int index, int count, float lotHalf)
        {
            Vector3 c = district.Center;
            if (count == 1) return c;

            float offset = lotHalf * 0.5f;
            switch (index)
            {
                case 0: return c + new Vector3(-offset, 0f, -offset);
                case 1: return c + new Vector3(offset, 0f, -offset);
                case 2: return c + new Vector3(-offset, 0f, offset);
                default: return c + new Vector3(offset, 0f, offset);
            }
        }

        private void BuildPark(District district)
        {
            Vector3 c = district.Center;
            var grass = ProcGeometry.Create(
                ProcGeometry.Box(new Vector3(CityLayout.LotHalfSize * 2f, 0.12f, CityLayout.LotHalfSize * 2f)),
                MaterialLibrary.Solid(GrassColor, 0.04f), "ParkGrass", _structureRoot);
            grass.transform.position = c + new Vector3(0f, 0.06f, 0f);
            grass.isStatic = true;

            var paths = new MeshAccumulator();
            paths.AddBox(c + new Vector3(0f, 0.14f, 0f), new Vector3(CityLayout.LotHalfSize * 2f, 0.06f, 2.4f), Quaternion.identity);
            paths.AddBox(c + new Vector3(0f, 0.14f, 0f), new Vector3(2.4f, 0.06f, CityLayout.LotHalfSize * 2f), Quaternion.identity);
            GameObject pathObject = ProcGeometry.Create(paths.ToMesh("ParkPaths"), MaterialLibrary.Solid(SidewalkColor, 0.08f), "ParkPaths", _structureRoot);
            pathObject.isStatic = true;

            for (int i = 0; i < 24; i++)
            {
                float x = c.x + (float)(_random.NextDouble() - 0.5) * CityLayout.LotHalfSize * 1.7f;
                float z = c.z + (float)(_random.NextDouble() - 0.5) * CityLayout.LotHalfSize * 1.7f;
                if (Mathf.Abs(x - c.x) < 2.5f || Mathf.Abs(z - c.z) < 2.5f) continue;
                AddTree(x, z);
            }
        }

        // ---------------------------------------------------------------- уличные объекты

        private void BuildStreetFurniture()
        {
            var dark = new MeshAccumulator();
            var wood = new MeshAccumulator();
            var glow = new MeshAccumulator();

            float half = GameConfig.RoadHalfWidth;
            float sidewalkOffset = half + 1.9f;

            foreach (float axis in CityLayout.RoadAxes)
            {
                foreach (float other in CityLayout.RoadAxes)
                {
                    for (int sx = -1; sx <= 1; sx += 2)
                    {
                        for (int sz = -1; sz <= 1; sz += 2)
                        {
                            float px = axis + sx * sidewalkOffset;
                            float pz = other + sz * sidewalkOffset;

                            // Фонарь: столб, кронштейн, плафон.
                            dark.AddBox(new Vector3(px, 2.4f, pz), new Vector3(0.2f, 4.8f, 0.2f), Quaternion.identity);
                            dark.AddBox(new Vector3(px - sx * 0.8f, 4.75f, pz), new Vector3(1.7f, 0.16f, 0.16f), Quaternion.identity);
                            glow.AddBox(new Vector3(px - sx * 1.55f, 4.6f, pz), new Vector3(0.7f, 0.2f, 0.34f), Quaternion.identity);
                        }
                    }
                }
            }

            // Скамейки, мусорные баки, гидранты — вдоль тротуаров.
            foreach (District district in CityLayout.Districts)
            {
                Vector3 c = district.Center;
                for (int i = 0; i < 4; i++)
                {
                    float x = c.x + (float)(_random.NextDouble() - 0.5) * CityLayout.LotHalfSize * 1.6f;
                    float z = c.z + (float)(_random.NextDouble() - 0.5) * CityLayout.LotHalfSize * 1.6f;
                    float side = _random.Next(4);
                    float offset = CityLayout.LotHalfSize + GameConfig.SidewalkWidth * 0.5f;

                    switch (side)
                    {
                        case 0: z = c.z + offset; break;
                        case 1: z = c.z - offset; break;
                        case 2: x = c.x + offset; break;
                        default: x = c.x - offset; break;
                    }

                    int kind = _random.Next(10);
                    if (kind < 3)
                    {
                        // Скамейка.
                        wood.AddBox(new Vector3(x, 0.55f, z), new Vector3(1.9f, 0.12f, 0.55f), Quaternion.identity);
                        wood.AddBox(new Vector3(x, 0.28f, z), new Vector3(1.9f, 0.55f, 0.12f), Quaternion.identity);
                    }
                    else if (kind < 5)
                    {
                        // Мусорный бак.
                        dark.AddBox(new Vector3(x, 0.55f, z), new Vector3(0.6f, 0.9f, 0.6f), Quaternion.identity);
                    }
                    else if (kind < 7)
                    {
                        // Гидрант.
                        dark.AddBox(new Vector3(x, 0.45f, z), new Vector3(0.3f, 0.9f, 0.3f), Quaternion.identity);
                    }
                    else if (kind < 9)
                    {
                        AddTree(x, z);
                    }
                }
            }

            // Остановки автобуса.
            for (int i = 0; i < 4; i++)
            {
                float axis = CityLayout.RoadAxes[i];
                float along = CityLayout.RoadAxes[(i + 2) % CityLayout.RoadAxes.Length];
                float x = axis + (GameConfig.RoadHalfWidth + 2.2f);
                float z = along;

                dark.AddBox(new Vector3(x - 1.2f, 1.4f, z - 1.4f), new Vector3(0.16f, 2.8f, 0.16f), Quaternion.identity);
                dark.AddBox(new Vector3(x - 1.2f, 1.4f, z + 1.4f), new Vector3(0.16f, 2.8f, 0.16f), Quaternion.identity);
                dark.AddBox(new Vector3(x - 0.8f, 2.85f, z), new Vector3(2.6f, 0.14f, 3.4f), Quaternion.identity);
                wood.AddBox(new Vector3(x - 1.4f, 0.6f, z), new Vector3(0.5f, 0.1f, 2.4f), Quaternion.identity);
            }

            GameObject darkObject = ProcGeometry.Create(dark.ToMesh("StreetDark"), MaterialLibrary.Solid(PropDarkColor, 0.3f, 0.4f), "StreetDark", _propRoot);
            darkObject.isStatic = true;

            GameObject woodObject = ProcGeometry.Create(wood.ToMesh("StreetWood"), MaterialLibrary.Solid(PropWoodColor, 0.1f), "StreetWood", _propRoot);
            woodObject.isStatic = true;

            GameObject glowObject = ProcGeometry.Create(glow.ToMesh("StreetLamps"), LampMaterial, "StreetLamps", _propRoot);
            glowObject.isStatic = true;
        }

        private void BuildTrafficLights()
        {
            float half = GameConfig.RoadHalfWidth;
            var poles = new MeshAccumulator();

            for (int i = 0; i < CityLayout.RoadAxes.Length; i++)
            {
                for (int j = 0; j < CityLayout.RoadAxes.Length; j++)
                {
                    float ax = CityLayout.RoadAxes[i];
                    float az = CityLayout.RoadAxes[j];

                    var root = new GameObject($"TrafficLight_{i}_{j}");
                    root.transform.SetParent(_propRoot, false);
                    root.transform.position = new Vector3(ax, 0f, az);

                    Material redMaterial = MakeLampMaterial(new Color(0.45f, 0.05f, 0.05f));
                    Material amberMaterial = MakeLampMaterial(new Color(0.45f, 0.30f, 0.03f));
                    Material greenMaterial = MakeLampMaterial(new Color(0.05f, 0.40f, 0.16f));

                    for (int sx = -1; sx <= 1; sx += 2)
                    {
                        for (int sz = -1; sz <= 1; sz += 2)
                        {
                            float px = sx * (half + 1.4f);
                            float pz = sz * (half + 1.4f);

                            poles.AddBox(new Vector3(ax + px, 1.9f, az + pz), new Vector3(0.18f, 3.8f, 0.18f), Quaternion.identity);
                            poles.AddBox(new Vector3(ax + px, 3.6f, az + pz), new Vector3(0.45f, 1.2f, 0.45f), Quaternion.identity);

                            var lampRoot = new GameObject("Lamp");
                            lampRoot.transform.SetParent(root.transform, false);
                            lampRoot.transform.localPosition = new Vector3(px, 3.6f, pz);

                            CreateLamp(lampRoot.transform, new Vector3(0f, 0.42f, 0f), redMaterial);
                            CreateLamp(lampRoot.transform, new Vector3(0f, 0f, 0f), amberMaterial);
                            CreateLamp(lampRoot.transform, new Vector3(0f, -0.42f, 0f), greenMaterial);
                        }
                    }

                    var group = root.AddComponent<TrafficLightGroup>();
                    group.Setup(i, j, redMaterial, amberMaterial, greenMaterial);
                    TrafficLights.Add(group);
                }
            }

            GameObject poleObject = ProcGeometry.Create(poles.ToMesh("TrafficLightPoles"), MaterialLibrary.Solid(PropDarkColor, 0.3f, 0.4f), "TrafficLightPoles", _propRoot);
            poleObject.isStatic = true;
        }

        private static void CreateLamp(Transform parent, Vector3 localPosition, Material material)
        {
            GameObject lamp = ProcGeometry.Create(ProcGeometry.Box(new Vector3(0.3f, 0.3f, 0.3f)), material, "Bulb", parent);
            lamp.transform.localPosition = localPosition;
        }

        private static Material MakeLampMaterial(Color color)
        {
            var material = new Material(MaterialLibrary.LitShader)
            {
                name = "TrafficBulb",
                hideFlags = HideFlags.DontSave
            };
            if (material.HasProperty("_BaseColor")) material.SetColor("_BaseColor", color);
            if (material.HasProperty("_Color")) material.SetColor("_Color", color);
            if (material.HasProperty("_EmissionColor"))
            {
                material.EnableKeyword("_EMISSION");
                material.SetColor("_EmissionColor", Color.black);
            }
            return material;
        }

        // ---------------------------------------------------------------- точки обслуживания

        private void BuildServicePoints()
        {
            foreach (ServicePoint service in CityLayout.ServicePoints)
            {
                var root = new GameObject("Service_" + service.Type);
                root.transform.SetParent(_structureRoot, false);
                root.transform.position = service.Position;
                root.transform.rotation = Quaternion.LookRotation(service.Facing, Vector3.up);
                service.Root = root;

                Color accent = AccentColorFor(service.Type);
                Material wall = MaterialLibrary.Solid(accent * 0.8f, 0.15f);

                var structure = new MeshAccumulator();
                switch (service.Type)
                {
                    case ServicePointType.CarShop:
                        structure.AddBox(new Vector3(0f, 2.6f, 3.4f), new Vector3(11f, 5.2f, 6f), Quaternion.identity);
                        structure.AddBox(new Vector3(0f, 5.6f, 3.4f), new Vector3(12f, 0.8f, 7f), Quaternion.identity);
                        structure.AddBox(new Vector3(0f, 1.6f, 0.5f), new Vector3(7.5f, 3.2f, 0.4f), Quaternion.identity);
                        break;

                    case ServicePointType.FuelStation:
                        structure.AddBox(new Vector3(0f, 3.2f, 3.7f), new Vector3(7f, 6.4f, 5f), Quaternion.identity);
                        structure.AddBox(new Vector3(0f, 4.4f, -0.6f), new Vector3(9f, 0.5f, 7f), Quaternion.identity);
                        structure.AddBox(new Vector3(-3f, 2.2f, -0.6f), new Vector3(0.5f, 4.4f, 0.5f), Quaternion.identity);
                        structure.AddBox(new Vector3(3f, 2.2f, -0.6f), new Vector3(0.5f, 4.4f, 0.5f), Quaternion.identity);
                        break;

                    case ServicePointType.Hospital:
                        structure.AddBox(new Vector3(0f, 4.2f, 3.7f), new Vector3(13f, 8.4f, 7f), Quaternion.identity);
                        structure.AddBox(new Vector3(0f, 8.8f, 3.7f), new Vector3(14f, 0.8f, 8f), Quaternion.identity);
                        structure.AddBox(new Vector3(0f, 1.8f, 0.4f), new Vector3(4f, 3.6f, 0.5f), Quaternion.identity);
                        break;

                    case ServicePointType.Market:
                        structure.AddBox(new Vector3(0f, 2.4f, 3.3f), new Vector3(9f, 4.8f, 5f), Quaternion.identity);
                        structure.AddBox(new Vector3(0f, 3.4f, -0.8f), new Vector3(10f, 0.4f, 6f), Quaternion.identity);
                        structure.AddBox(new Vector3(-4f, 1.7f, -0.8f), new Vector3(0.4f, 3.4f, 0.4f), Quaternion.identity);
                        structure.AddBox(new Vector3(4f, 1.7f, -0.8f), new Vector3(0.4f, 3.4f, 0.4f), Quaternion.identity);
                        break;

                    default: // PoliceStation
                        structure.AddBox(new Vector3(0f, 3.8f, 3.7f), new Vector3(11f, 7.6f, 7f), Quaternion.identity);
                        structure.AddBox(new Vector3(0f, 8f, 3.7f), new Vector3(12f, 0.8f, 8f), Quaternion.identity);
                        structure.AddBox(new Vector3(0f, 1.8f, 0.4f), new Vector3(3.5f, 3.6f, 0.5f), Quaternion.identity);
                        break;
                }

                GameObject body = ProcGeometry.Create(structure.ToMesh("ServiceBody"), wall, "Body", root.transform);
                var collider = body.AddComponent<BoxCollider>();
                collider.size = new Vector3(6f, 6f, 6f);
                collider.center = new Vector3(0f, 3f, 3.4f);

                TextMesh sign = SignFactory.Create(service.Name, root.transform,
                    new Vector3(0f, service.Type == ServicePointType.FuelStation ? 6.2f : 6.8f, 0.6f),
                    Quaternion.Euler(0f, 180f, 0f), Color.white, 1.1f);

                GameObject marker = ProcGeometry.Create(
                    ProcGeometry.Cylinder(1.5f, 6f, 10, false),
                    MaterialLibrary.Marker(accent, 0.22f), "Marker", root.transform);
                marker.transform.localPosition = new Vector3(0f, 3f, -2.6f);

                Services.Add(service);
            }
        }

        private static Color AccentColorFor(ServicePointType type)
        {
            switch (type)
            {
                case ServicePointType.CarShop: return new Color(0.85f, 0.35f, 0.55f);
                case ServicePointType.FuelStation: return new Color(0.90f, 0.55f, 0.20f);
                case ServicePointType.Hospital: return new Color(0.85f, 0.90f, 0.95f);
                case ServicePointType.Market: return new Color(0.35f, 0.75f, 0.50f);
                default: return new Color(0.30f, 0.50f, 0.85f);
            }
        }

        // ---------------------------------------------------------------- финальная сборка

        private void FlushWindows()
        {
            if (_windows == null || _windows.QuadCount == 0) return;
            GameObject windows = ProcGeometry.Create(_windows.ToMesh("CityWindows"), WindowMaterial, "CityWindows", _structureRoot);
            windows.isStatic = true;
        }

        /// <summary>Дерево: ствол и крона из двух коробок.</summary>
        private void AddTree(float x, float z)
        {
            var trunk = new MeshAccumulator();
            trunk.AddBox(new Vector3(x, 1.6f, z), new Vector3(0.45f, 3.2f, 0.45f), Quaternion.identity);
            GameObject trunkObject = ProcGeometry.Create(trunk.ToMesh("Trunk"), MaterialLibrary.Solid(PropWoodColor, 0.05f), "Trunk", _propRoot);
            trunkObject.isStatic = true;

            var leaves = new MeshAccumulator();
            leaves.AddBox(new Vector3(x, 4.4f, z), new Vector3(3.4f, 2.6f, 3.4f), Quaternion.Euler(0f, (float)_random.NextDouble() * 90f, 0f));
            leaves.AddBox(new Vector3(x + 0.5f, 6.0f, z - 0.3f), new Vector3(2.2f, 1.8f, 2.2f), Quaternion.Euler(0f, (float)_random.NextDouble() * 90f, 0f));
            GameObject leafObject = ProcGeometry.Create(leaves.ToMesh("Leaves"), MaterialLibrary.Solid(PropGreenColor, 0.05f), "Leaves", _propRoot);
            leafObject.isStatic = true;
        }

        /// <summary>Включает и выключает окна и фонари в зависимости от времени суток.</summary>
        public void UpdateLighting(float daylight)
        {
            if (WindowMaterial != null)
            {
                Color glassDay = new Color(0.18f, 0.22f, 0.28f);
                Color glassNight = new Color(0.95f, 0.82f, 0.55f);
                Color target = Color.Lerp(glassNight, glassDay, daylight);
                if (WindowMaterial.HasProperty("_BaseColor")) WindowMaterial.SetColor("_BaseColor", target);
                if (WindowMaterial.HasProperty("_Color")) WindowMaterial.SetColor("_Color", target);
                if (WindowMaterial.HasProperty("_EmissionColor"))
                {
                    WindowMaterial.SetColor("_EmissionColor", glassNight * Mathf.Lerp(2.1f, 0f, daylight));
                }
            }

            if (LampMaterial != null && LampMaterial.HasProperty("_EmissionColor"))
            {
                LampMaterial.SetColor("_EmissionColor", new Color(1f, 0.92f, 0.72f) * Mathf.Lerp(2.4f, 0.15f, daylight));
            }
        }
    }
}
