using System.Collections;
using System.Collections.Generic;
using GuduRehab.AI;
using GuduRehab.Core;
using GuduRehab.Player;
using UnityEngine;
using UnityEngine.Rendering;

namespace GuduRehab.Farm
{
    public enum FarmPropMode
    {
        Default = 0,
        WateringCan = 1,
        FlowerPatch = 2,
        Windmill = 3,
        SeedBag = 4,
        SortableProduce = 5,
        SortingBasket = 6,
        ScenicCurio = 7
    }

    public enum ProduceColorCategory
    {
        Red = 0,
        YellowOrange = 1
    }

    public enum ScenicCurioKind
    {
        RedMushroom = 0,
        CeramicJar = 1,
        WoodenSignpost = 2
    }

    /// <summary>
    /// 农场可交互物体基类：
    /// - 苹果、果篮继承此类；
    /// - 直接支持「种子袋拾取与撒种」「唯一水壶拾取与浇水」「木栅栏 36 朵繁花花田（播种→浇水盛开）」「分体大风车风叶加速」。
    /// </summary>
    public class FarmInteractable : MonoBehaviour
    {
        public string defaultPrompt = "按 E 交互";
        public float customRange = 2.8f;
        public float highlightScaleMultiplier = 1.14f;

        [Header("Interactive Prop Mode")]
        public FarmPropMode propMode = FarmPropMode.Default;
        public string bonusToastMessage = "";
        public AudioSource bonusSfxSource;

        [Header("Flower Patch Settings (Stage 0=空土, 1=已播种小芽, 2=浇水盛开)")]
        public List<Transform> patchFlowers = new List<Transform>();
        public List<Vector3> flowerFullScales = new List<Vector3>();
        public List<Transform> patchSprouts = new List<Transform>();
        public int maxGrowthStage = 2;

        [Header("Windmill Blade Settings")]
        public Transform windmillBladePivot;

        [Header("Produce Sorting Settings (Color / Category Executive Training)")]
        public ProduceColorCategory produceCategory = ProduceColorCategory.Red;
        public string produceDisplayName = "红苹果";
        public string basketDisplayName = "红色果蔬篮";
        public List<Transform> basketSlotAnchors = new List<Transform>();

        [Header("Scenic Curio Settings (Q-Bounce + Ali Mini Science Fact)")]
        public ScenicCurioKind curioKind = ScenicCurioKind.RedMushroom;
        public string curioDisplayName = "小红蘑菇";

        public bool IsPickedUp { get; private set; }
        public bool IsSorted { get; private set; }
        public int CurrentGrowthStage { get; private set; } // 0=空沃土, 1=已播种出嫩芽, 2=浇水后全部盛开
        public bool IsSeeded => propMode == FarmPropMode.FlowerPatch && CurrentGrowthStage >= 1;
        public bool IsFullyBloomed => propMode == FarmPropMode.FlowerPatch && CurrentGrowthStage >= 2;

        private Transform _initialParent;
        private Vector3 _initialLocalPos;
        private Quaternion _initialLocalRot;
        private Vector3 _baseScale;

        private bool _highlighted;
        private bool _hintEffectActive;
        private float _cooldownUntil;
        private bool _isPouring;
        private bool _isSowing;
        private bool _isBoostingWindmill;
        private bool _isQBouncing;
        private int _sortedPlacedCount;

        private readonly Quaternion _heldCanBaseLocalRot = Quaternion.Euler(0f, 18f, 0f);
        private readonly Quaternion _heldSeedBaseLocalRot = Quaternion.Euler(0f, -15f, 0f);
        private readonly Quaternion _heldProduceBaseLocalRot = Quaternion.Euler(0f, 12f, 0f);

        private readonly List<Vector3> _flowerBaseScales = new List<Vector3>();
        private readonly List<Quaternion> _flowerBaseRots = new List<Quaternion>();
        private readonly List<float> _flowerPopTimers = new List<float>();
        private readonly List<float> _flowerStartDelays = new List<float>();
        private readonly List<int> _flowerVisualStages = new List<int>();
        private readonly List<Vector3> _sproutBaseScales = new List<Vector3>();

        private AudioClip _pickupChime;
        private AudioClip _sowChime;
        private AudioClip _waterChime;
        private AudioClip _bloomChime;
        private AudioClip _windChime;
        private AudioClip _curioPopClip;
        private AudioClip _ceramicKnockClip;
        private AudioClip _woodSignClip;
        private AudioClip _gentleNudgeClip;
        private static Material _sharedDropletMat;
        private static Material _sharedSeedMat;
        private static Material _sharedSparkleMat;
        private static Material _sharedCueSparkleMat;

        private float _breathPhase;
        private readonly List<Material> _glowMaterials = new List<Material>();
        private readonly List<Color> _glowBaseEmissions = new List<Color>();
        private GameObject _discoveryCueRoot;
        private Transform _discoveryRing;
        private Material _discoveryRingMat;
        private ParticleSystem _discoverySparkles;
        private bool _discoveryUseBillboardGlint;
        private bool _discoveryInitialized;

        protected virtual bool SuppressScaleReset => false;

        public virtual bool CanInteract
        {
            get
            {
                if (propMode == FarmPropMode.WateringCan || propMode == FarmPropMode.SeedBag)
                {
                    return !IsPickedUp && Time.time >= _cooldownUntil;
                }
                if (propMode == FarmPropMode.FlowerPatch)
                {
                    return CurrentGrowthStage < 2 && Time.time >= _cooldownUntil;
                }
                if (propMode == FarmPropMode.Windmill)
                {
                    return !_isBoostingWindmill && Time.time >= _cooldownUntil;
                }
                if (propMode == FarmPropMode.SortableProduce)
                {
                    FarmTaskManager mgr = FarmTaskManager.Instance;
                    if (mgr != null && mgr.HasSortingProduce) return false;
                    return !IsPickedUp && !IsSorted && Time.time >= _cooldownUntil;
                }
                if (propMode == FarmPropMode.SortingBasket)
                {
                    FarmTaskManager mgr = FarmTaskManager.Instance;
                    if (mgr != null && mgr.TaskSortProduceDone) return false;
                    return Time.time >= _cooldownUntil;
                }
                if (propMode == FarmPropMode.ScenicCurio)
                {
                    return Time.time >= _cooldownUntil;
                }
                return string.IsNullOrEmpty(bonusToastMessage) || Time.time >= _cooldownUntil;
            }
        }

        /// <summary>
        /// 动态交互优先级：空手靠近分类台时优先锁定果蔬，抱着果蔬时优先锁定色标篮，彻底避免篮子抢夺水果焦点。
        /// </summary>
        public virtual int GetInteractionPriority()
        {
            FarmTaskManager mgr = FarmTaskManager.Instance;
            if (propMode == FarmPropMode.SortableProduce)
            {
                return (mgr != null && mgr.HasSortingProduce) ? -10 : 20;
            }
            if (propMode == FarmPropMode.SortingBasket)
            {
                return (mgr != null && mgr.HasSortingProduce) ? 20 : -5;
            }
            return 0;
        }

        public float CustomRange => customRange;

