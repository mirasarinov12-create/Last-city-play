using System.Collections.Generic;
using UnityEngine;

namespace LastCity
{
    /// <summary>
    /// Материалы создаются в рантайме из палитры.
    /// Так в проекте нет ни одного .mat-файла, который мог бы «потеряться»
    /// при переносе, и нет риска получить розовый (не найденный) материал.
    /// </summary>
    public static class MaterialLibrary
    {
        private static readonly Dictionary<string, Material> Cache = new Dictionary<string, Material>();
        private static Shader _lit;
        private static Shader _unlit;

        /// <summary>Основной освещаемый шейдер (URP Lit).</summary>
        public static Shader LitShader
        {
            get
            {
                if (_lit == null)
                {
                    _lit = Shader.Find("Universal Render Pipeline/Lit");
                    if (_lit == null) _lit = Shader.Find("Standard");
                    if (_lit == null) _lit = Shader.Find("Diffuse");
                    if (_lit == null) _lit = Shader.Find("UI/Default");
                }
                return _lit;
            }
        }

        /// <summary>Неосвещаемый шейдер (для маячков, меток на карте).</summary>
        public static Shader UnlitShader
        {
            get
            {
                if (_unlit == null)
                {
                    _unlit = Shader.Find("Universal Render Pipeline/Unlit");
                    if (_unlit == null) _unlit = Shader.Find("Unlit/Color");
                    if (_unlit == null) _unlit = Shader.Find("UI/Default");
                }
                return _unlit;
            }
        }

        /// <summary>Обычный матовый материал заданного цвета.</summary>
        public static Material Solid(Color color, float smoothness = 0.18f, float metallic = 0f)
        {
            string key = $"lit_{ColorKey(color)}_{smoothness:0.00}_{metallic:0.00}";
            if (Cache.TryGetValue(key, out Material cached) && cached != null) return cached;

            var mat = new Material(LitShader)
            {
                name = key,
                hideFlags = HideFlags.DontSave
            };
            SetColor(mat, color);
            SetFloatSafe(mat, "_Smoothness", smoothness);
            SetFloatSafe(mat, "_Glossiness", smoothness);
            SetFloatSafe(mat, "_Metallic", metallic);

            Cache[key] = mat;
            return mat;
        }

        /// <summary>Материал, который сам светится (окна ночью, маячок, фары).</summary>
        public static Material Emissive(Color color, float intensity = 1.6f)
        {
            string key = $"emi_{ColorKey(color)}_{intensity:0.00}";
            if (Cache.TryGetValue(key, out Material cached) && cached != null) return cached;

            var mat = new Material(LitShader)
            {
                name = key,
                hideFlags = HideFlags.DontSave
            };
            SetColor(mat, color);
            SetFloatSafe(mat, "_Smoothness", 0.4f);
            SetFloatSafe(mat, "_Glossiness", 0.4f);
            SetFloatSafe(mat, "_Metallic", 0f);

            if (mat.HasProperty("_EmissionColor"))
            {
                mat.EnableKeyword("_EMISSION");
                mat.SetColor("_EmissionColor", color * intensity);
                mat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
            }

            Cache[key] = mat;
            return mat;
        }

        /// <summary>Полупрозрачный материал (стёкла витрин, маячки заданий).</summary>
        public static Material Transparent(Color color, float opacity = 0.45f)
        {
            string key = $"trn_{ColorKey(color)}_{opacity:0.00}";
            if (Cache.TryGetValue(key, out Material cached) && cached != null) return cached;

            var mat = new Material(LitShader)
            {
                name = key,
                hideFlags = HideFlags.DontSave
            };
            SetColor(mat, color);

            // URP Lit: прозрачность задаётся через поверхностный режим и alpha.
            if (mat.HasProperty("_Surface")) mat.SetFloat("_Surface", 1f);
            if (mat.HasProperty("_Blend")) mat.SetFloat("_Blend", 0f);
            if (mat.HasProperty("_SrcBlend")) mat.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
            if (mat.HasProperty("_DstBlend")) mat.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            if (mat.HasProperty("_ZWrite")) mat.SetFloat("_ZWrite", 0f);
            if (mat.HasProperty("_AlphaClip")) mat.SetFloat("_AlphaClip", 0f);
            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", 0.7f);
            if (mat.HasProperty("_Glossiness")) mat.SetFloat("_Glossiness", 0.7f);

            mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            mat.DisableKeyword("_ALPHATEST_ON");
            mat.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;

            Cache[key] = mat;
            return mat;
        }

        /// <summary>Материал, который всегда виден сквозь стены (маркеры).</summary>
        public static Material Marker(Color color, float opacity = 0.4f)
        {
            string key = $"mrk_{ColorKey(color)}_{opacity:0.00}";
            if (Cache.TryGetValue(key, out Material cached) && cached != null) return cached;

            var mat = new Material(UnlitShader)
            {
                name = key,
                hideFlags = HideFlags.DontSave
            };
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", new Color(color.r, color.g, color.b, opacity));
            if (mat.HasProperty("_Color")) mat.SetColor("_Color", new Color(color.r, color.g, color.b, opacity));

            mat.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
            mat.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            mat.SetInt("_ZWrite", 0);
            mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            mat.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;

            Cache[key] = mat;
            return mat;
        }

        public static void ClearCache()
        {
            Cache.Clear();
        }

        private static void SetColor(Material mat, Color color)
        {
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
            if (mat.HasProperty("_Color")) mat.SetColor("_Color", color);
        }

        private static void SetFloatSafe(Material mat, string prop, float value)
        {
            if (mat.HasProperty(prop)) mat.SetFloat(prop, value);
        }

        private static string ColorKey(Color c) =>
            $"{Mathf.RoundToInt(c.r * 255f):X2}{Mathf.RoundToInt(c.g * 255f):X2}{Mathf.RoundToInt(c.b * 255f):X2}{Mathf.RoundToInt(c.a * 255f):X2}";
    }
}
