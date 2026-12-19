using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UI;

namespace GuduRehab.Core
{
    /// <summary>
    /// 程序化圆角九宫格 + 自定义手绘治愈 UI 贴图加载器（Resources/UI/），
    /// 自动兼容 Texture2D 与 Sprite 导入模式，让 Unity HUD 呈现温暖绘本风质感。
    /// </summary>
    public static class UIStyleHelper
    {
        private static Sprite _cardSprite;
        private static Sprite _pillSprite;
        private static Sprite _circleSprite;
        private static readonly Dictionary<string, Sprite> _resourceSpriteCache = new Dictionary<string, Sprite>();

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

        /// <summary>
        /// 从 Resources/UI/{resourceName} 加载自定义 UI 精灵；
        /// 若尚未在 Editor 中设为 Sprite 模式，会自动读取 Texture2D 并带可选九宫格边距即时封装为 Sprite。
        /// </summary>
        public static Sprite LoadCustomUISprite(string resourceName, int nineSliceBorder = 0)
        {
            if (string.IsNullOrEmpty(resourceName)) return null;
            string cacheKey = $"{resourceName}_{nineSliceBorder}";
            if (_resourceSpriteCache.TryGetValue(cacheKey, out Sprite cached) && cached != null)
            {
                return cached;
            }

            string path = "UI/" + resourceName;
            Sprite sp = Resources.Load<Sprite>(path);
            if (sp != null)
            {
                if (nineSliceBorder > 0 && sp.border.sqrMagnitude < 1f && sp.texture != null)
                {
                    int b = Mathf.Clamp(nineSliceBorder, 4, Mathf.Min(sp.texture.width, sp.texture.height) / 3);
                    sp = Sprite.Create(
                        sp.texture,
                        new Rect(0, 0, sp.texture.width, sp.texture.height),
                        new Vector2(0.5f, 0.5f),
                        100f,
                        0,
                        SpriteMeshType.FullRect,
                        new Vector4(b, b, b, b));
                    sp.name = resourceName + "_9Slice";
                }
                _resourceSpriteCache[cacheKey] = sp;
                return sp;
            }

            Texture2D tex = Resources.Load<Texture2D>(path);
            if (tex == null) return null;

            Vector4 border = Vector4.zero;
            if (nineSliceBorder > 0)
            {
                int b = Mathf.Clamp(nineSliceBorder, 4, Mathf.Min(tex.width, tex.height) / 3);
                border = new Vector4(b, b, b, b);
            }

            sp = Sprite.Create(
                tex,
                new Rect(0, 0, tex.width, tex.height),
                new Vector2(0.5f, 0.5f),
                100f,
                0,
                SpriteMeshType.FullRect,
                border);
            sp.name = resourceName;
            _resourceSpriteCache[cacheKey] = sp;
            return sp;
        }

        public static Sprite GetIllustratedCardSprite()
        {
            return LoadCustomUISprite("ui_panel_farm_card", 54);
        }

        public static Sprite GetIllustratedBannerSprite()
        {
            return LoadCustomUISprite("ui_banner_header", 28);
        }