        protected virtual void Awake()
        {
            _initialParent = transform.parent;
            _initialLocalPos = transform.localPosition;
            _initialLocalRot = transform.localRotation;
            _baseScale = transform.localScale;

            if (propMode != FarmPropMode.Default || !string.IsNullOrEmpty(bonusToastMessage))
            {
                _pickupChime = WavUtility.CreateChimeClip(523.25f, 783.99f, 0.20f);
                _sowChime = WavUtility.CreateChimeClip(493.88f, 739.99f, 0.24f);
                _waterChime = WavUtility.CreateChimeClip(440f, 720f, 0.24f);
                _bloomChime = WavUtility.CreateChimeClip(587.33f, 1046.5f, 0.36f);
                _windChime = WavUtility.CreateChimeClip(659.25f, 987.77f, 0.28f);
                _curioPopClip = WavUtility.CreateCurioPopClip();
                _ceramicKnockClip = WavUtility.CreateCeramicKnockClip();
                _woodSignClip = WavUtility.CreateWoodSignClip();
                _gentleNudgeClip = WavUtility.CreateGentleNudgeClip();
            }

            if (propMode == FarmPropMode.FlowerPatch)
            {
                InitFlowerPatch();
            }
            else if (propMode == FarmPropMode.Windmill && windmillBladePivot == null)
            {
                windmillBladePivot = transform.Find("WindmillBladePivot");
            }

            _breathPhase = (transform.position.x * 0.73f + transform.position.z * 0.59f) % (Mathf.PI * 2f);
        }

        protected virtual void Start()
        {
            InitDiscoveryVisuals();
        }

        private void InitFlowerPatch()
        {
            _flowerBaseScales.Clear();
            _flowerBaseRots.Clear();
            _flowerPopTimers.Clear();
            _flowerStartDelays.Clear();
            _flowerVisualStages.Clear();
            _sproutBaseScales.Clear();

            for (int i = 0; i < patchFlowers.Count; i++)
            {
                Transform f = patchFlowers[i];
                Vector3 fullScale = (i < flowerFullScales.Count && flowerFullScales[i].sqrMagnitude > 0.0001f)
                    ? flowerFullScales[i]
                    : (f != null && f.localScale.sqrMagnitude > 0.0001f ? f.localScale : Vector3.one);

                _flowerBaseScales.Add(fullScale);
                if (f != null)
                {
                    _flowerBaseRots.Add(f.localRotation);
                    f.localScale = Vector3.zero;
                    f.gameObject.SetActive(false);
                }
                else
                {
                    _flowerBaseRots.Add(Quaternion.identity);
                }
                _flowerPopTimers.Add(0f);
                _flowerStartDelays.Add(0f);
                _flowerVisualStages.Add(0);
            }

            for (int i = 0; i < patchSprouts.Count; i++)
            {
                Transform s = patchSprouts[i];
                if (s != null)
                {
                    Vector3 baseS = s.localScale.sqrMagnitude > 0.0001f ? s.localScale : Vector3.one;
                    _sproutBaseScales.Add(baseS);
                    s.localScale = Vector3.zero;
                    s.gameObject.SetActive(false);
                }
                else
                {
                    _sproutBaseScales.Add(Vector3.one);
                }
            }

            CurrentGrowthStage = 0;
        }

        protected virtual void Update()
        {
            if (!_discoveryInitialized)
            {
                InitDiscoveryVisuals();
            }

            if (propMode == FarmPropMode.FlowerPatch)
            {
                UpdateFlowerPatchVisuals();
                UpdateDiscoveryBreathingAndCue();
                return;
            }

            if ((propMode == FarmPropMode.WateringCan || propMode == FarmPropMode.SeedBag || propMode == FarmPropMode.SortableProduce) && (IsPickedUp || IsSorted))
            {
                SetDiscoveryCueVisible(false);
                SetEmissionGlowIntensity(0f, Color.black);
                return;
            }

            if (propMode == FarmPropMode.Windmill)
            {
                // 分体大风车保持塔身稳固不缩放整体，用明显的发光呼吸 + 地面光环 + 微风星光提示玩家
                UpdateDiscoveryBreathingAndCue();
                return;
            }

            if (_isQBouncing)
            {
                UpdateDiscoveryBreathingAndCue();
                return;
            }

            bool isApple = this is AppleItem;
            bool activeDiscoverable = CanInteract;
            bool showStrongBreath = activeDiscoverable && (_hintEffectActive || _highlighted);

            if (showStrongBreath)
            {
                float speed = _highlighted ? 5.6f : 3.4f;
                float wave = 0.5f + 0.5f * Mathf.Sin(Time.time * speed + _breathPhase);
                float smoothWave = wave * wave * (3f - 2f * wave);

                float minScale;
                float maxScale;
                if (isApple)
                {
                    minScale = _highlighted ? 1.12f : 1.00f;
                    maxScale = _highlighted ? 1.36f : 1.26f;
                }
                else
                {
                    float focusedMax = Mathf.Max(highlightScaleMultiplier, 1.24f);
                    minScale = _highlighted ? 1.08f : 1.00f;
                    maxScale = _highlighted ? focusedMax : 1.19f;
                }

                float pulse = Mathf.Lerp(minScale, maxScale, smoothWave);
                transform.localScale = Vector3.Lerp(transform.localScale, _baseScale * pulse, Time.deltaTime * 11f);
            }
            else if (!SuppressScaleReset)
            {
                transform.localScale = Vector3.Lerp(transform.localScale, _baseScale, Time.deltaTime * 10f);
            }

            UpdateDiscoveryBreathingAndCue();
        }

