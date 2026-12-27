using UnityEngine;
using UnityEngine.UI;

namespace LastCity
{
    /// <summary>
    /// Помощники для сборки интерфейса прямо в коде.
    /// Готовых префабов интерфейса нет — всё создаётся при запуске.
    /// </summary>
    public static class UiFactory
    {
        private static Font _font;
        private static Texture2D _white;

        /// <summary>Шрифт интерфейса. Если встроенный недоступен — берём системный.</summary>
        public static Font DefaultFont
        {
            get
            {
                if (_font != null) return _font;

                _font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                if (_font == null) _font = Resources.GetBuiltinResource<Font>("Arial.ttf");

                if (_font == null)
                {
                    try
                    {
                        string[] names = Font.GetOSInstalledFontNames();
                        if (names != null && names.Length > 0)
                        {
                            _font = Font.CreateDynamicFontFromOSFont(names[0], 32);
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

        /// <summary>Белая текстура 1×1 — основа для всех прямоугольных элементов.</summary>
        public static Texture2D WhiteTexture
        {
            get
            {
                if (_white == null)
                {
                    _white = new Texture2D(1, 1, TextureFormat.RGBA32, false)
                    {
                        name = "UI_White",
                        hideFlags = HideFlags.DontSave
                    };
                    _white.SetPixel(0, 0, Color.white);
                    _white.Apply();
                }
                return _white;
            }
        }

        public static Canvas CreateCanvas(string name, Transform parent, int sortOrder = 0)
        {
            var go = new GameObject(name, typeof(RectTransform));
            if (parent != null) go.transform.SetParent(parent, false);

            var canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = sortOrder;

            var scaler = go.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;

            go.AddComponent<GraphicRaycaster>();
            return canvas;
        }

        public static Text CreateText(Transform parent, string name, string content, int fontSize,
                                      TextAnchor anchor, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);

            var text = go.AddComponent<Text>();
            text.font = DefaultFont;
            text.text = content;
            text.fontSize = fontSize;
            text.alignment = anchor;
            text.color = color;
            text.horizontalOverflow = HorizontalWrapMode.Overflow;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            text.raycastTarget = false;
            return text;
        }

        public static Image CreatePanel(Transform parent, string name, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);

            var image = go.AddComponent<Image>();
            image.sprite = SpriteFromTexture(WhiteTexture);
            image.color = color;
            image.raycastTarget = false;
            return image;
        }

        /// <summary>Круглая кнопка (для экранного джойстика и экранных кнопок).</summary>
        public static Image CreateCircle(Transform parent, string name, Color color)
        {
            Image image = CreatePanel(parent, name, color);
            image.sprite = CircleSprite();
            return image;
        }

        public static Sprite CircleSprite()
        {
            const int size = 64;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                name = "UI_Circle",
                hideFlags = HideFlags.DontSave,
                wrapMode = TextureWrapMode.Clamp
            };

            float radius = size * 0.5f - 1f;
            Vector2 center = new Vector2(size * 0.5f, size * 0.5f);

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float distance = Vector2.Distance(new Vector2(x, y), center);
                    float alpha = Mathf.Clamp01(radius - distance);
                    texture.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
                }
            }

            texture.Apply();
            return Sprite.Create(texture, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f), 100f);
        }

        private static Sprite _whiteSprite;

        public static Sprite SpriteFromTexture(Texture2D texture)
        {
            if (_whiteSprite == null)
            {
                _whiteSprite = Sprite.Create(texture, new Rect(0f, 0f, texture.width, texture.height),
                    new Vector2(0.5f, 0.5f), 100f);
            }
            return _whiteSprite;
        }

        /// <summary>Растягивает прямоугольник по якорям и смещениям.</summary>
        public static RectTransform Stretch(RectTransform rect, Vector2 anchorMin, Vector2 anchorMax,
                                             Vector2 offsetMin, Vector2 offsetMax)
        {
            rect.anchorMin = anchorMin;
            rect.anchorMax = anchorMax;
            rect.offsetMin = offsetMin;
            rect.offsetMax = offsetMax;
            return rect;
        }

        /// <summary>Ставит прямоугольник в фиксированную позицию относительно якорей.</summary>
        public static RectTransform Place(RectTransform rect, Vector2 anchor, Vector2 pivot, Vector2 position, Vector2 size)
        {
            rect.anchorMin = anchor;
            rect.anchorMax = anchor;
            rect.pivot = pivot;
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
            return rect;
        }
    }
}
