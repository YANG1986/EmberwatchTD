using System;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace Emberwatch
{
    /// <summary>Runtime UGUI construction. No prefabs, imported fonts or UI sprites needed.</summary>
    public static class UIFactory
    {
        private static bool _initialized;
        public static Font UiFont { get; private set; }
        public static Sprite RoundedSprite { get; private set; }
        public static Sprite SquareSprite { get; private set; }

        public static void Initialize()
        {
            if (_initialized)
            {
                return;
            }

            _initialized = true;
            UiFont = CreateFont();
            RoundedSprite = CreateRoundedSprite(64, 16f);
            SquareSprite = CreateSquareSprite();
        }

        private static Font CreateFont()
        {
            // A bundled OFL font is required on WebGL, where operating-system fonts do
            // not exist. Using it in the editor and native builds too keeps the layout
            // identical across all three targets.
            try
            {
                Font bundled = Resources.Load<Font>("Fonts/NotoSansSC-Regular");
                if (bundled != null)
                {
                    return bundled;
                }
            }
            catch (Exception)
            {
                // Fall through to the operating-system font list below.
            }

            string[] preferred =
            {
                "PingFang SC", "Hiragino Sans GB", "Microsoft YaHei", "Microsoft YaHei UI",
                "SimHei", "Noto Sans CJK SC", "Source Han Sans SC", "Arial Unicode MS", "Arial"
            };
            Font font = null;
            try
            {
                font = Font.CreateDynamicFontFromOSFont(preferred, 28);
            }
            catch (Exception)
            {
                font = null;
            }

            if (font == null)
            {
                try
                {
                    font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                }
                catch (Exception)
                {
                    font = null;
                }
            }

            return font;
        }

        private static Sprite CreateSquareSprite()
        {
            Texture2D texture = new Texture2D(4, 4, TextureFormat.RGBA32, false);
            Color[] pixels = new Color[16];
            for (int i = 0; i < pixels.Length; i++)
            {
                pixels[i] = Color.white;
            }

            texture.SetPixels(pixels);
            texture.Apply();
            return Sprite.Create(texture, new Rect(0f, 0f, 4f, 4f), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect);
        }

        private static Sprite CreateRoundedSprite(int size, float radius)
        {
            Texture2D texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
            texture.wrapMode = TextureWrapMode.Clamp;
            texture.filterMode = FilterMode.Bilinear;
            Color32[] pixels = new Color32[size * size];
            float half = size * 0.5f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float px = Mathf.Abs((x + 0.5f) - half) - (half - radius);
                    float py = Mathf.Abs((y + 0.5f) - half) - (half - radius);
                    float outside = Mathf.Sqrt(Mathf.Max(px, 0f) * Mathf.Max(px, 0f) + Mathf.Max(py, 0f) * Mathf.Max(py, 0f));
                    float inside = Mathf.Max(px, py);
                    float distance = Mathf.Max(inside, 0f) + outside - Mathf.Max(inside, 0f) - radius;
                    // Recompute using the standard rounded-rectangle signed distance.
                    float qx = Mathf.Abs((x + 0.5f) - half) - (half - radius);
                    float qy = Mathf.Abs((y + 0.5f) - half) - (half - radius);
                    float outsideDistance = new Vector2(Mathf.Max(qx, 0f), Mathf.Max(qy, 0f)).magnitude;
                    distance = outsideDistance + Mathf.Min(Mathf.Max(qx, qy), 0f) - radius;
                    float alpha = Mathf.Clamp01(0.5f - distance);
                    pixels[y * size + x] = new Color32(255, 255, 255, (byte)(alpha * 255f));
                }
            }

            texture.SetPixels32(pixels);
            texture.Apply();
            return Sprite.Create(texture, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f), 100f, 0,
                SpriteMeshType.FullRect, new Vector4(20f, 20f, 20f, 20f));
        }

        public static RectTransform CreateRect(string name, Transform parent)
        {
            GameObject gameObject = new GameObject(name, typeof(RectTransform));
            gameObject.transform.SetParent(parent, false);
            return gameObject.GetComponent<RectTransform>();
        }

        public static RectTransform CreateStretch(string name, Transform parent)
        {
            RectTransform rect = CreateRect(name, parent);
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
            return rect;
        }

        public static void Anchor(RectTransform rect, Vector2 anchor, Vector2 pivot, Vector2 position, Vector2 size)
        {
            rect.anchorMin = anchor;
            rect.anchorMax = anchor;
            rect.pivot = pivot;
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
        }

        public static Image CreatePanel(Transform parent, string name, Vector2 anchorMin, Vector2 anchorMax,
            Vector2 offsetMin, Vector2 offsetMax, Color color, bool rounded = true)
        {
            RectTransform rect = CreateRect(name, parent);
            rect.anchorMin = anchorMin;
            rect.anchorMax = anchorMax;
            rect.offsetMin = offsetMin;
            rect.offsetMax = offsetMax;
            Image image = rect.gameObject.AddComponent<Image>();
            image.sprite = rounded ? RoundedSprite : SquareSprite;
            image.type = (rounded && RoundedSprite != null) ? Image.Type.Sliced : Image.Type.Simple;
            image.color = color;
            image.raycastTarget = true;
            return image;
        }

        public static Image CreatePanelAnchored(Transform parent, string name, Vector2 anchor, Vector2 pivot,
            Vector2 position, Vector2 size, Color color, bool rounded = true)
        {
            Image image = CreatePanel(parent, name, anchor, anchor, Vector2.zero, Vector2.zero, color, rounded);
            RectTransform rect = image.rectTransform;
            rect.pivot = pivot;
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
            return image;
        }

        public static Text CreateText(Transform parent, string name, string text, int fontSize, TextAnchor alignment,
            Color color, Vector2 anchorMin, Vector2 anchorMax, Vector2 offsetMin, Vector2 offsetMax,
            FontStyle fontStyle = FontStyle.Normal, bool shadow = true)
        {
            RectTransform rect = CreateRect(name, parent);
            rect.anchorMin = anchorMin;
            rect.anchorMax = anchorMax;
            rect.offsetMin = offsetMin;
            rect.offsetMax = offsetMax;
            Text label = rect.gameObject.AddComponent<Text>();
            label.font = UiFont;
            label.fontSize = fontSize;
            label.alignment = alignment;
            label.color = color;
            label.fontStyle = fontStyle;
            label.text = text;
            label.supportRichText = true;
            label.raycastTarget = false;
            label.horizontalOverflow = HorizontalWrapMode.Wrap;
            label.verticalOverflow = VerticalWrapMode.Overflow;
            if (shadow)
            {
                Shadow shadowComponent = rect.gameObject.AddComponent<Shadow>();
                shadowComponent.effectColor = new Color(0f, 0f, 0f, 0.55f);
                shadowComponent.effectDistance = new Vector2(1.4f, -1.8f);
            }

            return label;
        }

        public static Text CreateTextAnchored(Transform parent, string name, string text, int fontSize, TextAnchor alignment,
            Color color, Vector2 anchor, Vector2 pivot, Vector2 position, Vector2 size, FontStyle fontStyle = FontStyle.Normal,
            bool shadow = true)
        {
            RectTransform rect = CreateRect(name, parent);
            rect.anchorMin = anchor;
            rect.anchorMax = anchor;
            rect.pivot = pivot;
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
            Text label = rect.gameObject.AddComponent<Text>();
            label.font = UiFont;
            label.fontSize = fontSize;
            label.alignment = alignment;
            label.color = color;
            label.fontStyle = fontStyle;
            label.text = text;
            label.supportRichText = true;
            label.raycastTarget = false;
            label.horizontalOverflow = HorizontalWrapMode.Wrap;
            label.verticalOverflow = VerticalWrapMode.Overflow;
            if (shadow)
            {
                Shadow shadowComponent = rect.gameObject.AddComponent<Shadow>();
                shadowComponent.effectColor = new Color(0f, 0f, 0f, 0.55f);
                shadowComponent.effectDistance = new Vector2(1.4f, -1.8f);
            }

            return label;
        }

        public static Button CreateButton(Transform parent, string name, Vector2 anchorMin, Vector2 anchorMax,
            Vector2 offsetMin, Vector2 offsetMax, Color baseColor, Color textColor, UnityAction onClick)
        {
            Image image = CreatePanel(parent, name, anchorMin, anchorMax, offsetMin, offsetMax, baseColor);
            Button button = image.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            button.transition = Selectable.Transition.ColorTint;
            ColorBlock colors = button.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color(1.16f, 1.13f, 1.04f, 1f);
            colors.pressedColor = new Color(0.80f, 0.78f, 0.72f, 1f);
            colors.selectedColor = Color.white;
            colors.disabledColor = new Color(0.36f, 0.36f, 0.38f, 0.72f);
            colors.colorMultiplier = 1f;
            colors.fadeDuration = 0.07f;
            button.colors = colors;
            button.navigation = new Navigation { mode = Navigation.Mode.None };
            if (onClick != null)
            {
                button.onClick.AddListener(onClick);
            }

            return button;
        }

        public static Button CreateButtonAnchored(Transform parent, string name, Vector2 anchor, Vector2 pivot,
            Vector2 position, Vector2 size, Color baseColor, Color textColor, UnityAction onClick)
        {
            Button button = CreateButton(parent, name, anchor, anchor, Vector2.zero, Vector2.zero, baseColor, textColor, onClick);
            RectTransform rect = button.GetComponent<RectTransform>();
            rect.pivot = pivot;
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
            return button;
        }

        /// <summary>Adds a text child that stretches inside the button with optional padding.</summary>
        public static Text ButtonLabel(Button button, string name, string text, int fontSize, TextAnchor alignment,
            Color color, Vector4 padding, FontStyle fontStyle = FontStyle.Normal, bool shadow = true)
        {
            RectTransform parent = button.GetComponent<RectTransform>();
            RectTransform rect = CreateRect(name, parent);
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = new Vector2(padding.x, padding.y);
            rect.offsetMax = new Vector2(-padding.z, -padding.w);
            Text label = rect.gameObject.AddComponent<Text>();
            label.font = UiFont;
            label.fontSize = fontSize;
            label.alignment = alignment;
            label.color = color;
            label.fontStyle = fontStyle;
            label.text = text;
            label.supportRichText = true;
            label.raycastTarget = false;
            label.horizontalOverflow = HorizontalWrapMode.Wrap;
            label.verticalOverflow = VerticalWrapMode.Overflow;
            if (shadow)
            {
                Shadow shadowComponent = rect.gameObject.AddComponent<Shadow>();
                shadowComponent.effectColor = new Color(0f, 0f, 0f, 0.5f);
                shadowComponent.effectDistance = new Vector2(1.2f, -1.6f);
            }

            return label;
        }

        public static Color WithAlpha(Color color, float alpha)
        {
            color.a = alpha;
            return color;
        }

        public static Color Lighten(Color color, float amount)
        {
            return new Color(
                Mathf.Clamp01(color.r + amount),
                Mathf.Clamp01(color.g + amount),
                Mathf.Clamp01(color.b + amount),
                color.a);
        }

        public static Color Darken(Color color, float amount)
        {
            return new Color(
                Mathf.Clamp01(color.r - amount),
                Mathf.Clamp01(color.g - amount),
                Mathf.Clamp01(color.b - amount),
                color.a);
        }
    }
}