        private void InitDiscoveryVisuals()
        {
            if (_discoveryInitialized) return;
            _discoveryInitialized = true;

            bool isApple = this is AppleItem;
            _discoveryUseBillboardGlint = isApple;

            // 1. 收集自身可发光呼吸的材质实例（跳过花田的隐藏花朵与嫩芽）
            _glowMaterials.Clear();
            _glowBaseEmissions.Clear();
            if (propMode != FarmPropMode.FlowerPatch)
            {
                HashSet<Transform> excludedRoots = new HashSet<Transform>();
                Renderer[] renderers = GetComponentsInChildren<Renderer>(false);
                for (int i = 0; i < renderers.Length; i++)
                {
                    Renderer r = renderers[i];
                    if (r == null) continue;
                    if (r is ParticleSystemRenderer || r is TrailRenderer) continue;
                    if (_discoveryCueRoot != null && r.transform.IsChildOf(_discoveryCueRoot.transform)) continue;
                    if (excludedRoots.Contains(r.transform)) continue;

                    Material[] mats = r.materials; // 仅对少量可交互物体实例化材质以独立驱动自发光
                    for (int m = 0; m < mats.Length; m++)
                    {
                        Material mat = mats[m];
                        if (mat == null || !mat.HasProperty("_EmissionColor")) continue;
                        mat.EnableKeyword("_EMISSION");
                        Color baseEm = mat.GetColor("_EmissionColor");
                        _glowMaterials.Add(mat);
                        _glowBaseEmissions.Add(baseEm);
                    }
                }
            }

            // 2. 创建地面呼吸光环（苹果改为高空树冠柔和星芒光晕）+ 轻盈升空星尘粒子
            if (_sharedCueSparkleMat == null)
            {
                _sharedCueSparkleMat = FarmVfxHelper.CreateUrpVfxMaterial(
                    FarmVfxHelper.GetSoftStarTexture(),
                    new Color(1.65f, 1.55f, 0.85f, 1f),
                    true);
            }

            _discoveryCueRoot = new GameObject("InteractableDiscoveryCue");
            _discoveryCueRoot.transform.SetParent(transform, false);

            // 抵消父物体缩放影响，保持光环与粒子尺度精准稳定
            Vector3 invScale = new Vector3(
                Mathf.Abs(_baseScale.x) > 0.001f ? 1f / _baseScale.x : 1f,
                Mathf.Abs(_baseScale.y) > 0.001f ? 1f / _baseScale.y : 1f,
                Mathf.Abs(_baseScale.z) > 0.001f ? 1f / _baseScale.z : 1f);
            _discoveryCueRoot.transform.localScale = invScale;

            Vector3 cueOffset = Vector3.zero;
            if (propMode == FarmPropMode.FlowerPatch)
            {
                cueOffset = new Vector3(-1.35f, 0.09f, 0f);
            }
            else if (propMode == FarmPropMode.Windmill)
            {
                cueOffset = new Vector3(0f, 0.07f, 0f);
            }
            else if (isApple)
            {
                cueOffset = new Vector3(0f, 0.24f, 0f);
            }
            else
            {
                cueOffset = new Vector3(0f, 0.06f, 0f);
            }
            _discoveryCueRoot.transform.localPosition = Vector3.Scale(cueOffset, invScale);

            GameObject ringObj = GameObject.CreatePrimitive(PrimitiveType.Quad);
            ringObj.name = isApple ? "AppleShimmerGlint" : "GroundBreathRing";
            ringObj.transform.SetParent(_discoveryCueRoot.transform, false);
            ringObj.transform.localPosition = Vector3.zero;
            ringObj.transform.localRotation = isApple ? Quaternion.identity : Quaternion.Euler(90f, 0f, 0f);

            Texture2D ringTex = isApple ? FarmVfxHelper.GetSoftStarTexture() : FarmVfxHelper.GetGlowRingTexture();
            _discoveryRingMat = FarmVfxHelper.CreateUrpVfxMaterial(ringTex, GetDiscoveryAccentColor(), true);

            MeshRenderer ringMr = ringObj.GetComponent<MeshRenderer>();
            ringMr.sharedMaterial = _discoveryRingMat;
            ringMr.shadowCastingMode = ShadowCastingMode.Off;
            ringMr.receiveShadows = false;
            Collider ringCol = ringObj.GetComponent<Collider>();
            if (ringCol != null) Destroy(ringCol);
            _discoveryRing = ringObj.transform;

            GameObject sparkObj = new GameObject("DiscoverySparkles");
            sparkObj.transform.SetParent(_discoveryCueRoot.transform, false);
            sparkObj.transform.localPosition = isApple ? Vector3.zero : new Vector3(0f, 0.14f, 0f);

            _discoverySparkles = sparkObj.AddComponent<ParticleSystem>();
            _discoverySparkles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = _discoverySparkles.main;
            main.loop = true;
            main.playOnAwake = false;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.95f, 1.55f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.12f, 0.35f);
            main.startSize = isApple
                ? new ParticleSystem.MinMaxCurve(0.16f, 0.28f)
                : new ParticleSystem.MinMaxCurve(0.18f, 0.34f);
            main.gravityModifier = -0.14f;
            main.maxParticles = 32;

            var em = _discoverySparkles.emission;
            em.enabled = true;
            em.rateOverTime = isApple ? 3.5f : 5.5f;

            var sh = _discoverySparkles.shape;
            sh.enabled = true;
            if (isApple)
            {
                sh.shapeType = ParticleSystemShapeType.Sphere;
                sh.radius = 0.32f;
            }
            else
            {
                sh.shapeType = ParticleSystemShapeType.Circle;
                sh.radius = propMode == FarmPropMode.FlowerPatch ? 1.35f : (propMode == FarmPropMode.Windmill ? 1.45f : 0.62f);
                sh.rotation = new Vector3(-90f, 0f, 0f);
            }

            var colLife = _discoverySparkles.colorOverLifetime;
            colLife.enabled = true;
            Gradient g = new Gradient();
            g.SetKeys(
                new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(0.95f, 0.25f), new GradientAlphaKey(0f, 1f) });
            colLife.color = new ParticleSystem.MinMaxGradient(g);

