using UnityEngine;
using UnityEngine.UI;

namespace GuduRehab.Core
{
    /// <summary>
    /// 程序化生成抗锯齿圆角九宫格 Sprite 与圆角视觉装饰，让 Unity UI 摆脱直角矩形质感。
    /// </summary>
    public static class UIStyleHelper
    {
        private static Sprite _cardSprite;
        private static Sprite _pillSprite;
        private static Sprite _circleSprite;

        public static Sprite GetRoundedCardSprite()
        {
            if (_cardSprite == null)
            {
                _cardSprite = CreateRoundedRectSprite(96, 96, 22, "RoundedCardSprite");
            }
            return _cardSprite;
        }

        public static Sprite GetRoundedPillSprite()
        {
            if (_pillSprite == null)
            {
                _pillSprite = CreateRoundedRectSprite(96, 96, 44, "RoundedPillSprite");
            }
            return _pillSprite;
        }

        public static Sprite GetCircleSprite()
        {
            if (_circleSprite == null)
            {
                _circleSprite = CreateRoundedRectSprite(96, 96, 47, "CircleBadgeSprite");
            }
            return _circleSprite;
        }

        public static Texture2D CreateRoundedRectTexture(int width, int height, int radius)
        {
            Texture2D tex = new Texture2D(width, height, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Clamp;
            tex.filterMode = FilterMode.Bilinear;

            Color32[] pixels = new Color32[width * height];
            float r = Mathf.Clamp(radius, 1f, Mathf.Min(width, height) * 0.5f - 1f);

            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    float dx = Mathf.Max(0f, Mathf.Max(r - (x + 0.5f), (x + 0.5f) - (width - r)));
                    float dy = Mathf.Max(0f, Mathf.Max(r - (y + 0.5f), (y + 0.5f) - (height - r)));
                    float dist = Mathf.Sqrt(dx * dx + dy * dy);
                    float alpha = Mathf.Clamp01(r - dist + 0.6f);
                    pixels[y * width + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(alpha * 255f));
                }
            }

            tex.SetPixels32(pixels);
            tex.Apply();
            return tex;
        }

        private static Sprite CreateRoundedRectSprite(int width, int height, int radius, string spriteName)
        {
            Texture2D tex = CreateRoundedRectTexture(width, height, radius);
            int b = Mathf.Clamp(radius + 2, 4, Mathf.Min(width, height) / 2 - 2);
            Sprite sprite = Sprite.Create(
                tex,
                new Rect(0, 0, width, height),
                new Vector2(0.5f, 0.5f),
                100f,
                0,
                SpriteMeshType.FullRect,
                new Vector4(b, b, b, b));
            sprite.name = spriteName;
            return sprite;
        }

        public static void ApplyCardStyle(Image img, Color color, bool addShadow = true, Color? outlineColor = null)
        {
            if (img == null) return;
            img.sprite = GetRoundedCardSprite();
            img.type = Image.Type.Sliced;
            img.pixelsPerUnitMultiplier = 1.2f;
            img.color = color;

            if (outlineColor.HasValue)
            {
                Outline outline = img.GetComponent<Outline>() ?? img.gameObject.AddComponent<Outline>();
                outline.effectColor = outlineColor.Value;
                outline.effectDistance = new Vector2(1.5f, -1.5f);
            }

            if (addShadow)
            {
                Shadow shadow = img.GetComponent<Shadow>() ?? img.gameObject.AddComponent<Shadow>();
                shadow.effectColor = new Color(0.08f, 0.14f, 0.11f, 0.16f);
                shadow.effectDistance = new Vector2(0f, -5f);
            }
        }

        public static void ApplyPillStyle(Image img, Color color, bool addShadow = false)
        {
            if (img == null) return;
            img.sprite = GetRoundedPillSprite();
            img.type = Image.Type.Sliced;
            img.pixelsPerUnitMultiplier = 1.6f;
            img.color = color;

            if (addShadow)
            {
                Shadow shadow = img.GetComponent<Shadow>() ?? img.gameObject.AddComponent<Shadow>();
                shadow.effectColor = new Color(0.06f, 0.12f, 0.10f, 0.18f);
                shadow.effectDistance = new Vector2(0f, -3f);
            }
        }
    }
}
