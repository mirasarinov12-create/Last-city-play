using UnityEngine;
using UnityEngine.UI;

namespace LastCity
{
    /// <summary>
    /// 3D-шоурум в меню автосалона: выбранная машина показывается живым трёхмерным
    /// обзором, который медленно вращается.
    ///
    /// Сцена шоурума живёт на отдельном слое далеко под городом и рендерится
    /// своей камерой в RenderTexture — так она не мешает игровому миру
    /// и не тратит время на отрисовку, когда окно закрыто.
    /// </summary>
    public class CarShowroom : MonoBehaviour
    {
        /// <summary>Слой, на котором живёт сцена шоурума.</summary>
        public const int PreviewLayer = 31;

        /// <summary>Скорость вращения модели, градусов в секунду.</summary>
        private const float RotationSpeed = 16f;

        private RawImage _image;
        private Camera _camera;
        private RenderTexture _texture;
        private Transform _stage;
        private Transform _pivot;
        private Transform _model;
        private float _angle;

        /// <summary>Текущая показанная машина.</summary>
        public VehicleDefinition Definition { get; private set; }

        /// <summary>Создаёт камеру, свет и сцену шоурума.</summary>
        public void Initialize(RawImage image)
        {
            _image = image;

            bool mobile = Application.isMobilePlatform;
            int width = mobile ? 640 : 768;
            int height = mobile ? 320 : 384;

            _texture = new RenderTexture(width, height, 16, RenderTextureFormat.ARGB32)
            {
                name = "LAST_CITY_CarPreview",
                antiAliasing = mobile ? 1 : 2,
                useMipMap = false,
                autoGenerateMips = false
            };
            _texture.Create();

            if (_image != null) _image.texture = _texture;

            _stage = new GameObject("CarPreviewStage").transform;
            _stage.position = new Vector3(0f, -500f, 0f);

            _pivot = new GameObject("PreviewPivot").transform;
            _pivot.SetParent(_stage, false);

            GameObject cameraObject = new GameObject("CarPreviewCamera");
            cameraObject.transform.SetParent(_stage, false);
            _camera = cameraObject.AddComponent<Camera>();
            _camera.clearFlags = CameraClearFlags.SolidColor;
            _camera.backgroundColor = new Color(0.035f, 0.055f, 0.08f, 1f);
            _camera.fieldOfView = 32f;
            _camera.nearClipPlane = 0.1f;
            _camera.farClipPlane = 120f;
            _camera.cullingMask = 1 << PreviewLayer;
            _camera.targetTexture = _texture;
            _camera.enabled = false;

            CreateLight("CarPreviewKeyLight", new Vector3(38f, -32f, 0f), 1.45f, new Color(1f, 0.91f, 0.78f));
            CreateLight("CarPreviewFillLight", new Vector3(16f, 148f, 0f), 0.6f, new Color(0.55f, 0.72f, 1f));

            // Слой шоурума не должен попадать в кадр игровой камеры.
            Camera mainCamera = Camera.main;
            if (mainCamera != null)
            {
                mainCamera.cullingMask &= ~(1 << PreviewLayer);
            }
        }

        private void CreateLight(string name, Vector3 euler, float intensity, Color color)
        {
            GameObject lightObject = new GameObject(name);
            lightObject.transform.SetParent(_stage, false);
            lightObject.transform.localRotation = Quaternion.Euler(euler);

            Light light = lightObject.AddComponent<Light>();
            light.type = LightType.Directional;
            light.intensity = intensity;
            light.color = color;
            light.cullingMask = 1 << PreviewLayer;
        }

        /// <summary>Показывает машину в витрине.</summary>
        public void Show(VehicleDefinition definition)
        {
            Definition = definition;
            if (_stage == null || definition == null) return;

            if (_model != null)
            {
                // Сразу прячем старую модель: Destroy срабатывает только в конце кадра.
                _model.gameObject.SetActive(false);
                Destroy(_model.gameObject);
                _model = null;
            }

            GameObject model = VehicleFactory.Create(definition, _pivot);
            _model = model.transform;
            _model.localPosition = Vector3.zero;
            _model.localRotation = Quaternion.identity;
            SetLayerRecursive(_model, PreviewLayer);

            FrameCamera(definition);
        }

        /// <summary>Ставит камеру так, чтобы машина целиком попала в кадр.</summary>
        private void FrameCamera(VehicleDefinition definition)
        {
            if (_camera == null) return;

            float size = Mathf.Max(definition.Length, definition.Height);
            float halfFov = _camera.fieldOfView * 0.5f * Mathf.Deg2Rad;
            float distance = (size * 0.5f) / Mathf.Tan(halfFov) * 1.45f;

            float azimuth = 38f * Mathf.Deg2Rad;
            float elevation = 17f * Mathf.Deg2Rad;

            Vector3 focus = new Vector3(0f, definition.Height * 0.42f, 0f);
            Vector3 offset = new Vector3(
                Mathf.Sin(azimuth) * Mathf.Cos(elevation),
                Mathf.Sin(elevation),
                Mathf.Cos(azimuth) * Mathf.Cos(elevation)) * distance;

            _camera.transform.localPosition = focus + offset;
            _camera.transform.localRotation = Quaternion.LookRotation(-offset, Vector3.up);
        }

        private static void SetLayerRecursive(Transform root, int layer)
        {
            root.gameObject.layer = layer;
            foreach (Transform child in root) SetLayerRecursive(child, layer);
        }

        /// <summary>Включает или выключает рендеринг витрины.</summary>
        public void SetActive(bool value)
        {
            if (_camera != null) _camera.enabled = value;
        }

        public bool IsActive => _camera != null && _camera.enabled;

        private void Update()
        {
            if (_pivot == null || !IsActive) return;

            _angle += RotationSpeed * Time.deltaTime;
            _pivot.localRotation = Quaternion.Euler(0f, _angle, 0f);
        }

        private void OnDestroy()
        {
            if (_camera != null)
            {
                _camera.targetTexture = null;
                Destroy(_camera.gameObject);
            }

            if (_texture != null)
            {
                if (_image != null) _image.texture = null;
                _texture.Release();
                Destroy(_texture);
            }

            if (_stage != null) Destroy(_stage.gameObject);
        }
    }
}