        public static Sprite GetGlossyPillSprite()
        {
            return LoadCustomUISprite("ui_btn_glossy_pill", 42);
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

        /// <summary>
        /// 应用手绘木纹奶油外框卡片风格（优先使用生成的 9-Slice 手绘底板，缺失时无缝回退圆角卡片）。
        /// </summary>
        public static void ApplyIllustratedCardStyle(Image img, float alpha = 0.97f, bool addShadow = true)
        {
            if (img == null) return;
            Sprite frame = GetIllustratedCardSprite();
            if (frame != null)
            {
                img.sprite = frame;
                img.type = Image.Type.Sliced;
                img.pixelsPerUnitMultiplier = 1.15f;
                img.color = new Color(1f, 1f, 1f, alpha);

                Outline existingOutline = img.GetComponent<Outline>();
                if (existingOutline != null) existingOutline.enabled = false;

                if (addShadow)
                {
                    Shadow shadow = img.GetComponent<Shadow>() ?? img.gameObject.AddComponent<Shadow>();
                    shadow.effectColor = new Color(0.14f, 0.16f, 0.12f, 0.22f);
                    shadow.effectDistance = new Vector2(0f, -6f);
                }
                return;
            }

            ApplyCardStyle(img, new Color(0.99f, 0.98f, 0.95f, alpha), addShadow, new Color(0.79f, 0.85f, 0.80f, 0.72f));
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
                outline.enabled = true;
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

        public static void ApplyHeaderBannerStyle(Image img, Color fallbackColor)
        {
            if (img == null) return;
            Sprite banner = GetIllustratedBannerSprite();
            if (banner != null)
            {
                img.sprite = banner;
                img.type = Image.Type.Sliced;
                img.pixelsPerUnitMultiplier = 1.25f;
                img.color = Color.white;
                return;
            }
            ApplyCardStyle(img, fallbackColor, false);
        }

        public static void ApplyPillStyle(Image img, Color color, bool addShadow = false)
        {
            if (img == null) return;
            Sprite glossy = GetGlossyPillSprite();
            if (glossy != null)
            {
                img.sprite = glossy;
                img.type = Image.Type.Sliced;
                img.pixelsPerUnitMultiplier = 1.55f;
                img.color = color;
            }
            else
            {
                img.sprite = GetRoundedPillSprite();
                img.type = Image.Type.Sliced;
                img.pixelsPerUnitMultiplier = 1.6f;
                img.color = color;
            }

            if (addShadow)
            {
                Shadow shadow = img.GetComponent<Shadow>() ?? img.gameObject.AddComponent<Shadow>();
                shadow.effectColor = new Color(0.06f, 0.12f, 0.10f, 0.22f);
                shadow.effectDistance = new Vector2(0f, -3f);
            }
        }
    }

    /// <summary>
    /// URP 专用程序化特效纹理、网格与防粉红材质工厂：
    /// 供蝴蝶尾迹/仙尘、阿狸指引光柱/波纹/箭头、可交互物体发光呼吸光环与微光粒子复用。
    /// </summary>
    public static class FarmVfxHelper
    {
        private static Texture2D _softStarTex;
        private static Texture2D _softOrbTex;
        private static Texture2D _glowRingTex;
        private static Texture2D _beamGradientTex;
        private static Mesh _openBeamMesh;
        private static Mesh _downArrowMesh;

        public static Texture2D GetSoftStarTexture()
        {
            if (_softStarTex != null) return _softStarTex;
            const int size = 64;
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Clamp;
            tex.filterMode = FilterMode.Bilinear;
            Color32[] pixels = new Color32[size * size];

            float half = (size - 1) * 0.5f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float nx = (x - half) / half;
                    float ny = (y - half) / half;
                    float r = Mathf.Sqrt(nx * nx + ny * ny);
                    float ax = Mathf.Abs(nx);
                    float ay = Mathf.Abs(ny);

                    // 柔光核心 + 锐利梦幻四角星芒
                    float core = Mathf.Exp(-r * r * 6.5f);
                    float hRay = Mathf.Exp(-ay * ay * 95f) * Mathf.Clamp01(1f - ax * 1.05f);
                    float vRay = Mathf.Exp(-ax * ax * 95f) * Mathf.Clamp01(1f - ay * 1.05f);
                    float diag = Mathf.Exp(-Mathf.Abs(ax - ay) * 14f) * Mathf.Clamp01(1f - r * 1.45f) * 0.35f;
                    float edgeFade = Mathf.Clamp01((1f - r) * 4f);
                    float a = Mathf.Clamp01((core * 0.95f + (hRay + vRay) * 0.85f + diag) * edgeFade);
                    pixels[y * size + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(a * 255f));
                }
            }

            tex.SetPixels32(pixels);
            tex.Apply();
            tex.name = "VfxSoftStarTex";
            _softStarTex = tex;
            return _softStarTex;
        }

        public static Texture2D GetSoftOrbTexture()
        {
            if (_softOrbTex != null) return _softOrbTex;
            const int size = 64;
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Clamp;
            tex.filterMode = FilterMode.Bilinear;
            Color32[] pixels = new Color32[size * size];

            float half = (size - 1) * 0.5f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float nx = (x - half) / half;
                    float ny = (y - half) / half;
                    float r = Mathf.Sqrt(nx * nx + ny * ny);
                    float a = Mathf.Clamp01(1f - r);
                    a = a * a * (0.4f + 0.6f * a);
                    pixels[y * size + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(a * 255f));
                }
            }

