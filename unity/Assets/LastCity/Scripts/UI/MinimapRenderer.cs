using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace LastCity
{
    /// <summary>
    /// Мини-карта: рисует улицы, игрока, машины и цели прямо в текстуру.
    /// Обновляется несколько раз в секунду, чтобы не тратить ресурсы телефона.
    /// </summary>
    public class MinimapRenderer : MonoBehaviour
    {
        public const int Size = 160;
        public const float WorldRange = 140f;

        private Texture2D _texture;
        private Color32[] _pixels;
        private Image _image;
        private float _timer;

        private static readonly Color32 Background = new Color32(24, 26, 32, 235);
        private static readonly Color32 RoadColor = new Color32(72, 76, 84, 255);
        private static readonly Color32 BlockColor = new Color32(44, 48, 56, 255);
        private static readonly Color32 PlayerColor = new Color32(255, 235, 120, 255);
        private static readonly Color32 CarColor = new Color32(110, 170, 255, 255);
        private static readonly Color32 TargetColor = new Color32(120, 255, 170, 255);
        private static readonly Color32 EventColor = new Color32(255, 190, 90, 255);

        public void Initialize(Transform parent)
        {
            _texture = new Texture2D(Size, Size, TextureFormat.RGBA32, false)
            {
                name = "Minimap",
                filterMode = FilterMode.Point,
                hideFlags = HideFlags.DontSave
            };
            _pixels = new Color32[Size * Size];

            var frame = UiFactory.CreatePanel(parent, "MinimapFrame", new Color(0f, 0f, 0f, 0.55f));
            UiFactory.Place(frame.rectTransform, new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-20f, 20f), new Vector2(200f, 200f));

            _image = UiFactory.CreatePanel(frame.transform, "Minimap", Color.white);
            UiFactory.Stretch(_image.rectTransform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            _image.sprite = UiFactory.SpriteFromTexture(_texture);
            _image.raycastTarget = false;

            Fill(Background);
        }

        private void Fill(Color32 color)
        {
            for (int i = 0; i < _pixels.Length; i++) _pixels[i] = color;
        }

        private void Update()
        {
            _timer -= Time.deltaTime;
            if (_timer > 0f) return;
            _timer = 0.25f;
            Redraw();
        }

        /// <summary>Перерисовывает карту вокруг игрока.</summary>
        public void Redraw()
        {
            if (_texture == null) return;

            PlayerInteractor interactor = UnityCompat.FindFirst<PlayerInteractor>();
            if (interactor == null) return;

            Vector3 focus = interactor.CurrentVehicle != null
                ? interactor.CurrentVehicle.transform.position
                : interactor.transform.position;

            Fill(Background);

            // Кварталы.
            foreach (District district in CityLayout.Districts)
            {
                Vector3 c = district.Center;
                DrawRect(c.x - CityLayout.LotHalfSize, c.z - CityLayout.LotHalfSize,
                    CityLayout.LotHalfSize * 2f, CityLayout.LotHalfSize * 2f, BlockColor, focus);
            }

            // Улицы.
            foreach (float axis in CityLayout.RoadAxes)
            {
                DrawRect(axis - GameConfig.RoadHalfWidth, -WorldRange, GameConfig.RoadHalfWidth * 2f, WorldRange * 2f, RoadColor, focus);
                DrawRect(-WorldRange, axis - GameConfig.RoadHalfWidth, WorldRange * 2f, GameConfig.RoadHalfWidth * 2f, RoadColor, focus);
            }

            // Точки обслуживания.
            foreach (ServicePoint service in CityLayout.ServicePoints)
            {
                DrawDot(service.Position, new Color32(120, 255, 170, 255), 2, focus);
            }

            // Текущее городское событие — свалку тоже надо найти.
            CityEventSystem events = UnityCompat.FindFirst<CityEventSystem>();
            if (events != null && events.Current != null)
            {
                DrawDot(events.CurrentPosition(), EventColor, 3, focus);
            }

            // Цели задания.
            MissionManager missions = UnityCompat.FindFirst<MissionManager>();
            if (missions != null && missions.Current != null)
            {
                foreach (Vector3 waypoint in missions.RemainingWaypoints())
                {
                    DrawDot(waypoint, TargetColor, 2, focus);
                }
            }

            // Машины.
            VehicleController[] vehicles = UnityCompat.FindAll<VehicleController>();
            foreach (VehicleController vehicle in vehicles)
            {
                if (vehicle == null) continue;
                if (vehicle.IsPlayerControlled) continue;
                DrawDot(vehicle.transform.position, CarColor, 1, focus);
            }

            // Игрок.
            DrawDot(focus, PlayerColor, 3, focus);

            _texture.SetPixels32(_pixels);
            _texture.Apply(false);
        }

        private void DrawRect(float worldX, float worldZ, float width, float depth, Color32 color, Vector3 focus)
        {
            int x0 = WorldToPixel(worldX, focus.x);
            int x1 = WorldToPixel(worldX + width, focus.x);
            int z0 = WorldToPixel(worldZ, focus.z);
            int z1 = WorldToPixel(worldZ + depth, focus.z);

            for (int x = Mathf.Min(x0, x1); x <= Mathf.Max(x0, x1); x++)
            {
                for (int z = Mathf.Min(z0, z1); z <= Mathf.Max(z0, z1); z++)
                {
                    SetPixel(x, z, color);
                }
            }
        }

        private void DrawDot(Vector3 world, Color32 color, int radius, Vector3 focus)
        {
            int px = WorldToPixel(world.x, focus.x);
            int pz = WorldToPixel(world.z, focus.z);
            for (int dx = -radius; dx <= radius; dx++)
            {
                for (int dz = -radius; dz <= radius; dz++)
                {
                    if (dx * dx + dz * dz > radius * radius) continue;
                    SetPixel(px + dx, pz + dz, color);
                }
            }
        }

        private void SetPixel(int x, int z, Color32 color)
        {
            if (x < 0 || x >= Size || z < 0 || z >= Size) return;
            _pixels[z * Size + x] = color;
        }

        private int WorldToPixel(float world, float focus)
        {
            float normalized = (world - focus) / WorldRange * 0.5f + 0.5f;
            return Mathf.Clamp(Mathf.RoundToInt(normalized * (Size - 1)), 0, Size - 1);
        }
    }
}