            var sizeLife = _discoverySparkles.sizeOverLifetime;
            sizeLife.enabled = true;
            sizeLife.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(
                new Keyframe(0f, 0.25f),
                new Keyframe(0.3f, 1f),
                new Keyframe(1f, 0f)));

            ParticleSystemRenderer psr = sparkObj.GetComponent<ParticleSystemRenderer>();
            if (psr != null)
            {
                psr.renderMode = ParticleSystemRenderMode.Billboard;
                psr.sharedMaterial = _sharedCueSparkleMat;
                psr.shadowCastingMode = ShadowCastingMode.Off;
                psr.receiveShadows = false;
            }
        }

        private Color GetDiscoveryAccentColor()
        {
            if (this is AppleItem) return new Color(1.00f, 0.56f, 0.30f, 1f);
            if (propMode == FarmPropMode.WateringCan) return new Color(0.45f, 0.88f, 1.00f, 1f);
            if (propMode == FarmPropMode.SeedBag) return new Color(1.00f, 0.84f, 0.30f, 1f);
            if (propMode == FarmPropMode.FlowerPatch)
            {
                return CurrentGrowthStage <= 0
                    ? new Color(1.00f, 0.84f, 0.30f, 1f)  // 等待撒种：暖金
                    : new Color(0.42f, 0.92f, 0.96f, 1f); // 等待浇水：清亮水蓝
            }
            if (propMode == FarmPropMode.Windmill) return new Color(0.68f, 0.96f, 0.58f, 1f);
            if (propMode == FarmPropMode.SortableProduce || propMode == FarmPropMode.SortingBasket)
            {
                return produceCategory == ProduceColorCategory.Red
                    ? new Color(1.00f, 0.42f, 0.36f, 1f)  // 珊瑚红
                    : new Color(1.00f, 0.80f, 0.24f, 1f); // 暖阳黄橙
            }
            if (propMode == FarmPropMode.ScenicCurio) return new Color(1.00f, 0.88f, 0.54f, 1f);
            return new Color(1.00f, 0.82f, 0.32f, 1f); // 果篮及其他：暖阳金
        }

        private void UpdateDiscoveryBreathingAndCue()
        {
            bool canShowCue = CanInteract && _hintEffectActive && propMode != FarmPropMode.ScenicCurio;
            if ((propMode == FarmPropMode.WateringCan || propMode == FarmPropMode.SeedBag || propMode == FarmPropMode.SortableProduce) && (IsPickedUp || IsSorted))
            {
                canShowCue = false;
            }
            if (propMode == FarmPropMode.FlowerPatch && CurrentGrowthStage >= 2)
            {
                canShowCue = false;
            }

            // 仅在「小狸提示」或「玩家超时未交互」时显示地面光环与星尘；平时仅靠近聚焦时给柔和自发光反馈
            if (!canShowCue)
            {
                SetDiscoveryCueVisible(false);
                if (CanInteract && _highlighted)
                {
                    float focusWave = 0.5f + 0.5f * Mathf.Sin(Time.time * 5.2f + _breathPhase);
                    float maxFocusGlow = propMode == FarmPropMode.Windmill ? 0.14f : 0.42f;
                    SetEmissionGlowIntensity(Mathf.Lerp(0.06f, maxFocusGlow, focusWave), GetDiscoveryAccentColor());
                }
                else
                {
                    SetEmissionGlowIntensity(0f, Color.black);
                }
                return;
            }

            SetDiscoveryCueVisible(true);

            float speed = _highlighted ? 5.6f : 3.4f;
            float wave = 0.5f + 0.5f * Mathf.Sin(Time.time * speed + _breathPhase);
            float smooth = wave * wave * (3f - 2f * wave);

            Color accent = GetDiscoveryAccentColor();

            // 1. 驱动物体材质柔和暖光自发光呼吸（大风车严格限幅避免塔身发白）
            float minGlow = propMode == FarmPropMode.Windmill ? 0.03f : (_highlighted ? 0.22f : 0.08f);
            float maxGlow = propMode == FarmPropMode.Windmill
                ? (_highlighted ? 0.16f : 0.11f)
                : (_highlighted ? 0.68f : (this is AppleItem ? 0.54f : 0.44f));
            SetEmissionGlowIntensity(Mathf.Lerp(minGlow, maxGlow, smooth), accent);

            // 2. 驱动地面光环 / 苹果星芒光晕呼吸与旋转
            if (_discoveryRing != null && _discoveryRingMat != null)
            {
                float baseRadius;
                if (_discoveryUseBillboardGlint)
                {
                    baseRadius = _highlighted ? 1.12f : 0.88f;
                    Camera cam = Camera.main;
                    if (cam != null)
                    {
                        _discoveryRing.rotation = cam.transform.rotation * Quaternion.Euler(0f, 0f, Time.time * 42f + _breathPhase * 30f);
                    }
                }
                else
                {
                    if (propMode == FarmPropMode.FlowerPatch) baseRadius = _highlighted ? 2.35f : 2.05f;
                    else if (propMode == FarmPropMode.Windmill) baseRadius = _highlighted ? 2.55f : 2.25f;
                    else if (this is FruitBasket) baseRadius = _highlighted ? 1.85f : 1.55f;
                    else baseRadius = _highlighted ? 1.48f : 1.22f;

                    _discoveryRing.Rotate(Vector3.forward, (_highlighted ? 48f : 26f) * Time.deltaTime, Space.Self);
                }

                float scaleBreath = baseRadius * Mathf.Lerp(0.88f, 1.15f, smooth);
                _discoveryRing.localScale = new Vector3(scaleBreath, scaleBreath, 1f);

                float alphaMin = _highlighted ? 0.48f : 0.28f;
                float alphaMax = _highlighted ? 0.86f : 0.72f;
                float alpha = Mathf.Lerp(alphaMin, alphaMax, smooth);
                float hdrMul = _highlighted ? 1.38f : 1.18f;
                Color ringColor = new Color(accent.r * hdrMul, accent.g * hdrMul, accent.b * hdrMul, alpha);
                _discoveryRingMat.color = ringColor;
                if (_discoveryRingMat.HasProperty("_BaseColor"))
                {
                    _discoveryRingMat.SetColor("_BaseColor", ringColor);
                }
            }

            // 3. 动态同步升空星尘粒子的颜色与发射密度
            if (_discoverySparkles != null)
            {
                var main = _discoverySparkles.main;
                main.startColor = new ParticleSystem.MinMaxGradient(accent, Color.white);
                var em = _discoverySparkles.emission;
                float baseRate = _discoveryUseBillboardGlint ? 4.0f : (propMode == FarmPropMode.FlowerPatch ? 6.5f : 5.0f);
                em.rateOverTime = _highlighted ? baseRate * 1.8f : baseRate;
            }
        }

        private void SetDiscoveryCueVisible(bool visible)
        {
            if (_discoveryCueRoot == null) return;
            if (_discoveryCueRoot.activeSelf != visible)
            {
                _discoveryCueRoot.SetActive(visible);
            }
            if (_discoverySparkles != null)
            {
                if (visible && !_discoverySparkles.isPlaying) _discoverySparkles.Play();
                else if (!visible && _discoverySparkles.isPlaying) _discoverySparkles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            }
        }

        private void SetEmissionGlowIntensity(float intensity, Color tint)
        {
            for (int i = 0; i < _glowMaterials.Count && i < _glowBaseEmissions.Count; i++)
            {
                Material mat = _glowMaterials[i];
                if (mat == null) continue;
                Color c = _glowBaseEmissions[i] + tint * intensity;
                mat.SetColor("_EmissionColor", c);
            }
        }

        public void SetHighlighted(bool highlighted)
        {
            _highlighted = highlighted;
        }

        /// <summary>
        /// 由小狸主动提示或玩家超过数秒未交互时触发：开启/关闭明显的呼吸发光、地面光环与升空星尘引导特效。
        /// </summary>
        public void SetHintEffectActive(bool active)
        {
            _hintEffectActive = active;
        }

        public bool IsHintEffectActive => _hintEffectActive;

        public virtual string GetPromptText()
        {
            FarmTaskManager mgr = FarmTaskManager.Instance;

            if (propMode == FarmPropMode.SeedBag)
            {
                return "按 E 拿起花种子袋（准备去花田播种）";
            }

            if (propMode == FarmPropMode.WateringCan)
            {
                return "按 E 拿起小水壶（准备去给花田浇水）";
            }

            if (propMode == FarmPropMode.FlowerPatch)
            {
                if (CurrentGrowthStage <= 0)
                {
                    if (mgr != null && mgr.HasSeedBag)
                    {
                        return "按 E 往花田里撒下花种子";
                    }
                    return "先去花田入口旁按 E 拿起「花种子袋」来播种哦";
                }
                if (CurrentGrowthStage == 1)
                {
                    if (mgr != null && mgr.HasWateringCan)
                    {
                        return "按 E 提小水壶给花田浇水，看满园鲜花盛开！";
                    }
                    return "种子已经播好啦！去花田入口旁按 E 拿起「小水壶」来浇水吧";
                }
                return "这片阳光花田已经繁花盛开啦";
            }

            if (propMode == FarmPropMode.Windmill)
            {
                return (mgr != null && mgr.TaskWindmillDone)
                    ? "按 E 让大风车再次加速转动"
                    : "按 E 让果园入口的大风车欢快加速转动";
            }

            if (propMode == FarmPropMode.SortableProduce)
            {
                if (mgr != null && mgr.HasSortingProduce)
                {
                    return $"手里正抱着「{mgr.HeldSortingProduce.produceDisplayName}」，先放到对应颜色的果蔬篮里吧！";
                }
                return $"按 E 抱起「{produceDisplayName}」（按颜色放进旁边分类篮）";
            }

            if (propMode == FarmPropMode.SortingBasket)
            {
                if (mgr != null && mgr.HasSortingProduce)
                {
                    return $"按 E 把「{mgr.HeldSortingProduce.produceDisplayName}」放进【{basketDisplayName}】";
                }
                return $"【{basketDisplayName}】— 先从旁边木台上按 E 抱起一颗果蔬吧";
            }

            if (propMode == FarmPropMode.ScenicCurio)
            {
                switch (curioKind)
                {
                    case ScenicCurioKind.RedMushroom: return "按 E 轻碰路边的小红蘑菇";
                    case ScenicCurioKind.CeramicJar: return "按 E 轻轻敲一敲陶瓷罐";
                    case ScenicCurioKind.WoodenSignpost: return "按 E 看看十字路口的小路牌";
                    default: return $"按 E 看看{curioDisplayName}";
                }
            }

            return defaultPrompt;
        }

        public virtual void Interact(PlayerController player)
        {
            if (propMode == FarmPropMode.SeedBag)
            {
                PickupSeedBag(player);
                return;
            }

            if (propMode == FarmPropMode.WateringCan)
            {
                PickupWateringCan(player);
                return;
            }

            if (propMode == FarmPropMode.FlowerPatch)
            {
                InteractWithFlowerPatch(player);
                return;
            }

            if (propMode == FarmPropMode.Windmill)
            {
                BoostWindmill();
                return;
            }

            if (propMode == FarmPropMode.SortableProduce)
            {
                PickupSortableProduce(player);
                return;
            }

            if (propMode == FarmPropMode.SortingBasket)
            {
                InteractWithSortingBasket(player);
                return;
            }

            if (propMode == FarmPropMode.ScenicCurio)
            {
                InteractWithScenicCurio();
                return;
            }

            if (string.IsNullOrEmpty(bonusToastMessage) || Time.time < _cooldownUntil) return;
            _cooldownUntil = Time.time + 1.5f;

            PlayLocalClip(_waterChime, 0.7f);
            FarmTaskManager.Instance?.aliCompanion?.PlayHappyHop();
            FarmTaskManager.Instance?.NotifyBonusInteraction(bonusToastMessage);
        }

        private void PickupSeedBag(PlayerController player)
        {
            if (IsPickedUp || player == null) return;
            IsPickedUp = true;
            SetHighlighted(false);

            Transform attachParent = player.visualRoot != null ? player.visualRoot : player.transform;
            transform.SetParent(attachParent, false);
            transform.localPosition = new Vector3(-0.48f, 0.54f, 0.26f);
            transform.localRotation = _heldSeedBaseLocalRot;
            transform.localScale = _baseScale * 0.58f;

            PlayLocalClip(_pickupChime, 0.8f);
            FarmTaskManager.Instance?.NotifySeedBagPicked(this);
        }

        public void PlayHeldSowAnimation(Vector3 targetWorldPos, bool consumeAfterSow)
        {
            if (!IsPickedUp || _isSowing || !gameObject.activeInHierarchy) return;
            StartCoroutine(HeldSeedBagSowRoutine(targetWorldPos, consumeAfterSow));
        }

        private IEnumerator HeldSeedBagSowRoutine(Vector3 targetWorldPos, bool consumeAfterSow)
        {
            _isSowing = true;
            Quaternion startRot = _heldSeedBaseLocalRot;
            Quaternion tiltRot = _heldSeedBaseLocalRot * Quaternion.Euler(46f, 0f, 18f);

            float t = 0f;
            while (t < 0.20f)
            {
                t += Time.deltaTime;
                transform.localRotation = Quaternion.Slerp(startRot, tiltRot, Mathf.Clamp01(t / 0.20f));
                yield return null;
            }

            Vector3 origin = transform.position + transform.forward * 0.24f + Vector3.up * 0.10f;
            Vector3 toPatch = targetWorldPos - origin;
            toPatch.y = 0f;
            Vector3 dir = toPatch.sqrMagnitude > 0.01f ? toPatch.normalized : transform.forward;
            SpawnGoldenSeeds(origin, dir, 18);

            yield return new WaitForSeconds(0.28f);

            t = 0f;
            while (t < 0.22f)
            {
                t += Time.deltaTime;
                transform.localRotation = Quaternion.Slerp(tiltRot, startRot, Mathf.Clamp01(t / 0.22f));
                yield return null;
            }

            transform.localRotation = startRot;
            _isSowing = false;

            if (consumeAfterSow)
            {
                // 种子全部播进花田后收起空袋，小奥可以更清爽地拿水壶浇水
                gameObject.SetActive(false);
            }
        }

        private void PickupWateringCan(PlayerController player)
        {
            if (IsPickedUp || player == null) return;
            IsPickedUp = true;
            SetHighlighted(false);

            Transform attachParent = player.visualRoot != null ? player.visualRoot : player.transform;
            transform.SetParent(attachParent, false);
            transform.localPosition = new Vector3(0.50f, 0.56f, 0.28f);
            transform.localRotation = _heldCanBaseLocalRot;
            transform.localScale = _baseScale * 0.64f;

            PlayLocalClip(_pickupChime, 0.8f);
            FarmTaskManager.Instance?.NotifyWateringCanPicked(this);
        }

        public void PlayHeldPourAnimation(Vector3 targetWorldPos)
        {
            if (!IsPickedUp || _isPouring || !gameObject.activeInHierarchy) return;
            StartCoroutine(HeldWateringCanPourRoutine(targetWorldPos));
        }

        private IEnumerator HeldWateringCanPourRoutine(Vector3 targetWorldPos)
        {
            _isPouring = true;
            Quaternion startRot = _heldCanBaseLocalRot;
            Quaternion tiltRot = _heldCanBaseLocalRot * Quaternion.Euler(44f, 0f, -12f);

            float t = 0f;
            while (t < 0.22f)
            {
                t += Time.deltaTime;
                transform.localRotation = Quaternion.Slerp(startRot, tiltRot, Mathf.Clamp01(t / 0.22f));
                yield return null;
            }

            Vector3 spoutOrigin = transform.position + transform.forward * 0.28f + Vector3.up * 0.12f;
            Vector3 toPatch = targetWorldPos - spoutOrigin;
            toPatch.y = 0f;
            Vector3 sprayDir = toPatch.sqrMagnitude > 0.01f ? toPatch.normalized : transform.forward;
            SpawnWaterDroplets(spoutOrigin, sprayDir, 18);

            yield return new WaitForSeconds(0.32f);

            t = 0f;
            while (t < 0.28f)
            {
                t += Time.deltaTime;
                transform.localRotation = Quaternion.Slerp(tiltRot, startRot, Mathf.Clamp01(t / 0.28f));
                yield return null;
            }

            transform.localRotation = startRot;
            _isPouring = false;
        }

        private void InteractWithFlowerPatch(PlayerController player)
        {
            if (CurrentGrowthStage >= 2 || Time.time < _cooldownUntil) return;
            FarmTaskManager mgr = FarmTaskManager.Instance;
            if (mgr == null) return;

            // 第一步：尚未播种 -> 必须先拿种子袋来播种
            if (CurrentGrowthStage == 0)
            {
                if (!mgr.HasSeedBag)
                {
                    _cooldownUntil = Time.time + 0.8f;
                    PlayLocalClip(_pickupChime, 0.45f);
                    mgr.NotifyBonusInteraction("花田里还没有播种哦！先去花田入口旁按 E 拿起花种子袋吧～");
                    return;
                }

                _cooldownUntil = Time.time + 0.9f;
                CurrentGrowthStage = 1;

                if (mgr.HeldSeedBag != null)
                {
                    mgr.HeldSeedBag.PlayHeldSowAnimation(transform.position + Vector3.up * 0.3f, true);
                }
                SpawnGoldenSeeds(transform.position + Vector3.up * 1.15f, Vector3.zero, 24);
                PlayLocalClip(_sowChime, 0.8f);

                // 让嫩绿小芽从松软沃土里依次冒出（随花朵总数自适应总波浪时长 ~1.1s）
                float sproutStep = _flowerStartDelays.Count > 1 ? Mathf.Min(0.028f, 1.10f / _flowerStartDelays.Count) : 0.02f;
                for (int i = 0; i < _flowerStartDelays.Count; i++)
                {
                    _flowerStartDelays[i] = i * sproutStep;
                }

                mgr.NotifyFlowerPatchSeeded();
                return;
            }

            // 第二步：已播种 -> 必须拿着小水壶来浇水，浇完水花田全部盛开！
            if (CurrentGrowthStage == 1)
            {
                if (!mgr.HasWateringCan)
                {
                    _cooldownUntil = Time.time + 0.8f;
                    PlayLocalClip(_pickupChime, 0.45f);
                    mgr.NotifyBonusInteraction("花种子已经播好啦！快去花田入口旁按 E 拿起小水壶来浇水，花就会盛开哦～");
                    return;
                }

                _cooldownUntil = Time.time + 1.0f;
                CurrentGrowthStage = 2;
                SetHighlighted(false);

                if (mgr.HeldWateringCan != null)
                {
                    mgr.HeldWateringCan.PlayHeldPourAnimation(transform.position + Vector3.up * 0.5f);
                }
                SpawnWaterDroplets(transform.position + Vector3.up * 1.35f, Vector3.zero, 26);
                PlayLocalClip(_bloomChime, 0.85f);

                // 整片花田鲜花呈由近及远波浪式盛开（自适应总波浪时长 ~1.35s）
                float bloomStep = _flowerStartDelays.Count > 1 ? Mathf.Min(0.035f, 1.35f / _flowerStartDelays.Count) : 0.025f;
                for (int i = 0; i < _flowerStartDelays.Count; i++)
                {
                    _flowerStartDelays[i] = i * bloomStep;
                }

                mgr.NotifyFlowerPatchBloomed();
            }
        }

        private void UpdateFlowerPatchVisuals()
        {
            float dt = Time.deltaTime;
            int count = patchFlowers.Count;

            for (int i = 0; i < count && i < _flowerBaseScales.Count; i++)
            {
                Transform f = patchFlowers[i];
                Transform s = i < patchSprouts.Count ? patchSprouts[i] : null;

                if (_flowerVisualStages[i] < CurrentGrowthStage)
                {
                    _flowerStartDelays[i] -= dt;
                    if (_flowerStartDelays[i] <= 0f)
                    {
                        _flowerVisualStages[i] = CurrentGrowthStage;
                        _flowerPopTimers[i] = 0.55f;

                        if (CurrentGrowthStage == 1)
                        {
                            // 播种阶段：只冒出嫩绿小芽，不提前露出盛开的花瓣
                            if (s != null)
                            {
                                s.gameObject.SetActive(true);
                                s.localScale = Vector3.zero;
                            }
                        }
                        else if (CurrentGrowthStage >= 2)
                        {
                            // 浇水盛开阶段：收起小芽，盛开鲜花！
                            if (s != null) s.gameObject.SetActive(false);
                            if (f != null)
                            {
                                f.gameObject.SetActive(true);
                                f.localScale = Vector3.zero;
                            }
                        }
                    }
                }

                int stage = _flowerVisualStages[i];
                if (stage <= 0) continue;

                if (_flowerPopTimers[i] > 0f)
                {
                    _flowerPopTimers[i] = Mathf.Max(0f, _flowerPopTimers[i] - dt);
                }
                float popBounce = _flowerPopTimers[i] > 0f
                    ? (1f + Mathf.Sin((_flowerPopTimers[i] / 0.55f) * Mathf.PI) * 0.28f)
                    : 1f;

                if (stage == 1 && s != null && i < _sproutBaseScales.Count)
                {
                    Vector3 targetSprout = _sproutBaseScales[i] * popBounce;
                    s.localScale = Vector3.Lerp(s.localScale, targetSprout, dt * 9f);
                }
                else if (stage >= 2 && f != null)
                {
                    Vector3 targetScale = _flowerBaseScales[i] * popBounce;
                    f.localScale = Vector3.Lerp(f.localScale, targetScale, dt * 7.8f);

                    // 盛开后随微风轻盈摇曳
                    float phase = i * 0.67f;
                    float sx = Mathf.Sin(Time.time * 2.35f + phase) * 5.0f;
                    float sz = Mathf.Cos(Time.time * 1.95f + phase) * 3.6f;
                    f.localRotation = _flowerBaseRots[i] * Quaternion.Euler(sx, 0f, sz);
                }
            }
        }

        private void BoostWindmill()
        {
            if (_isBoostingWindmill || Time.time < _cooldownUntil) return;
            _cooldownUntil = Time.time + 2.0f;
            PlayLocalClip(_windChime, 0.8f);
            StartCoroutine(WindmillBoostCooldownRoutine());
            SpawnBreezeSparkles(transform.position + Vector3.up * 1.85f, 12);
            FarmTaskManager.Instance?.NotifyWindmillSpun(windmillBladePivot);
        }

        private IEnumerator WindmillBoostCooldownRoutine()
        {
            _isBoostingWindmill = true;
            yield return new WaitForSeconds(1.8f);
            _isBoostingWindmill = false;
        }

        private void PickupSortableProduce(PlayerController player)
        {
            if (IsPickedUp || IsSorted || player == null) return;
            FarmTaskManager mgr = FarmTaskManager.Instance;
            if (mgr != null && mgr.HasSortingProduce)
            {
                _cooldownUntil = Time.time + 0.6f;
                PlayLocalClip(_gentleNudgeClip, 0.7f);
                mgr.NotifyBonusInteraction($"手里已经抱着「{mgr.HeldSortingProduce.produceDisplayName}」啦，先把它放进对应颜色的果蔬篮吧～");
                return;
            }

            IsPickedUp = true;
            SetHighlighted(false);
            SetHintEffectActive(false);

            Transform attachParent = player.visualRoot != null ? player.visualRoot : player.transform;
            transform.SetParent(attachParent, false);
            transform.localPosition = new Vector3(0f, 0.78f, 0.68f);
            transform.localRotation = _heldProduceBaseLocalRot;
            transform.localScale = _baseScale * 1.02f;

            PlayLocalClip(_pickupChime, 0.82f);
            mgr?.NotifySortingProducePicked(this);
        }

        private void InteractWithSortingBasket(PlayerController player)
        {
            if (Time.time < _cooldownUntil) return;
            FarmTaskManager mgr = FarmTaskManager.Instance;
            if (mgr == null) return;

            if (!mgr.HasSortingProduce)
            {
                _cooldownUntil = Time.time + 0.75f;
                PlayLocalClip(_pickupChime, 0.5f);
                PlayQBounce(0.10f, 0.32f);
                mgr.NotifyBonusInteraction($"这里是【{basketDisplayName}】，先去旁边分类木台按 E 抱起一颗果蔬吧～");
                return;
            }

            FarmInteractable held = mgr.HeldSortingProduce;
            if (held == null) return;

            bool matched = held.produceCategory == produceCategory;
            if (matched)
            {
                _cooldownUntil = Time.time + 0.55f;
                Vector3 slotLocalPos;
                if (basketSlotAnchors != null && _sortedPlacedCount < basketSlotAnchors.Count && basketSlotAnchors[_sortedPlacedCount] != null)
                {
                    slotLocalPos = basketSlotAnchors[_sortedPlacedCount].localPosition;
                }
                else
                {
                    float offsetX = (_sortedPlacedCount % 2 == 0) ? -0.14f : 0.14f;
                    float offsetZ = (_sortedPlacedCount < 2) ? -0.05f : 0.12f;
                    slotLocalPos = new Vector3(offsetX, 0.44f, offsetZ);
                }
                _sortedPlacedCount++;

                held.PlaceIntoSortingBasket(transform, slotLocalPos);
                PlayLocalClip(_bloomChime, 0.85f);
                PlayQBounce(0.14f, 0.42f);
                SpawnBreezeSparkles(transform.position + Vector3.up * 0.65f, 14);
                mgr.NotifySortingProducePlaced(held, this, true);
            }
            else
            {
                // 孤独症友好：无刺耳错误音、不扣分，轻晃提示 + 阿狸温柔颜色引导
                _cooldownUntil = Time.time + 0.9f;
                PlayLocalClip(_gentleNudgeClip, 0.78f);
                held.PlayGentleWrongWobble();
                PlayQBounce(0.05f, 0.28f);
                mgr.NotifySortingProducePlaced(held, this, false);
            }
        }

        public void PlaceIntoSortingBasket(Transform basketTransform, Vector3 targetLocalPos)
        {
            IsPickedUp = false;
            IsSorted = true;
            SetHighlighted(false);
            SetHintEffectActive(false);

            transform.SetParent(basketTransform, true);
            if (gameObject.activeInHierarchy)
            {
                StartCoroutine(ArcIntoBasketRoutine(targetLocalPos));
            }
            else
            {
                transform.localPosition = targetLocalPos;
                transform.localScale = _baseScale * 0.74f;
            }
        }

        private IEnumerator ArcIntoBasketRoutine(Vector3 targetLocalPos)
        {
            _isQBouncing = true;
            Vector3 startPos = transform.localPosition;
            Vector3 startScale = transform.localScale;
            Vector3 endScale = _baseScale * 0.84f;
            float duration = 0.34f;
            float elapsed = 0f;

            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float u = Mathf.Clamp01(elapsed / duration);
                float ease = 1f - Mathf.Pow(1f - u, 3f);
                Vector3 pos = Vector3.Lerp(startPos, targetLocalPos, ease);
                pos.y += Mathf.Sin(u * Mathf.PI) * 0.55f;
                transform.localPosition = pos;
                transform.localScale = Vector3.Lerp(startScale, endScale, ease);
                yield return null;
            }

            transform.localPosition = targetLocalPos;
            // 落篮后轻弹一下更有成就感
            float popElapsed = 0f;
            while (popElapsed < 0.22f)
            {
                popElapsed += Time.deltaTime;
                float p = Mathf.Clamp01(popElapsed / 0.22f);
                float bounce = 1f + Mathf.Sin(p * Mathf.PI) * 0.24f;
                transform.localScale = endScale * bounce;
                yield return null;
            }
            transform.localScale = endScale;
            _isQBouncing = false;
        }

        public void PlayGentleWrongWobble()
        {
            if (!gameObject.activeInHierarchy) return;
            StartCoroutine(GentleWrongWobbleRoutine());
        }

        private IEnumerator GentleWrongWobbleRoutine()
        {
            Vector3 basePos = transform.localPosition;
            Quaternion baseRot = transform.localRotation;
            float elapsed = 0f;
            const float duration = 0.42f;
            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float u = Mathf.Clamp01(elapsed / duration);
                float sway = Mathf.Sin(u * Mathf.PI * 4f) * (1f - u);
                transform.localPosition = basePos + new Vector3(sway * 0.09f, 0f, 0f);
                transform.localRotation = baseRot * Quaternion.Euler(0f, 0f, sway * 16f);
                yield return null;
            }
            transform.localPosition = basePos;
            transform.localRotation = baseRot;
        }

        private void InteractWithScenicCurio()
        {
            if (Time.time < _cooldownUntil) return;
            _cooldownUntil = Time.time + 1.65f;

            switch (curioKind)
            {
                case ScenicCurioKind.RedMushroom:
                    PlayLocalClip(_curioPopClip, 0.85f);
                    PlayQBounce(0.24f, 0.48f);
                    SpawnBreezeSparkles(transform.position + Vector3.up * 0.42f, 9);
                    break;
                case ScenicCurioKind.CeramicJar:
                    PlayLocalClip(_ceramicKnockClip, 0.88f);
                    PlayQBounce(0.18f, 0.44f);
                    SpawnBreezeSparkles(transform.position + Vector3.up * 0.56f, 9);
                    break;
                case ScenicCurioKind.WoodenSignpost:
                    PlayLocalClip(_woodSignClip, 0.85f);
                    PlayQBounce(0.14f, 0.42f);
                    SpawnBreezeSparkles(transform.position + Vector3.up * 1.15f, 10);
                    break;
            }

            FarmTaskManager.Instance?.NotifyScenicCurioInteracted(curioKind, curioDisplayName);
        }

        public void PlayQBounce(float hopHeight = 0.22f, float duration = 0.46f)
        {
            if (!gameObject.activeInHierarchy) return;
            StartCoroutine(QBounceRoutine(hopHeight, duration));
        }

        private IEnumerator QBounceRoutine(float hopHeight, float duration)
        {
            _isQBouncing = true;
            Vector3 restPos = _initialLocalPos;
            Vector3 restScale = _baseScale;
            float elapsed = 0f;

            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float u = Mathf.Clamp01(elapsed / duration);

                float scaleX;
                float scaleY;
                float offsetY;
                if (u < 0.22f)
                {
                    // 蓄力压扁
                    float k = u / 0.22f;
                    scaleX = Mathf.Lerp(1f, 1.24f, k);
                    scaleY = Mathf.Lerp(1f, 0.74f, k);
                    offsetY = 0f;
                }
                else if (u < 0.62f)
                {
                    // Q 弹腾空拉长
                    float k = (u - 0.22f) / 0.40f;
                    float arc = Mathf.Sin(k * Mathf.PI);
                    scaleX = Mathf.Lerp(1.20f, 0.88f, arc);
                    scaleY = Mathf.Lerp(0.80f, 1.24f, arc);
                    offsetY = arc * hopHeight;
                }
                else
                {
                    // 落地柔和回弹余震
                    float k = (u - 0.62f) / 0.38f;
                    float damp = Mathf.Sin(k * Mathf.PI * 1.5f) * (1f - k) * 0.14f;
                    scaleX = 1f + damp;
                    scaleY = 1f - damp;
                    offsetY = 0f;
                }

                transform.localPosition = restPos + new Vector3(0f, offsetY, 0f);
                transform.localScale = new Vector3(restScale.x * scaleX, restScale.y * scaleY, restScale.z * scaleX);
                yield return null;
            }

            transform.localPosition = restPos;
            transform.localScale = restScale;
            _isQBouncing = false;
        }

        public void ResetProp()
        {
            StopAllCoroutines();
            _isPouring = false;
            _isSowing = false;
            _isBoostingWindmill = false;
            _isQBouncing = false;
            _sortedPlacedCount = 0;
            _cooldownUntil = 0f;
            SetHighlighted(false);
            SetHintEffectActive(false);

            if (propMode == FarmPropMode.WateringCan || propMode == FarmPropMode.SeedBag || propMode == FarmPropMode.SortableProduce)
            {
                IsPickedUp = false;
                IsSorted = false;
                gameObject.SetActive(true);
                transform.SetParent(_initialParent, false);
                transform.localPosition = _initialLocalPos;
                transform.localRotation = _initialLocalRot;
                transform.localScale = _baseScale;
            }
            else if (propMode == FarmPropMode.SortingBasket || propMode == FarmPropMode.ScenicCurio)
            {
                transform.localPosition = _initialLocalPos;
                transform.localRotation = _initialLocalRot;
                transform.localScale = _baseScale;
            }
            else if (propMode == FarmPropMode.FlowerPatch)
            {
                CurrentGrowthStage = 0;
                for (int i = 0; i < patchFlowers.Count && i < _flowerBaseScales.Count; i++)
                {
                    if (patchFlowers[i] != null)
                    {
                        patchFlowers[i].localScale = Vector3.zero;
                        patchFlowers[i].localRotation = _flowerBaseRots[i];
                        patchFlowers[i].gameObject.SetActive(false);
                    }
                    if (i < patchSprouts.Count && patchSprouts[i] != null)
                    {
                        patchSprouts[i].localScale = Vector3.zero;
                        patchSprouts[i].gameObject.SetActive(false);
                    }
                    _flowerPopTimers[i] = 0f;
                    _flowerStartDelays[i] = 0f;
                    _flowerVisualStages[i] = 0;
                }
            }
            else if (propMode == FarmPropMode.Windmill)
            {
                transform.localRotation = _initialLocalRot;
                transform.localScale = _baseScale;
            }
        }

        private void PlayLocalClip(AudioClip clip, float volume)
        {
            if (clip == null) return;
            AudioSource src = bonusSfxSource != null ? bonusSfxSource : FarmTaskManager.Instance?.sfxAudioSource;
            if (src != null)
            {
                src.PlayOneShot(clip, volume);
            }
        }

        private void SpawnWaterDroplets(Vector3 origin, Vector3 forwardBias, int count)
        {
            if (!gameObject.activeInHierarchy) return;
            StartCoroutine(FxBurstRoutine(origin, forwardBias, count, GetWaterDropletMaterial(), 0.68f, 7.2f, 0.11f));
        }

        private void SpawnGoldenSeeds(Vector3 origin, Vector3 forwardBias, int count)
        {
            if (!gameObject.activeInHierarchy) return;
            StartCoroutine(FxBurstRoutine(origin, forwardBias, count, GetSeedParticleMaterial(), 0.62f, 8.2f, 0.085f));
        }

        private void SpawnBreezeSparkles(Vector3 origin, int count)
        {
            if (!gameObject.activeInHierarchy) return;
            StartCoroutine(FxBurstRoutine(origin, Vector3.zero, count, GetSparkleMaterial(), 0.80f, 1.6f, 0.12f));
        }

        private IEnumerator FxBurstRoutine(
            Vector3 origin, Vector3 forwardBias, int count, Material mat,
            float lifetime, float gravity, float baseRadius)
        {
            GameObject[] drops = new GameObject[count];
            Vector3[] velocities = new Vector3[count];

            for (int i = 0; i < count; i++)
            {
                GameObject d = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                d.name = "FarmFxParticle";
                Collider col = d.GetComponent<Collider>();
                if (col != null) Destroy(col);

                Renderer r = d.GetComponent<Renderer>();
                if (r != null && mat != null) r.sharedMaterial = mat;

                float angle = (Mathf.PI * 2f * i) / count + Random.Range(-0.25f, 0.25f);
                float speed = Random.Range(0.75f, 1.95f);
                d.transform.position = origin + new Vector3(Mathf.Cos(angle) * 0.25f, Random.Range(-0.08f, 0.16f), Mathf.Sin(angle) * 0.25f);
                d.transform.localScale = Vector3.one * Random.Range(baseRadius * 0.8f, baseRadius * 1.25f);

                drops[i] = d;
                velocities[i] = new Vector3(Mathf.Cos(angle) * speed, Random.Range(1.3f, 2.4f), Mathf.Sin(angle) * speed)
                                + forwardBias * Random.Range(1.4f, 2.5f);
            }

            float elapsed = 0f;
            while (elapsed < lifetime)
            {
                float dt = Time.deltaTime;
                elapsed += dt;
                float fade = 1f - Mathf.Clamp01(elapsed / lifetime);

                for (int i = 0; i < count; i++)
                {
                    if (drops[i] == null) continue;
                    velocities[i].y -= gravity * dt;
                    drops[i].transform.position += velocities[i] * dt;
                    drops[i].transform.localScale = Vector3.one * (baseRadius * fade);
                }
                yield return null;
            }

            for (int i = 0; i < count; i++)
            {
                if (drops[i] != null) Destroy(drops[i]);
            }
        }

        private static Material GetWaterDropletMaterial()
        {
            if (_sharedDropletMat != null) return _sharedDropletMat;
            _sharedDropletMat = CreateSimpleUrpMat(new Color(0.34f, 0.78f, 0.99f, 1f), 0.8f);
            return _sharedDropletMat;
        }

        private static Material GetSeedParticleMaterial()
        {
            if (_sharedSeedMat != null) return _sharedSeedMat;
            _sharedSeedMat = CreateSimpleUrpMat(new Color(0.88f, 0.68f, 0.26f, 1f), 0.35f);
            return _sharedSeedMat;
        }

        private static Material GetSparkleMaterial()
        {
            if (_sharedSparkleMat != null) return _sharedSparkleMat;
            _sharedSparkleMat = CreateSimpleUrpMat(new Color(1f, 0.86f, 0.34f, 1f), 0.75f);
            return _sharedSparkleMat;
        }

        private static Material CreateSimpleUrpMat(Color color, float smoothness)
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Lit")
                            ?? Shader.Find("Universal Render Pipeline/Simple Lit")
                            ?? Shader.Find("Standard");
            if (shader == null) return null;

            Material mat = new Material(shader);
            mat.color = color;
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", smoothness);
            return mat;
        }
    }
}