            tex.SetPixels32(pixels);
            tex.Apply();
            tex.name = "VfxSoftOrbTex";
            _softOrbTex = tex;
            return _softOrbTex;
        }

        public static Texture2D GetGlowRingTexture()
        {
            if (_glowRingTex != null) return _glowRingTex;
            const int size = 128;
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Clamp;
            tex.filterMode = FilterMode.Bilinear;
            Color32[] pixels = new Color32[size * size];

            float half = (size - 1) * 0.5f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float nx = (x - half) / half;
                    float ny = (y - half) / half;
                    float r = Mathf.Sqrt(nx * nx + ny * ny);
                    float angle = Mathf.Atan2(ny, nx);

                    // 主光环（0.76 半径）+ 内辅助柔环（0.52 半径）+ 细腻星点节奏
                    float outerDist = Mathf.Abs(r - 0.76f);
                    float outerRing = Mathf.Exp(-outerDist * outerDist * 135f);
                    float outerHalo = Mathf.Exp(-outerDist * outerDist * 26f) * 0.42f;

                    float innerDist = Mathf.Abs(r - 0.52f);
                    float innerRing = Mathf.Exp(-innerDist * innerDist * 220f) * 0.45f;
                    float petalWave = 0.85f + 0.15f * Mathf.Cos(angle * 8f);

                    float centerFill = Mathf.Clamp01(1f - r * 1.15f) * 0.14f;
                    float clip = Mathf.Clamp01((0.99f - r) * 14f);
                    float a = Mathf.Clamp01((outerRing + outerHalo + innerRing + centerFill) * petalWave * clip);
                    pixels[y * size + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(a * 255f));
                }
            }

            tex.SetPixels32(pixels);
            tex.Apply();
            tex.name = "VfxGlowRingTex";
            _glowRingTex = tex;
            return _glowRingTex;
        }

        public static Texture2D GetVerticalBeamTexture()
        {
            if (_beamGradientTex != null) return _beamGradientTex;
            const int width = 64;
            const int height = 128;
            Texture2D tex = new Texture2D(width, height, TextureFormat.RGBA32, false);
            tex.wrapModeU = TextureWrapMode.Repeat;
            tex.wrapModeV = TextureWrapMode.Clamp;
            tex.filterMode = FilterMode.Bilinear;
            Color32[] pixels = new Color32[width * height];

            for (int y = 0; y < height; y++)
            {
                float v = (float)y / (height - 1); // 0=地面, 1=顶部
                float bottomSoft = Mathf.SmoothStep(0f, 0.08f, v);
                float topFade = Mathf.Pow(1f - v, 1.55f);
                float verticalAlpha = bottomSoft * topFade;

                for (int x = 0; x < width; x++)
                {
                    float u = (float)x / width;
                    // 轻微垂向光丝纹理，旋转时会有柔美流光感
                    float streak = 0.72f + 0.28f * Mathf.Sin(u * Mathf.PI * 2f * 6f);
                    float a = Mathf.Clamp01(verticalAlpha * streak);
                    pixels[y * width + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(a * 255f));
                }
            }

            tex.SetPixels32(pixels);
            tex.Apply();
            tex.name = "VfxVerticalBeamTex";
            _beamGradientTex = tex;
            return _beamGradientTex;
        }

        /// <summary>
        /// 生成无上下底盖的微张开光柱筒网格（高度 1m、底半径 0.5m、顶半径 0.72m），通过 transform.localScale 缩放。
        /// </summary>
        public static Mesh GetOpenBeamCylinderMesh()
        {
            if (_openBeamMesh != null) return _openBeamMesh;

            const int segs = 24;
            Vector3[] verts = new Vector3[(segs + 1) * 2];
            Vector2[] uvs = new Vector2[(segs + 1) * 2];
            int[] tris = new int[segs * 6];

            for (int i = 0; i <= segs; i++)
            {
                float t = (float)i / segs;
                float ang = t * Mathf.PI * 2f;
                float c = Mathf.Cos(ang);
                float s = Mathf.Sin(ang);

                verts[i * 2] = new Vector3(c * 0.5f, 0f, s * 0.5f);
                verts[i * 2 + 1] = new Vector3(c * 0.72f, 1f, s * 0.72f);
                uvs[i * 2] = new Vector2(t, 0f);
                uvs[i * 2 + 1] = new Vector2(t, 1f);

                if (i < segs)
                {
                    int b = i * 2;
                    int ti = i * 6;
                    tris[ti] = b;
                    tris[ti + 1] = b + 1;
                    tris[ti + 2] = b + 2;
                    tris[ti + 3] = b + 2;
                    tris[ti + 4] = b + 1;
                    tris[ti + 5] = b + 3;
                }
            }

            Mesh mesh = new Mesh { name = "VfxOpenBeamCylinder" };
            mesh.vertices = verts;
            mesh.uv = uvs;
            mesh.triangles = tris;
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            _openBeamMesh = mesh;
            return _openBeamMesh;
        }

        /// <summary>
        /// 生成朝下指的立体四面锥箭头网格（尖端在 y=0，顶面在 y=1），供指引信标醒目悬浮指向目标。
        /// </summary>
        public static Mesh GetDownwardArrowHeadMesh()
        {
            if (_downArrowMesh != null) return _downArrowMesh;

            Vector3 tip = new Vector3(0f, 0f, 0f);
            Vector3 topCenter = new Vector3(0f, 0.82f, 0f);
            const int sides = 6;
            List<Vector3> verts = new List<Vector3>();
            List<int> tris = new List<int>();

            Vector3[] rim = new Vector3[sides];
            for (int i = 0; i < sides; i++)
            {
                float a = (Mathf.PI * 2f * i) / sides;
                rim[i] = new Vector3(Mathf.Cos(a) * 0.48f, 0.82f, Mathf.Sin(a) * 0.48f);
            }

            for (int i = 0; i < sides; i++)
            {
                int next = (i + 1) % sides;
                int baseIdx = verts.Count;
                verts.Add(tip);
                verts.Add(rim[next]);
                verts.Add(rim[i]);
                tris.Add(baseIdx);
                tris.Add(baseIdx + 1);
                tris.Add(baseIdx + 2);

                int capIdx = verts.Count;
                verts.Add(topCenter);
                verts.Add(rim[i]);
                verts.Add(rim[next]);
                tris.Add(capIdx);
                tris.Add(capIdx + 1);
                tris.Add(capIdx + 2);
            }

            Mesh mesh = new Mesh { name = "VfxDownwardArrowHead" };
            mesh.SetVertices(verts);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            _downArrowMesh = mesh;
            return _downArrowMesh;
        }

        /// <summary>
        /// 创建 URP 安全的透明/叠加特效材质（供 ParticleSystem、TrailRenderer、光环、光柱使用，杜绝粉红材质）。
        /// </summary>
        public static Material CreateUrpVfxMaterial(Texture2D tex, Color baseColor, bool additive)
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Particles/Unlit")
                            ?? Shader.Find("Universal Render Pipeline/Unlit")
                            ?? Shader.Find("Sprites/Default");
            Material mat = new Material(shader);
            mat.name = additive ? "VfxUrpAdditiveMat" : "VfxUrpAlphaMat";

            if (tex != null)
            {
                mat.mainTexture = tex;
                if (mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", tex);
            }

            mat.color = baseColor;
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", baseColor);
            if (mat.HasProperty("_Surface")) mat.SetFloat("_Surface", 1f);
            if (mat.HasProperty("_ZWrite")) mat.SetFloat("_ZWrite", 0f);
            if (mat.HasProperty("_Cull")) mat.SetFloat("_Cull", 0f);

            if (additive)
            {
                if (mat.HasProperty("_Blend")) mat.SetFloat("_Blend", 2f);
                if (mat.HasProperty("_SrcBlend")) mat.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
                if (mat.HasProperty("_DstBlend")) mat.SetFloat("_DstBlend", (float)BlendMode.One);
                if (mat.HasProperty("_SrcBlendAlpha")) mat.SetFloat("_SrcBlendAlpha", (float)BlendMode.One);
                if (mat.HasProperty("_DstBlendAlpha")) mat.SetFloat("_DstBlendAlpha", (float)BlendMode.One);
            }
            else
            {
                if (mat.HasProperty("_Blend")) mat.SetFloat("_Blend", 0f);
                if (mat.HasProperty("_SrcBlend")) mat.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
                if (mat.HasProperty("_DstBlend")) mat.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
                if (mat.HasProperty("_SrcBlendAlpha")) mat.SetFloat("_SrcBlendAlpha", (float)BlendMode.One);
                if (mat.HasProperty("_DstBlendAlpha")) mat.SetFloat("_DstBlendAlpha", (float)BlendMode.OneMinusSrcAlpha);
            }

            mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            mat.SetOverrideTag("RenderType", "Transparent");
            mat.renderQueue = (int)RenderQueue.Transparent;
            return mat;
        }

        public static Material CreateUrpEmissiveMaterial(Color baseColor, Color hdrEmission)
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Lit")
                            ?? Shader.Find("Universal Render Pipeline/Simple Lit")
                            ?? Shader.Find("Standard");
            Material mat = new Material(shader);
            mat.color = baseColor;
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", baseColor);
            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", 0.45f);
            if (mat.HasProperty("_EmissionColor"))
            {
                mat.EnableKeyword("_EMISSION");
                mat.SetColor("_EmissionColor", hdrEmission);
            }
            return mat;
        }
    }
}
