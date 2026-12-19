using UnityEngine;
using UnityEngine.UI;

namespace GuduRehab.Core
{
    /// <summary>
    /// Unity 6 中文动态字体辅助器：自动加载 Windows 系统中文字体，避免中文显示为方块。
    /// </summary>
    public static class ChineseFontHelper
    {
        private static Font _cachedFont;

        public static Font GetChineseFont(int size = 28)
        {
            if (_cachedFont != null)
            {
                return _cachedFont;
            }

            string[] candidates =
            {
                "Microsoft YaHei UI",
                "Microsoft YaHei",
                "SimHei",
                "DengXian",
                "PingFang SC",
                "Noto Sans CJK SC",
                "SimSun",
                "Arial"
            };

            try
            {
                _cachedFont = Font.CreateDynamicFontFromOSFont(candidates, size);
            }
            catch
            {
                _cachedFont = null;
            }

            if (_cachedFont == null)
            {
                _cachedFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            }

            return _cachedFont;
        }

        public static void ApplyToHierarchy(Transform root)
        {
            if (root == null) return;
            Font font = GetChineseFont();
            if (font == null) return;

            Text[] texts = root.GetComponentsInChildren<Text>(true);
            for (int i = 0; i < texts.Length; i++)
            {
                if (texts[i] != null)
                {
                    texts[i].font = font;
                }
            }
        }
    }
}
