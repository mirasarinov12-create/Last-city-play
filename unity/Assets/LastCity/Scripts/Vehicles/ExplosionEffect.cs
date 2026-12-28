using UnityEngine;

namespace LastCity
{
    /// <summary>
    /// Взрыв разбитой машины: огненный шар, ударная волна по земле
    /// и разлетающиеся искры. Эффект живёт около секунды и сам себя убирает.
    ///
    /// Сделан по образцу взрыва из браузерной версии.
    /// </summary>
    public class ExplosionEffect : MonoBehaviour
    {
        private Transform _ball;
        private Transform _wave;
        private Material _ballMaterial;
        private Material _waveMaterial;
        private float _timer;

        /// <summary>Создаёт взрыв в точке.</summary>
        public static void Create(Vector3 position, Transform parent)
        {
            var root = new GameObject("Explosion");
            if (parent != null) root.transform.SetParent(parent, false);
            root.transform.position = position;

            root.AddComponent<ExplosionEffect>().Build();
        }

        private void Build()
        {
            _timer = GameConfig.ExplosionDuration;

            // Свои материалы: общие из библиотеки трогать нельзя —
            // они используются ещё и в витрине, и в маячках заданий.
            _ballMaterial = MakeGlow(new Color(1f, 0.39f, 0.09f));
            _waveMaterial = MakeGlow(new Color(1f, 0.61f, 0.2f));

            GameObject ball = ProcGeometry.Create(ProcGeometry.Sphere(1f, 10, 6), _ballMaterial, "Fireball", transform);
            ball.transform.localPosition = new Vector3(0f, 0.3f, 0f);
            _ball = ball.transform;

            GameObject wave = ProcGeometry.Create(ProcGeometry.Cylinder(1f, 0.08f, 16), _waveMaterial, "Shockwave", transform);
            wave.transform.localPosition = new Vector3(0f, -1.0f, 0f);
            _wave = wave.transform;

            if (AudioSystem.Instance != null) AudioSystem.Instance.PlayExplosion(transform.position);
        }

        /// <summary>Полупрозрачный светящийся материал для эффекта.</summary>
        private static Material MakeGlow(Color color)
        {
            var mat = new Material(MaterialLibrary.LitShader)
            {
                name = "ExplosionGlow",
                hideFlags = HideFlags.DontSave
            };

            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
            if (mat.HasProperty("_Color")) mat.SetColor("_Color", color);
            if (mat.HasProperty("_Surface")) mat.SetFloat("_Surface", 1f);
            if (mat.HasProperty("_Blend")) mat.SetFloat("_Blend", 0f);
            if (mat.HasProperty("_SrcBlend")) mat.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
            if (mat.HasProperty("_DstBlend")) mat.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            if (mat.HasProperty("_ZWrite")) mat.SetFloat("_ZWrite", 0f);
            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", 0.5f);

            mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            mat.DisableKeyword("_ALPHATEST_ON");
            mat.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;

            return mat;
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            _timer -= dt;

            float t = 1f - Mathf.Clamp01(_timer / GameConfig.ExplosionDuration);

            if (_ball != null)
            {
                float scale = 1.4f + t * 6f;
                _ball.localScale = new Vector3(scale, scale, scale);
                SetOpacity(_ballMaterial, Mathf.Max(0f, (1f - t) * 0.85f));
            }

            if (_wave != null)
            {
                float scale = 0.8f + t * 12f;
                _wave.localScale = new Vector3(scale, 1f, scale);
                SetOpacity(_waveMaterial, Mathf.Max(0f, (1f - t) * 0.7f));
            }

            if (_timer <= 0f) Destroy(gameObject);
        }

        private void OnDestroy()
        {
            if (_ballMaterial != null) Destroy(_ballMaterial);
            if (_waveMaterial != null) Destroy(_waveMaterial);
        }

        /// <summary>Меняет прозрачность материала — так эффект гаснет.</summary>
        private static void SetOpacity(Material material, float opacity)
        {
            if (material == null) return;

            Color color = material.color;
            color.a = opacity;
            material.color = color;
        }
    }
}
