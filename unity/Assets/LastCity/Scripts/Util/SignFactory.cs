using UnityEngine;

namespace LastCity
{
    /// <summary>
    /// Делает объёмные надписи (вывески магазинов, названия улиц).
    /// Использует встроенный шрифт Unity и подменяет материал на URP-совместимый,
    /// чтобы надписи не превратились в розовые квадраты.
    /// </summary>
    public static class SignFactory
    {
        private static Font _font;
        private static bool _fontResolved;

        /// <summary>Шрифт по умолчанию (может быть null, если в системе нет ни одного шрифта).</summary>
        public static Font DefaultFont
        {
            get
            {
                if (_fontResolved) return _font;
                _fontResolved = true;

                _font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                if (_font == null) _font = Resources.GetBuiltinResource<Font>("Arial.ttf");

                if (_font == null)
                {
                    try
                    {
                        string[] names = Font.GetOSInstalledFontNames();
                        if (names != null && names.Length > 0)
                        {
                            _font = Font.CreateDynamicFontFromOSFont(names[0], 48);
                        }
                    }
                    catch
                    {
                        _font = null;
                    }
                }

                return _font;
            }
        }

        /// <summary>
        /// Создаёт вывеску. Возвращает null, если шрифт недоступен — вывеска просто не появится.
        /// </summary>
        public static TextMesh Create(string text, Transform parent, Vector3 localPosition, Quaternion localRotation,
                                      Color color, float worldHeight = 1.2f)
        {
            Font font = DefaultFont;
            if (font == null || string.IsNullOrEmpty(text)) return null;

            var go = new GameObject("Sign_" + text);
            if (parent != null) go.transform.SetParent(parent, false);
            go.transform.localPosition = localPosition;
            go.transform.localRotation = localRotation;

            var textMesh = go.AddComponent<TextMesh>();
            textMesh.font = font;
            textMesh.text = text;
            textMesh.fontSize = 64;
            textMesh.characterSize = Mathf.Max(0.01f, worldHeight / 64f);
            textMesh.anchor = TextAnchor.MiddleCenter;
            textMesh.alignment = TextAlignment.Center;
            textMesh.color = color;
            textMesh.fontStyle = FontStyle.Bold;

            var renderer = go.GetComponent<MeshRenderer>();
            if (renderer != null)
            {
                Texture atlas = font.material != null ? font.material.mainTexture : null;
                Shader shader = MaterialLibrary.UnlitShader;
                if (atlas != null && shader != null)
                {
                    var material = new Material(shader) { hideFlags = HideFlags.DontSave };
                    if (material.HasProperty("_BaseMap")) material.SetTexture("_BaseMap", atlas);
                    if (material.HasProperty("_MainTex")) material.SetTexture("_MainTex", atlas);
                    if (material.HasProperty("_BaseColor")) material.SetColor("_BaseColor", color);
                    if (material.HasProperty("_Color")) material.SetColor("_Color", color);

                    if (material.HasProperty("_Surface")) material.SetFloat("_Surface", 1f);
                    if (material.HasProperty("_SrcBlend")) material.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
                    if (material.HasProperty("_DstBlend")) material.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
                    if (material.HasProperty("_ZWrite")) material.SetFloat("_ZWrite", 0f);
                    material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                    material.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;

                    renderer.sharedMaterial = material;
                }
            }

            return textMesh;
        }
    }
}
