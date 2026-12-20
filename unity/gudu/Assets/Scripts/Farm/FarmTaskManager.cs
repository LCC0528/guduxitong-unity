using System;
using System.Collections.Generic;
using System.Text;
using GuduRehab.AI;
using GuduRehab.Companion;
using GuduRehab.Core;
using GuduRehab.Data;
using UnityEngine;
using UnityEngine.Rendering;

namespace GuduRehab.Farm
{
    public enum FarmTaskStage
    {
        GreetAli = 0,
        SowFlowerField = 1,
        WaterAndBloomField = 2,
        PickApples = 3,
        DeliverToBasket = 4,
        SpinWindmill = 5,
        SortProduce = 6,
        AllCompleted = 7
    }

    public enum GuideTargetKind
    {
        None = 0,
        WateringCan = 1,
        SeedBag = 2,
        FlowerPatch = 3,
        NearestApple = 4,
        FruitBasket = 5,
        Windmill = 6,
        NextTask = 7,
        SortingStation = 8
    }

    /// <summary>
    /// 农场六项结构化康复任务管理器（支持任意顺序独立实时勾选完成），
    /// 同步驱动蝴蝶振翅盘旋、大风车风叶持续迎风旋转与互动加速、种子袋播种→水壶浇水→36朵繁花盛开完整闭环，
    /// 并为 DeepSeek 组装实时任务进度与空间方位上下文。
    /// </summary>
    public class FarmTaskManager : MonoBehaviour
    {
        public static FarmTaskManager Instance { get; private set; }

        public const int TotalTaskCount = 7;

        public int targetAppleCount = 3;
        public int targetSortCount = 4;
        public Transform playerTransform;
        public AliCompanion aliCompanion;
        public FruitBasket fruitBasket;
        public Transform seedBagTransform;
        public Transform wateringCanTransform;
        public Transform flowerPatchTransform;
        public Transform windmillTransform;
        public Transform sortingStationTransform;
        public AudioSource sfxAudioSource;
        public List<Transform> flutteringButterflies = new List<Transform>();
        public List<Transform> spinningWindmillBlades = new List<Transform>();

        [Header("On-Demand Hint VFX (Idle Timeout or Ali Hint)")]
        public float idleHintDelaySeconds = 8f;

        [Header("Cozy Farm BGM & Auto-Ducking")]
        public float bgmBaseVolume = 0.28f;
        public float bgmDuckingSpeechVolume = 0.09f;
        public float bgmDuckingRecordVolume = 0.02f;

        public bool IsBgmMuted { get; private set; }
        public event Action<bool> OnBgmMuteChanged;

        private readonly List<Vector3> _butterflyCenters = new List<Vector3>();
        private readonly List<Transform> _butterflyLeftWings = new List<Transform>();
        private readonly List<Transform> _butterflyRightWings = new List<Transform>();
        private readonly List<int> _butterflyStates = new List<int>(); // 0=Patrol, 1=ApproachPlayer, 2=OrbitPlayer, 3=ReturnHome
        private readonly List<float> _butterflyStateTimers = new List<float>();
        private readonly List<float> _butterflyCooldownUntil = new List<float>();
        private readonly List<float> _butterflyOrbitStartAngle = new List<float>();
        private readonly List<float> _butterflyOrbitDir = new List<float>();
        private readonly List<Vector3> _butterflyTransitionStartPos = new List<Vector3>();
        private readonly List<ParticleSystem> _butterflySparkleSystems = new List<ParticleSystem>();
        private readonly List<float> _windmillBoostSpeeds = new List<float>();
        private float _lastButterflyGreetingAt = -99f;

        private readonly HashSet<FarmInteractable> _mistakenProduces = new HashSet<FarmInteractable>();

        private float _lastInteractionTime;
        private FarmInteractable _activeHintInteractable;
        private GuideTargetKind _aliExplicitHintKind = GuideTargetKind.None;
        private float _aliExplicitHintUntil;
        private bool _idleHintAnnounced;

        private AudioSource _bgmSource;
        private VoiceChatController _voiceChatController;

        public FarmInteractable HeldSeedBag { get; private set; }
        public FarmInteractable HeldWateringCan { get; private set; }
        public FarmInteractable HeldSortingProduce { get; private set; }
        public bool HasSeedBag => HeldSeedBag != null && !TaskSowPatchDone;
        public bool HasWateringCan => HeldWateringCan != null;
        public bool HasSortingProduce => HeldSortingProduce != null;

        // 7 项独立康复任务完成状态
        public bool TaskGreetDone { get; private set; }
        public bool TaskSowPatchDone { get; private set; }
        public bool TaskBloomPatchDone { get; private set; }
        public bool TaskPickDone { get; private set; }
        public bool TaskDeliverDone { get; private set; }
        public bool TaskWindmillDone { get; private set; }
        public bool TaskSortProduceDone { get; private set; }

        public int SortedProduceCount { get; private set; }
        public int SortingMistakeCount { get; private set; }
        public int SortingSelfCorrectionCount { get; private set; }
        public int CurioExploredCount { get; private set; }

        public static readonly string[] AllTaskCodes = {
            "greet_ali", "sow_flower_field", "water_bloom_field", "pick_apples",
            "deliver_basket", "spin_windmill", "sort_produce"
        };
        private readonly HashSet<string> _enabled = new(AllTaskCodes);
        public bool IsTaskEnabled(string code) => _enabled.Contains(code);
        public int EnabledTaskCount => _enabled.Count;
        public int CompletedEnabledTaskCount => CompletedTaskCount;

        public void ApplyPrescription(FarmPrescriptionConfig rx)
        {
            var settings = rx?.farm_settings;
            int available = FindObjectsByType<AppleItem>(FindObjectsInactive.Include).Length;
            int requested = settings?.target_apple_count ?? 3;
            targetAppleCount = Mathf.Clamp(requested, 1, available > 0 ? Mathf.Min(6, available) : 3);
            _enabled.Clear();
            foreach (string code in AllTaskCodes)
                if (settings?.enabled_tasks?.Contains(code) == true) _enabled.Add(code);
            if (_enabled.Count == 0) _enabled.UnionWith(AllTaskCodes);
            idleHintDelaySeconds = rx?.ai_guidance?.hint_mode switch {
                "proactive" => 4f, "minimal" => 20f, _ => 8f
            };
            TaskPickDone = TotalPickedApples >= targetAppleCount;
            TaskDeliverDone = ApplesDelivered >= targetAppleCount;
            ClearActiveHintsAndResetIdleTimer();
            OnTaskStateChanged?.Invoke();
            if (rx != null && RehabDataManager.Instance.ActivePrescriptionVersion > 0)
                OnSystemToast?.Invoke($"已同步处方，启用 {EnabledTaskCount} 项任务" +
                    (requested > targetAppleCount ? $"，按场景调整为 {targetAppleCount} 个苹果" : ""));
        }

        public int CompletedTaskCount =>
            (TaskGreetDone && IsTaskEnabled(AllTaskCodes[0]) ? 1 : 0) +
            (TaskSowPatchDone && IsTaskEnabled(AllTaskCodes[1]) ? 1 : 0) +
            (TaskBloomPatchDone && IsTaskEnabled(AllTaskCodes[2]) ? 1 : 0) +
            (TaskPickDone && IsTaskEnabled(AllTaskCodes[3]) ? 1 : 0) +
            (TaskDeliverDone && IsTaskEnabled(AllTaskCodes[4]) ? 1 : 0) +
            (TaskWindmillDone && IsTaskEnabled(AllTaskCodes[5]) ? 1 : 0) +
            (TaskSortProduceDone && IsTaskEnabled(AllTaskCodes[6]) ? 1 : 0);

        public bool AllTasksCompleted => CompletedTaskCount >= EnabledTaskCount;

        public FarmTaskStage CurrentStage
        {
            get
            {
                if (AllTasksCompleted) return FarmTaskStage.AllCompleted;
                if (IsTaskEnabled(AllTaskCodes[0]) && !TaskGreetDone) return FarmTaskStage.GreetAli;
                if (IsTaskEnabled(AllTaskCodes[1]) && !TaskSowPatchDone) return FarmTaskStage.SowFlowerField;
                if (IsTaskEnabled(AllTaskCodes[2]) && !TaskBloomPatchDone) return FarmTaskStage.WaterAndBloomField;
                if (IsTaskEnabled(AllTaskCodes[3]) && !TaskPickDone) return FarmTaskStage.PickApples;
                if (IsTaskEnabled(AllTaskCodes[4]) && !TaskDeliverDone) return FarmTaskStage.DeliverToBasket;
                if (IsTaskEnabled(AllTaskCodes[5]) && !TaskWindmillDone) return FarmTaskStage.SpinWindmill;
                return FarmTaskStage.SortProduce;
            }
        }

        public int ApplesInBag { get; private set; }
        public int ApplesDelivered { get; private set; }
        public int TotalPickedApples => ApplesInBag + ApplesDelivered;
        public int CurrentStageHelpCount { get; private set; }
        public int TotalHelpCount { get; private set; }

        public event Action OnTaskStateChanged;
        public event Action<string> OnSystemToast;

        private float _sessionStartTime;
        private float _lastMilestoneTime;
        private int _stageInteractions;
        private AudioClip _pickClip;
        private AudioClip _successClip;
        private static Material _butterflyTrailMat;
        private static Material _butterflySparkleMat;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            _sessionStartTime = Time.time;
            _lastMilestoneTime = Time.time;
            _lastInteractionTime = Time.time;
            _pickClip = WavUtility.CreateChimeClip(660f, 880f, 0.16f);
            _successClip = WavUtility.CreateChimeClip(523.25f, 1046.5f, 0.35f);
        }

        private void Start()
        {
            var data = RehabDataManager.Instance;
            if (data != null)
            {
                data.OnPrescriptionApplied += ApplyPrescription;
                if (data.ActivePrescription != null) ApplyPrescription(data.ActivePrescription);
            }
            _butterflyCenters.Clear();
            _butterflyLeftWings.Clear();
            _butterflyRightWings.Clear();
            _butterflyStates.Clear();
            _butterflyStateTimers.Clear();
            _butterflyCooldownUntil.Clear();
            _butterflyOrbitStartAngle.Clear();
            _butterflyOrbitDir.Clear();
            _butterflyTransitionStartPos.Clear();
            _butterflySparkleSystems.Clear();

            for (int i = 0; i < flutteringButterflies.Count; i++)
            {
                Transform bf = flutteringButterflies[i];
                _butterflyCenters.Add(bf != null ? bf.position : Vector3.zero);
                ResolveButterflyWingPivots(bf, out Transform leftWing, out Transform rightWing);
                _butterflyLeftWings.Add(leftWing);
                _butterflyRightWings.Add(rightWing);
                AttachButterflyFlightVfx(bf, i);

                _butterflyStates.Add(0);
                _butterflyStateTimers.Add(0f);
                _butterflyCooldownUntil.Add(0f);
                _butterflyOrbitStartAngle.Add(0f);
                _butterflyOrbitDir.Add((i % 2 == 0) ? 1f : -1f);
                _butterflyTransitionStartPos.Add(bf != null ? bf.position : Vector3.zero);
                Transform sparkChild = bf != null ? bf.Find("ButterflySparkles") : null;
                _butterflySparkleSystems.Add(sparkChild != null ? sparkChild.GetComponent<ParticleSystem>() : null);
            }

            _windmillBoostSpeeds.Clear();
            for (int i = 0; i < spinningWindmillBlades.Count; i++)
            {
                _windmillBoostSpeeds.Add(0f);
            }

            if (aliCompanion != null)
            {
                aliCompanion.OnGuideArrived += HandleAliGuideArrived;
            }

            _voiceChatController = FindAnyObjectByType<VoiceChatController>();
            InitFarmBgm();

            OnTaskStateChanged?.Invoke();
        }

        private void InitFarmBgm()
        {
            AudioClip bgmClip = Resources.Load<AudioClip>("Audio/farm_sunny_bgm");
            if (bgmClip == null) return;

            GameObject bgmObj = new GameObject("FarmBgmPlayer");
            bgmObj.transform.SetParent(transform, false);
            _bgmSource = bgmObj.AddComponent<AudioSource>();
            _bgmSource.clip = bgmClip;
            _bgmSource.loop = true;
            _bgmSource.playOnAwake = false;
            _bgmSource.spatialBlend = 0f;
            _bgmSource.volume = 0f;
            _bgmSource.Play();
        }

        public void ToggleBgmMute()
        {
            SetBgmMuted(!IsBgmMuted);
        }

        public void SetBgmMuted(bool muted)
        {
            IsBgmMuted = muted;
            OnBgmMuteChanged?.Invoke(IsBgmMuted);
        }

        private void UpdateBgmVolume()
        {
            if (_bgmSource == null) return;

            float targetVol = bgmBaseVolume;
            if (IsBgmMuted)
            {
                targetVol = 0f;
            }
            else if (_voiceChatController != null && _voiceChatController.IsRecording)
            {
                targetVol = bgmDuckingRecordVolume;
            }
            else if (aliCompanion != null && aliCompanion.voiceAudioSource != null && aliCompanion.voiceAudioSource.isPlaying)
            {
                targetVol = bgmDuckingSpeechVolume;
            }

            float lerpSpeed = targetVol < _bgmSource.volume ? 7.5f : 2.2f;
            _bgmSource.volume = Mathf.MoveTowards(_bgmSource.volume, targetVol, Time.deltaTime * lerpSpeed * Mathf.Max(0.25f, bgmBaseVolume));
        }

        private void OnDestroy()
        {
            if (RehabDataManager.Instance != null) RehabDataManager.Instance.OnPrescriptionApplied -= ApplyPrescription;
            if (aliCompanion != null)
            {
                aliCompanion.OnGuideArrived -= HandleAliGuideArrived;
            }
        }

        private void HandleAliGuideArrived(string msg)
        {
            PlaySfx(_pickClip);
            if (!string.IsNullOrEmpty(msg))
            {
                OnSystemToast?.Invoke(msg);
            }
        }

        private static void ResolveButterflyWingPivots(Transform bf, out Transform leftWing, out Transform rightWing)
        {
            leftWing = null;
            rightWing = null;
            if (bf == null) return;

            leftWing = bf.Find("LeftWingPivot");
            rightWing = bf.Find("RightWingPivot");
            if (leftWing != null || rightWing != null) return;

            MeshRenderer[] renderers = bf.GetComponentsInChildren<MeshRenderer>(true);
            if (renderers.Length < 2) return;

            Bounds totalBounds = renderers[0].bounds;
            for (int i = 1; i < renderers.Length; i++)
            {
                totalBounds.Encapsulate(renderers[i].bounds);
            }

            float minSpan = Mathf.Max(totalBounds.size.x, totalBounds.size.z) * 0.06f;
            float bodyLocalY = bf.InverseTransformPoint(totalBounds.center).y;

            for (int i = 0; i < renderers.Length; i++)
            {
                MeshRenderer mr = renderers[i];
                Vector3 localCenter = bf.InverseTransformPoint(mr.bounds.center);
                if (Mathf.Abs(localCenter.x) <= minSpan) continue;

                Vector3 localMin = bf.InverseTransformPoint(mr.bounds.min);
                Vector3 localMax = bf.InverseTransformPoint(mr.bounds.max);
                bool isLeft = localCenter.x < 0f;
                float hingeX = isLeft
                    ? Mathf.Min(0f, Mathf.Max(localMin.x, localMax.x))
                    : Mathf.Max(0f, Mathf.Min(localMin.x, localMax.x));

                GameObject pivotObj = new GameObject(isLeft ? "LeftWingPivot" : "RightWingPivot");
                pivotObj.transform.SetParent(bf, false);
                pivotObj.transform.localPosition = new Vector3(hingeX, bodyLocalY, localCenter.z);
                pivotObj.transform.localRotation = Quaternion.identity;
                pivotObj.transform.localScale = Vector3.one;

                mr.transform.SetParent(pivotObj.transform, true);
                if (isLeft && leftWing == null) leftWing = pivotObj.transform;
                else if (!isLeft && rightWing == null) rightWing = pivotObj.transform;
            }
        }

        private static void AttachButterflyFlightVfx(Transform bf, int index)
        {
            if (bf == null) return;
            if (bf.Find("ButterflyTrail") != null) return;

            Color[] primaryColors =
            {
                new Color(1.00f, 0.86f, 0.42f, 1f), // 暖阳金桃
                new Color(0.54f, 0.92f, 1.00f, 1f), // 晴空薄荷
                new Color(0.90f, 0.72f, 1.00f, 1f), // 梦境薰衣草
                new Color(1.00f, 0.72f, 0.82f, 1f)  // 樱花粉金
            };
            Color[] secondaryColors =
            {
                new Color(1.00f, 0.68f, 0.82f, 1f),
                new Color(0.68f, 1.00f, 0.80f, 1f),
                new Color(1.00f, 0.92f, 0.56f, 1f),
                new Color(1.00f, 0.94f, 0.64f, 1f)
            };
            Color colA = primaryColors[index % primaryColors.Length];
            Color colB = secondaryColors[index % secondaryColors.Length];

            if (_butterflyTrailMat == null)
            {
                _butterflyTrailMat = FarmVfxHelper.CreateUrpVfxMaterial(
                    FarmVfxHelper.GetSoftOrbTexture(),
                    new Color(1.4f, 1.4f, 1.4f, 0.92f),
                    true);
            }
            if (_butterflySparkleMat == null)
            {
                _butterflySparkleMat = FarmVfxHelper.CreateUrpVfxMaterial(
                    FarmVfxHelper.GetSoftStarTexture(),
                    new Color(1.65f, 1.65f, 1.65f, 1f),
                    true);
            }

            // 1. 柔和梦幻流光尾迹（TrailRenderer）
            GameObject trailObj = new GameObject("ButterflyTrail");
            trailObj.transform.SetParent(bf, false);
            trailObj.transform.localPosition = new Vector3(0f, 0.02f, -0.14f);

            TrailRenderer trail = trailObj.AddComponent<TrailRenderer>();
            trail.time = 1.05f;
            trail.minVertexDistance = 0.05f;
            trail.numCornerVertices = 4;
            trail.numCapVertices = 4;
            trail.shadowCastingMode = ShadowCastingMode.Off;
            trail.receiveShadows = false;
            trail.sharedMaterial = _butterflyTrailMat;

            AnimationCurve widthCurve = new AnimationCurve(
                new Keyframe(0f, 0.14f),
                new Keyframe(0.35f, 0.09f),
                new Keyframe(1f, 0.0f));
            trail.widthCurve = widthCurve;

            Gradient trailGrad = new Gradient();
            trailGrad.SetKeys(
                new[]
                {
                    new GradientColorKey(colA, 0f),
                    new GradientColorKey(colB, 0.55f),
                    new GradientColorKey(Color.white, 1f)
                },
                new[]
                {
                    new GradientAlphaKey(0.82f, 0f),
                    new GradientAlphaKey(0.42f, 0.55f),
                    new GradientAlphaKey(0f, 1f)
                });
            trail.colorGradient = trailGrad;

            // 2. 飞舞洒落的星光花尘粒子流（ParticleSystem）
            GameObject sparkObj = new GameObject("ButterflySparkles");
            sparkObj.transform.SetParent(bf, false);
            sparkObj.transform.localPosition = new Vector3(0f, 0.01f, -0.12f);

            ParticleSystem ps = sparkObj.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            var main = ps.main;
            main.loop = true;
            main.playOnAwake = true;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.85f, 1.35f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.08f, 0.28f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.14f, 0.28f);
            main.startColor = new ParticleSystem.MinMaxGradient(colA, colB);
            main.gravityModifier = -0.05f;
            main.maxParticles = 64;

            var emission = ps.emission;
            emission.enabled = true;
            emission.rateOverTime = 16f;

            var shape = ps.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = 0.10f;

            var colLife = ps.colorOverLifetime;
            colLife.enabled = true;
            Gradient pGrad = new Gradient();
            pGrad.SetKeys(
                new[]
                {
                    new GradientColorKey(colA, 0f),
                    new GradientColorKey(colB, 0.5f),
                    new GradientColorKey(Color.white, 1f)
                },
                new[]
                {
                    new GradientAlphaKey(0f, 0f),
                    new GradientAlphaKey(0.95f, 0.18f),
                    new GradientAlphaKey(0.75f, 0.65f),
                    new GradientAlphaKey(0f, 1f)
                });
            colLife.color = new ParticleSystem.MinMaxGradient(pGrad);

            var sizeLife = ps.sizeOverLifetime;
            sizeLife.enabled = true;
            AnimationCurve sizeCurve = new AnimationCurve(
                new Keyframe(0f, 0.35f),
                new Keyframe(0.22f, 1.0f),
                new Keyframe(0.70f, 0.72f),
                new Keyframe(1f, 0f));
            sizeLife.size = new ParticleSystem.MinMaxCurve(1f, sizeCurve);

            var rotLife = ps.rotationOverLifetime;
            rotLife.enabled = true;
            rotLife.z = new ParticleSystem.MinMaxCurve(-1.8f, 1.8f);

            ParticleSystemRenderer psr = sparkObj.GetComponent<ParticleSystemRenderer>();
            if (psr != null)
            {
                psr.renderMode = ParticleSystemRenderMode.Billboard;
                psr.sharedMaterial = _butterflySparkleMat;
                psr.shadowCastingMode = ShadowCastingMode.Off;
                psr.receiveShadows = false;
            }

            ps.Play();
        }

        private void Update()
        {
            UpdateButterflies();
            UpdateWindmillBlades();
            UpdateOnDemandInteractableHints();
            UpdateBgmVolume();
        }

        /// <summary>
        /// 仅在「小狸主动提示/领路」或「玩家超过 idleHintDelaySeconds 秒未交互」时，
        /// 才给目标可交互物体开启明显的呼吸发光、地面光环与星尘特效；平时保持自然清爽画面。
        /// </summary>
        private void UpdateOnDemandInteractableHints()
        {
            GuideTargetKind desiredKind = GuideTargetKind.None;

            // 1. 优先响应小狸主动提示或正在领路的目标
            if (_aliExplicitHintKind != GuideTargetKind.None)
            {
                bool stillGuiding = aliCompanion != null && aliCompanion.IsGuiding;
                if (stillGuiding || Time.time < _aliExplicitHintUntil)
                {
                    desiredKind = _aliExplicitHintKind;
                }
                else
                {
                    _aliExplicitHintKind = GuideTargetKind.None;
                }
            }

            // 2. 否则若玩家超过设定秒数仍未交互（且尚有未完成任务），自动为下一步推荐物体点亮提示特效
            if (desiredKind == GuideTargetKind.None && !AllTasksCompleted)
            {
                float idleSec = Time.time - _lastInteractionTime;
                if (idleSec >= Mathf.Max(2f, idleHintDelaySeconds))
                {
                    desiredKind = ResolveNextTaskGuideKind();
                    if (!_idleHintAnnounced)
                    {
                        _idleHintAnnounced = true;
                        aliCompanion?.PlayHappyHop();
                    }
                }
            }

            FarmInteractable targetInteractable = ResolveInteractableForKind(desiredKind);
            if (_activeHintInteractable != targetInteractable)
            {
                if (_activeHintInteractable != null)
                {
                    _activeHintInteractable.SetHintEffectActive(false);
                }
                _activeHintInteractable = targetInteractable;
                if (_activeHintInteractable != null)
                {
                    _activeHintInteractable.SetHintEffectActive(true);
                }
            }
            else if (_activeHintInteractable != null && !_activeHintInteractable.IsHintEffectActive)
            {
                _activeHintInteractable.SetHintEffectActive(true);
            }
        }

        private FarmInteractable ResolveInteractableForKind(GuideTargetKind kind)
        {
            if (kind == GuideTargetKind.None) return null;

            GuideTargetKind resolved = kind == GuideTargetKind.NextTask ? ResolveNextTaskGuideKind() : kind;
            if (resolved == GuideTargetKind.WateringCan && HasWateringCan) resolved = GuideTargetKind.FlowerPatch;
            else if (resolved == GuideTargetKind.SeedBag && HasSeedBag) resolved = GuideTargetKind.FlowerPatch;
            else if (resolved == GuideTargetKind.SeedBag && TaskSowPatchDone && !TaskBloomPatchDone)
            {
                resolved = HasWateringCan ? GuideTargetKind.FlowerPatch : GuideTargetKind.WateringCan;
            }

            switch (resolved)
            {
                case GuideTargetKind.SeedBag:
                    return seedBagTransform != null ? seedBagTransform.GetComponent<FarmInteractable>() : null;
                case GuideTargetKind.WateringCan:
                    return wateringCanTransform != null ? wateringCanTransform.GetComponent<FarmInteractable>() : null;
                case GuideTargetKind.FlowerPatch:
                    return flowerPatchTransform != null ? flowerPatchTransform.GetComponent<FarmInteractable>() : null;
                case GuideTargetKind.NearestApple:
                    Vector3 p = playerTransform != null ? playerTransform.position : Vector3.zero;
                    return FindNearestUnpickedApple(p);
                case GuideTargetKind.FruitBasket:
                    return fruitBasket;
                case GuideTargetKind.Windmill:
                    return windmillTransform != null ? windmillTransform.GetComponent<FarmInteractable>() : null;
                case GuideTargetKind.SortingStation:
                    return ResolveBestSortingHintInteractable();
                default:
                    return null;
            }
        }

        private FarmInteractable ResolveBestSortingHintInteractable()
        {
            if (TaskSortProduceDone) return null;
            FarmInteractable[] all = FindObjectsByType<FarmInteractable>();

            // 如果小奥手里已经抱着一颗果蔬，直接点亮对应正确颜色的分类篮
            if (HasSortingProduce)
            {
                ProduceColorCategory targetCat = HeldSortingProduce.produceCategory;
                for (int i = 0; i < all.Length; i++)
                {
                    FarmInteractable item = all[i];
                    if (item != null && item.propMode == FarmPropMode.SortingBasket && item.produceCategory == targetCat && item.CanInteract)
                    {
                        return item;
                    }
                }
            }

            // 否则点亮距离最近的未整理果蔬
            Vector3 refPos = playerTransform != null ? playerTransform.position : Vector3.zero;
            FarmInteractable bestProduce = null;
            float bestSqr = float.MaxValue;
            for (int i = 0; i < all.Length; i++)
            {
                FarmInteractable item = all[i];
                if (item != null && item.propMode == FarmPropMode.SortableProduce && item.CanInteract)
                {
                    float sqr = (item.transform.position - refPos).sqrMagnitude;
                    if (sqr < bestSqr)
                    {
                        bestSqr = sqr;
                        bestProduce = item;
                    }
                }
            }
            return bestProduce;
        }

        private void ClearActiveHintsAndResetIdleTimer()
        {
            _lastInteractionTime = Time.time;
            _idleHintAnnounced = false;
            _aliExplicitHintKind = GuideTargetKind.None;
            _aliExplicitHintUntil = 0f;
            if (_activeHintInteractable != null)
            {
                _activeHintInteractable.SetHintEffectActive(false);
                _activeHintInteractable = null;
            }
        }

        /// <summary>
        /// 当小狸通过语音/文字主动提示某个交互目标时，点亮对应物体的呼吸发光与光环特效。
        /// </summary>
        public void TriggerHintFromAliReply(string aliReplyText, GuideTargetKind explicitKind = GuideTargetKind.None)
        {
            GuideTargetKind kind = explicitKind;
            if (kind == GuideTargetKind.None && !string.IsNullOrWhiteSpace(aliReplyText))
            {
                if (ContainsAny(aliReplyText, "种子袋", "花种子", "撒种", "播种")) kind = GuideTargetKind.SeedBag;
                else if (ContainsAny(aliReplyText, "小水壶", "水壶", "浇水", "浇花")) kind = GuideTargetKind.WateringCan;
                else if (ContainsAny(aliReplyText, "花田", "花圃", "鲜花")) kind = GuideTargetKind.FlowerPatch;
                else if (ContainsAny(aliReplyText, "红苹果", "苹果", "果树", "摘果")) kind = GuideTargetKind.NearestApple;
                else if (ContainsAny(aliReplyText, "果篮", "篮子")) kind = GuideTargetKind.FruitBasket;
                else if (ContainsAny(aliReplyText, "大风车", "风车")) kind = GuideTargetKind.Windmill;
                else if (ContainsAny(aliReplyText, "分类台", "果蔬分类", "颜色分类", "红彩椒", "香蕉", "橙子")) kind = GuideTargetKind.SortingStation;
            }

            if (kind == GuideTargetKind.None) return;

            _aliExplicitHintKind = kind;
            _aliExplicitHintUntil = Time.time + 18f;
            _lastInteractionTime = Time.time;
            UpdateOnDemandInteractableHints();
        }

        private void UpdateButterflies()
        {
            bool anyCuriousNow = false;
            for (int k = 0; k < _butterflyStates.Count; k++)
            {
                if (_butterflyStates[k] == 1 || _butterflyStates[k] == 2)
                {
                    anyCuriousNow = true;
                    break;
                }
            }

            float dt = Time.deltaTime;
            for (int i = 0; i < flutteringButterflies.Count && i < _butterflyCenters.Count; i++)
            {
                Transform bf = flutteringButterflies[i];
                if (bf == null) continue;

                int state = i < _butterflyStates.Count ? _butterflyStates[i] : 0;
                bool excited = state == 1 || state == 2;

                float flapFreq = (12.5f + (i % 3) * 1.5f) * (excited ? 1.38f : 1f);
                float flapWave = Mathf.Sin(Time.time * flapFreq + i * 2.1f);
                float flapDeg = flapWave * (excited ? 45f : 38f) - 4f;

                Transform lw = i < _butterflyLeftWings.Count ? _butterflyLeftWings[i] : null;
                Transform rw = i < _butterflyRightWings.Count ? _butterflyRightWings[i] : null;
                if (lw != null) lw.localRotation = Quaternion.Euler(0f, 0f, -flapDeg);
                if (rw != null) rw.localRotation = Quaternion.Euler(0f, 0f, flapDeg);

                if (i < _butterflySparkleSystems.Count && _butterflySparkleSystems[i] != null)
                {
                    var em = _butterflySparkleSystems[i].emission;
                    em.rateOverTime = excited ? 28f : 16f;
                }

                float speed = 0.68f + i * 0.10f;
                float t = Time.time * speed + i * 1.6f;
                float rx = 1.45f + (i % 2) * 0.45f;
                float rz = 0.75f + (i % 2) * 0.25f;
                float liftPulse = -flapWave * 0.035f;

                Vector3 patrolPos = _butterflyCenters[i] + new Vector3(
                    Mathf.Sin(t) * rx,
                    Mathf.Sin(t * 2.1f) * 0.22f + liftPulse,
                    Mathf.Sin(t * 2f) * rz);

                Vector3 nextPos = patrolPos;

                if (playerTransform != null && i < _butterflyStates.Count)
                {
                    Vector3 playerPos = playerTransform.position;
                    Vector3 flatToPlayer = new Vector3(bf.position.x - playerPos.x, 0f, bf.position.z - playerPos.z);
                    float distToPlayer = flatToPlayer.magnitude;

                    if (state == 0)
                    {
                        // 小奥走近且该蝴蝶不在冷却期、当前无其他蝴蝶正在亲近小奥时，触发「好奇飞近绕半圈」
                        if (!anyCuriousNow && distToPlayer < 2.85f && Time.time >= _butterflyCooldownUntil[i])
                        {
                            _butterflyStates[i] = 1;
                            _butterflyStateTimers[i] = 0f;
                            _butterflyTransitionStartPos[i] = bf.position;
                            _butterflyOrbitStartAngle[i] = Mathf.Atan2(flatToPlayer.z, flatToPlayer.x);
                            _butterflyOrbitDir[i] = (UnityEngine.Random.value > 0.5f) ? 1f : -1f;
                            anyCuriousNow = true;

                            if (Time.time - _lastButterflyGreetingAt > 24f)
                            {
                                _lastButterflyGreetingAt = Time.time;
                                PlaySfx(_pickClip);
                            }
                        }
                    }
                    else if (state == 1)
                    {
                        // 阶段 1：轻快飞近小奥肩头上方弧线起点（0.72s）
                        _butterflyStateTimers[i] += dt;
                        float u = Mathf.Clamp01(_butterflyStateTimers[i] / 0.72f);
                        float ease = 1f - Mathf.Pow(1f - u, 3f);
                        float orbitRadius = 1.08f;
                        float ang = _butterflyOrbitStartAngle[i];
                        Vector3 entryPos = playerPos + new Vector3(
                            Mathf.Cos(ang) * orbitRadius,
                            1.56f + Mathf.Sin(u * Mathf.PI) * 0.16f + liftPulse,
                            Mathf.Sin(ang) * orbitRadius);
                        nextPos = Vector3.Lerp(_butterflyTransitionStartPos[i], entryPos, ease);

                        if (u >= 1f)
                        {
                            _butterflyStates[i] = 2;
                            _butterflyStateTimers[i] = 0f;
                        }
                    }
                    else if (state == 2)
                    {
                        // 阶段 2：绕着小奥温柔划半圈+（约 210° 弧线，时长 2.15s）
                        _butterflyStateTimers[i] += dt;
                        float u = Mathf.Clamp01(_butterflyStateTimers[i] / 2.15f);
                        float sweepRad = Mathf.Deg2Rad * 210f * _butterflyOrbitDir[i] * u;
                        float ang = _butterflyOrbitStartAngle[i] + sweepRad;
                        float orbitRadius = Mathf.Lerp(1.08f, 1.24f, u);
                        float bobY = 1.56f + Mathf.Sin(u * Mathf.PI * 2f) * 0.18f + liftPulse;
                        nextPos = playerPos + new Vector3(
                            Mathf.Cos(ang) * orbitRadius,
                            bobY,
                            Mathf.Sin(ang) * orbitRadius);

                        if (u >= 1f)
                        {
                            _butterflyStates[i] = 3;
                            _butterflyStateTimers[i] = 0f;
                            _butterflyTransitionStartPos[i] = nextPos;
                            _butterflyCooldownUntil[i] = Time.time + 14f;
                        }
                    }
                    else if (state == 3)
                    {
                        // 阶段 3：轻盈飞回原本的花丛巡游轨迹（1.35s）
                        _butterflyStateTimers[i] += dt;
                        float u = Mathf.Clamp01(_butterflyStateTimers[i] / 1.35f);
                        float ease = u * u * (3f - 2f * u);
                        Vector3 arcPos = Vector3.Lerp(_butterflyTransitionStartPos[i], patrolPos, ease);
                        arcPos.y += Mathf.Sin(u * Mathf.PI) * 0.32f;
                        nextPos = arcPos;

                        if (u >= 1f)
                        {
                            _butterflyStates[i] = 0;
                            _butterflyStateTimers[i] = 0f;
                        }
                    }
                }

                Vector3 delta = nextPos - bf.position;
                Vector3 horiz = new Vector3(delta.x, 0f, delta.z);
                bf.position = nextPos;
                if (horiz.sqrMagnitude > 0.00001f)
                {
                    Quaternion lookRot = Quaternion.LookRotation(horiz.normalized, Vector3.up);
                    float pitchTilt = Mathf.Clamp(-delta.y * 28f, -14f, 14f);
                    bf.rotation = Quaternion.Slerp(bf.rotation, lookRot * Quaternion.Euler(pitchTilt, 0f, 0f), dt * (excited ? 8f : 5f));
                }
            }
        }

        private void UpdateWindmillBlades()
        {
            float dt = Time.deltaTime;
            for (int i = 0; i < spinningWindmillBlades.Count; i++)
            {
                Transform blade = spinningWindmillBlades[i];
                if (blade == null) continue;

                while (_windmillBoostSpeeds.Count <= i) _windmillBoostSpeeds.Add(0f);

                // 基础柔和微风转速 + 互动加速衰减
                float baseSpeed = 46f + (i % 3) * 9f;
                float boost = _windmillBoostSpeeds[i];
                if (boost > 0f)
                {
                    boost = Mathf.MoveTowards(boost, 0f, dt * 115f);
                    _windmillBoostSpeeds[i] = boost;
                }

                // 大风车.fbx 风叶在 Y-Z 平面、旋转轴为局部 X 轴（Vector3.right）
                blade.Rotate(Vector3.right, (baseSpeed + boost) * dt, Space.Self);
            }
        }

        public void NotifyPlayerAskedHelp()
        {
            CurrentStageHelpCount++;
            TotalHelpCount++;
            OnTaskStateChanged?.Invoke();
        }

        public void NotifyBonusInteraction(string toastMessage)
        {
            _stageInteractions++;
            _lastInteractionTime = Time.time;
            _idleHintAnnounced = false;
            if (!string.IsNullOrEmpty(toastMessage))
            {
                OnSystemToast?.Invoke(toastMessage);
            }
        }

        public void NotifyGreetedAli()
        {
            if (TaskGreetDone) return;

            TaskGreetDone = true;
            _stageInteractions++;
            ClearActiveHintsAndResetIdleTimer();
            RecordCompletedTask("greet_ali", "向小伙伴阿狸打招呼");
            PlaySfx(_successClip);
            aliCompanion?.PlayHappyHop();

            OnSystemToast?.Invoke(AllTasksCompleted
                ? "太棒了！今日农场康复任务全部完成，阿狸为你鼓掌！"
                : "任务 1 完成！接下来去花田入口旁拿起花种子袋，给右侧花田播种吧～");
            OnTaskStateChanged?.Invoke();
        }

        public void NotifySeedBagPicked(FarmInteractable bag)
        {
            HeldSeedBag = bag;
            _stageInteractions++;
            ClearActiveHintsAndResetIdleTimer();
            aliCompanion?.StopGuiding(true);
            aliCompanion?.PlayHappyHop();
            OnSystemToast?.Invoke("小奥拿起了花种子袋！快走到右边栅栏花田口按 E 撒下花种子吧～");
            OnTaskStateChanged?.Invoke();
        }

        public void NotifyFlowerPatchSeeded()
        {
            _stageInteractions++;
            ClearActiveHintsAndResetIdleTimer();
            aliCompanion?.StopGuiding(true);
            if (!TaskSowPatchDone)
            {
                TaskSowPatchDone = true;
                RecordCompletedTask("sow_flower_field", "拿种子袋在右侧花田完成播种");
                PlaySfx(_successClip);
                aliCompanion?.PlayHappyHop();

                string nextHint = HasWateringCan
                    ? "任务 2 完成！小芽冒出来啦，再按一次 E 用手里的小水壶浇水，花就会盛开哦！"
                    : "任务 2 完成！花种子播进沃土冒出小芽啦！快去入口旁按 E 拿起小水壶来浇水吧！";
                OnSystemToast?.Invoke(AllTasksCompleted
                    ? "太棒了！今日农场康复任务全部完成！"
                    : nextHint);
            }
            OnTaskStateChanged?.Invoke();
        }

        public void NotifyWateringCanPicked(FarmInteractable can)
        {
            HeldWateringCan = can;
            _stageInteractions++;
            ClearActiveHintsAndResetIdleTimer();
            aliCompanion?.StopGuiding(true);
            aliCompanion?.PlayHappyHop();

            string msg = TaskSowPatchDone
                ? "小奥拿起了小水壶！快走到右侧栅栏花田按 E 浇水，看满园鲜花盛开吧！"
                : "小奥拿起了小水壶！记得先拿种子袋往花田里播种，再用水壶浇水就会开花哦～";
            OnSystemToast?.Invoke(msg);
            OnTaskStateChanged?.Invoke();
        }

        public void NotifyFlowerPatchBloomed()
        {
            _stageInteractions++;
            ClearActiveHintsAndResetIdleTimer();
            aliCompanion?.StopGuiding(true);
            if (!TaskBloomPatchDone)
            {
                TaskBloomPatchDone = true;
                RecordCompletedTask("water_bloom_field", "提水壶浇灌花田让鲜花盛开");
                PlaySfx(_successClip);
                aliCompanion?.PlayHappyHop();

                OnSystemToast?.Invoke(AllTasksCompleted
                    ? "太棒了！今日农场康复任务全部完成，阳光花田开满鲜花啦！"
                    : "任务 3 完成！哗啦啦～整片花田 72 朵娇俏鲜花全部盛开啦，太美了！");
            }
            OnTaskStateChanged?.Invoke();
        }

        public void NotifyApplePicked()
        {
            ApplesInBag++;
            _stageInteractions++;
            ClearActiveHintsAndResetIdleTimer();
            aliCompanion?.StopGuiding(true);
            PlaySfx(_pickClip);

            if (!TaskPickDone && TotalPickedApples >= targetAppleCount)
            {
                TaskPickDone = true;
                RecordCompletedTask("pick_apples", $"采摘 {targetAppleCount} 个成熟红苹果");
                PlaySfx(_successClip);
                aliCompanion?.PlayHappyHop();

                OnSystemToast?.Invoke(AllTasksCompleted
                    ? "恭喜！今日农场康复任务全部完成！"
                    : "任务 4 完成！红苹果摘够啦，快放到阿狸身旁的果篮里吧！");
            }
            else if (!TaskPickDone)
            {
                OnSystemToast?.Invoke($"采摘成功！红苹果进度：{TotalPickedApples}/{targetAppleCount}");
            }
            else
            {
                OnSystemToast?.Invoke($"又多摘了 1 个红苹果！（背包共 {ApplesInBag} 个）");
            }

            OnTaskStateChanged?.Invoke();
        }

        public int NotifyDeliverApplesToBasket()
        {
            if (ApplesInBag <= 0) return ApplesDelivered;

            ApplesDelivered += ApplesInBag;
            ApplesInBag = 0;
            _stageInteractions++;
            ClearActiveHintsAndResetIdleTimer();
            aliCompanion?.StopGuiding(true);
            PlaySfx(_pickClip);

            if (!TaskDeliverDone && ApplesDelivered >= targetAppleCount)
            {
                TaskDeliverDone = true;
                RecordCompletedTask("deliver_basket", "将红苹果放进果篮分享给阿狸");
                PlaySfx(_successClip);
                aliCompanion?.PlayHappyHop();

                OnSystemToast?.Invoke(AllTasksCompleted
                    ? "恭喜！今日农场康复任务全部完成，阿狸为你鼓掌！"
                    : "任务 5 完成！果篮装满红苹果啦，阿狸好开心！");
            }
            else if (!TaskDeliverDone)
            {
                int need = Mathf.Max(0, targetAppleCount - ApplesDelivered);
                OnSystemToast?.Invoke($"已放进果篮 {ApplesDelivered}/{targetAppleCount} 个，再去树下摘 {need} 个吧！");
            }
            else
            {
                OnSystemToast?.Invoke($"果篮里现在共有 {ApplesDelivered} 个红苹果，好丰盛呀！");
            }

            OnTaskStateChanged?.Invoke();
            return ApplesDelivered;
        }

        public void NotifyWindmillSpun(Transform boostedBlade = null)
        {
            _stageInteractions++;
            ClearActiveHintsAndResetIdleTimer();
            aliCompanion?.StopGuiding(true);
            aliCompanion?.PlayHappyHop();

            // 为被互动的大风车风叶施加 320°/s 加速，若未指定则全部微加速
            bool matched = false;
            for (int i = 0; i < spinningWindmillBlades.Count; i++)
            {
                while (_windmillBoostSpeeds.Count <= i) _windmillBoostSpeeds.Add(0f);
                if (boostedBlade != null && spinningWindmillBlades[i] == boostedBlade)
                {
                    _windmillBoostSpeeds[i] = 320f;
                    matched = true;
                }
            }
            if (!matched && _windmillBoostSpeeds.Count > 0)
            {
                _windmillBoostSpeeds[0] = 320f;
            }

            if (!TaskWindmillDone)
            {
                TaskWindmillDone = true;
                RecordCompletedTask("spin_windmill", "加速转动果园入口的大风车");
                PlaySfx(_successClip);

                OnSystemToast?.Invoke(AllTasksCompleted
                    ? "恭喜！今日农场康复任务全部完成，你真是个了不起的小农夫！"
                    : "任务 6 完成！大风车的风叶呼呼地加速转起来啦，微风真舒服！");
                OnTaskStateChanged?.Invoke();
            }
            else
            {
                OnSystemToast?.Invoke("呼呼呼～大风车风叶又欢快地加速转了一大圈！");
            }
        }

        public void NotifySortingProducePicked(FarmInteractable produce)
        {
            HeldSortingProduce = produce;
            _stageInteractions++;
            ClearActiveHintsAndResetIdleTimer();
            aliCompanion?.StopGuiding(true);
            aliCompanion?.PlayHappyHop();

            string colorHint = produce.produceCategory == ProduceColorCategory.Red ? "红彤彤的" : "黄澄澄的";
            OnSystemToast?.Invoke($"抱起了{colorHint}「{produce.produceDisplayName}」！看看旁边哪个颜色的果蔬篮最适合它呢？");
            OnTaskStateChanged?.Invoke();
        }

        public void NotifySortingProducePlaced(FarmInteractable produce, FarmInteractable basket, bool isCorrect)
        {
            _stageInteractions++;
            ClearActiveHintsAndResetIdleTimer();
            aliCompanion?.StopGuiding(true);

            string playerName = RehabDataManager.Instance != null ? RehabDataManager.Instance.ActiveNickname : "小奥";

            if (isCorrect)
            {
                HeldSortingProduce = null;
                SortedProduceCount++;
                if (_mistakenProduces.Contains(produce))
                {
                    SortingSelfCorrectionCount++;
                    _mistakenProduces.Remove(produce);
                }

                aliCompanion?.PlayHappyHop();

                if (IsTaskEnabled("sort_produce") && !TaskSortProduceDone && SortedProduceCount >= targetSortCount)
                {
                    TaskSortProduceDone = true;
                    float duration = Mathf.Max(0.5f, Time.time - _lastMilestoneTime);
                    RehabDataManager.Instance?.RecordTaskCompletion(
                        "sort_produce",
                        "在东侧分类台按颜色整理果蔬",
                        CurrentStageHelpCount,
                        _stageInteractions,
                        duration,
                        SortingMistakeCount,
                        SortingSelfCorrectionCount);
                    CurrentStageHelpCount = 0;
                    _stageInteractions = 0;
                    _lastMilestoneTime = Time.time;

                    PlaySfx(_successClip);
                    string praise = AllTasksCompleted
                        ? $"太棒啦{playerName}！所有果蔬都整整齐齐按颜色分好啦，今天农场任务全都完成啦！"
                        : $"好厉害呀{playerName}！全部果蔬都按颜色整理进篮子啦，你的小眼睛真敏锐！";
                    _voiceChatController?.PresentAliAmbientLine(praise, true, "sort_complete");
                    OnSystemToast?.Invoke(AllTasksCompleted
                        ? "恭喜！今日农场康复任务全部完成，你真是个细心又棒的小园丁！"
                        : "任务 7 完成！所有果蔬都按颜色整整齐齐分进篮子啦！");
                }
                else
                {
                    OnSystemToast?.Invoke($"放对啦！「{produce.produceDisplayName}」住进了【{basket.basketDisplayName}】（{SortedProduceCount}/{targetSortCount}）");
                }
            }
            else
            {
                // 温和纠错：不扣分、不批评，给出温暖的颜色线索并记录分错次数以便后续统计自我纠正
                SortingMistakeCount++;
                _mistakenProduces.Add(produce);

                string desiredBasketName = produce.produceCategory == ProduceColorCategory.Red ? "红色果蔬篮" : "黄橙果蔬篮";
                string colorAdj = produce.produceCategory == ProduceColorCategory.Red ? "红彤彤的" : "黄澄澄的";
                string gentleLine = $"没关系呀{playerName}，你看这个「{produce.produceDisplayName}」{colorAdj}，好像更喜欢旁边的{desiredBasketName}哦，我们试试放那边吧！";
                _voiceChatController?.PresentAliAmbientLine(gentleLine, true, "sort_gentle_hint");
                OnSystemToast?.Invoke($"轻轻试一下：这个「{produce.produceDisplayName}」{colorAdj}，更适合放进【{desiredBasketName}】哦～");
            }

            OnTaskStateChanged?.Invoke();
        }

        public void NotifyScenicCurioInteracted(ScenicCurioKind kind, string displayName)
        {
            CurioExploredCount++;
            _lastInteractionTime = Time.time;
            _idleHintAnnounced = false;
        }

        public void RestartAllTasks()
        {
            TaskGreetDone = false;
            TaskSowPatchDone = false;
            TaskBloomPatchDone = false;
            TaskPickDone = false;
            TaskDeliverDone = false;
            TaskWindmillDone = false;
            TaskSortProduceDone = false;

            HeldSeedBag = null;
            HeldWateringCan = null;
            HeldSortingProduce = null;
            ApplesInBag = 0;
            ApplesDelivered = 0;
            SortedProduceCount = 0;
            SortingMistakeCount = 0;
            SortingSelfCorrectionCount = 0;
            CurioExploredCount = 0;
            _mistakenProduces.Clear();
            CurrentStageHelpCount = 0;
            _stageInteractions = 0;
            _sessionStartTime = Time.time;
            _lastMilestoneTime = Time.time;
            ClearActiveHintsAndResetIdleTimer();

            for (int i = 0; i < _windmillBoostSpeeds.Count; i++) _windmillBoostSpeeds[i] = 0f;
            for (int i = 0; i < _butterflyStates.Count; i++)
            {
                _butterflyStates[i] = 0;
                _butterflyStateTimers[i] = 0f;
                _butterflyCooldownUntil[i] = 0f;
            }

            AppleItem[] apples = FindObjectsByType<AppleItem>(FindObjectsInactive.Include);
            for (int i = 0; i < apples.Length; i++)
            {
                apples[i].ResetApple();
            }

            FarmInteractable[] props = FindObjectsByType<FarmInteractable>(FindObjectsInactive.Include);
            for (int i = 0; i < props.Length; i++)
            {
                if (props[i] != null && props[i].propMode != FarmPropMode.Default)
                {
                    props[i].ResetProp();
                }
            }

            fruitBasket?.ResetBasket();
            aliCompanion?.ResetPositionToHome();
            OnSystemToast?.Invoke("已重新开始农场体验！可以按住 V 跟阿狸打招呼，或去拿种子袋播种哦～");
            OnTaskStateChanged?.Invoke();
        }

        private void RecordCompletedTask(string taskCode, string taskName)
        {
            if (!IsTaskEnabled(taskCode)) return;
            float duration = Mathf.Max(0.5f, Time.time - _lastMilestoneTime);
            RehabDataManager.Instance?.RecordTaskCompletion(
                taskCode, taskName, CurrentStageHelpCount, _stageInteractions, duration);

            CurrentStageHelpCount = 0;
            _stageInteractions = 0;
            _lastMilestoneTime = Time.time;
        }

        private void PlaySfx(AudioClip clip)
        {
            if (sfxAudioSource != null && clip != null)
            {
                sfxAudioSource.PlayOneShot(clip, 0.75f);
            }
        }

        public string GetCurrentTaskShortTitle()
        {
            if (AllTasksCompleted)
            {
                return "今日农场小任务已全部完成！可以继续跟阿狸自由探索和聊天～";
            }
            if (IsTaskEnabled(AllTaskCodes[0]) && !TaskGreetDone) return "任务 1：按住 V 键向阿狸打招呼";
            if (IsTaskEnabled(AllTaskCodes[1]) && !TaskSowPatchDone) return HasSeedBag ? "任务 2：提着种子袋去右侧花田按 E 播种" : "任务 2：去花田入口旁按 E 拿起花种子袋";
            if (CurrentStage == FarmTaskStage.WaterAndBloomField && !TaskSowPatchDone) return "浇水准备：先拿种子袋给花田播种";
            if (CurrentStage == FarmTaskStage.DeliverToBasket && !TaskPickDone) return $"分享准备：先采摘 {targetAppleCount} 个苹果";
            if (IsTaskEnabled(AllTaskCodes[2]) && !TaskBloomPatchDone) return HasWateringCan ? "任务 3：提着水壶去右侧花田按 E 浇水开花" : "任务 3：去花田入口旁按 E 拿起小水壶";
            if (IsTaskEnabled(AllTaskCodes[3]) && !TaskPickDone) return $"任务 4：去果树下按 E 采摘红苹果（{Mathf.Min(TotalPickedApples, targetAppleCount)}/{targetAppleCount}）";
            if (IsTaskEnabled(AllTaskCodes[4]) && !TaskDeliverDone) return $"任务 5：把红苹果放进阿狸身旁的果篮（{Mathf.Min(ApplesDelivered, targetAppleCount)}/{targetAppleCount}）";
            if (IsTaskEnabled(AllTaskCodes[5]) && !TaskWindmillDone) return "任务 6：去果园入口按 E 加速转动大风车";
            return HasSortingProduce
                ? $"任务 7：把手里「{HeldSortingProduce.produceDisplayName}」放进对应颜色果蔬篮（{SortedProduceCount}/{targetSortCount}）"
                : $"任务 7：去东侧草地分类台按颜色整理果蔬（{SortedProduceCount}/{targetSortCount}）";
        }

        public string GetLiveContextForAI()
        {
            StringBuilder sb = new StringBuilder();
            sb.AppendLine($"总任务完成进度：{CompletedTaskCount}/{EnabledTaskCount}");
            if (IsTaskEnabled(AllTaskCodes[0])) sb.AppendLine($"- 任务1（向阿狸打招呼）：{(TaskGreetDone ? "已完成" : "未完成")}");
            if (IsTaskEnabled(AllTaskCodes[1])) sb.AppendLine($"- 任务2（拿种子袋给右侧花田播种）：{(TaskSowPatchDone ? "已完成，已播好种子" : (HasSeedBag ? "进行中，已拿到种子袋，待去花田按E播种" : "未完成，需先拿种子袋"))}");
            if (IsTaskEnabled(AllTaskCodes[2])) sb.AppendLine($"- 任务3（拿水壶浇水让花田盛开）：{(TaskBloomPatchDone ? "已完成，满园鲜花盛开" : (HasWateringCan ? "进行中，已拿到水壶，待去花田按E浇水" : "未完成，需拿水壶给播好种的花田浇水"))}");
            if (IsTaskEnabled(AllTaskCodes[3])) sb.AppendLine($"- 任务4（采摘{targetAppleCount}个红苹果）：{(TaskPickDone ? "已完成" : $"进行中，已采 {TotalPickedApples}/{targetAppleCount}")}");
            if (IsTaskEnabled(AllTaskCodes[4])) sb.AppendLine($"- 任务5（把红苹果放进果篮）：{(TaskDeliverDone ? "已完成" : $"进行中，已放入 {ApplesDelivered}/{targetAppleCount}")}");
            if (IsTaskEnabled(AllTaskCodes[5])) sb.AppendLine($"- 任务6（加速转动果园入口大风车）：{(TaskWindmillDone ? "已完成" : "未完成")}");
            if (IsTaskEnabled(AllTaskCodes[6])) sb.AppendLine($"- 任务7（东侧分类台按颜色整理{targetSortCount}颗果蔬）：{(TaskSortProduceDone ? "已完成" : $"进行中，已整理 {SortedProduceCount}/{targetSortCount}" + (HasSortingProduce ? $"，手里正抱着「{HeldSortingProduce.produceDisplayName}」" : ""))}");
            sb.AppendLine($"当前建议下一步：{GetCurrentTaskShortTitle()}");
            sb.AppendLine($"背包红苹果：{ApplesInBag}，果篮红苹果：{ApplesDelivered}，已分类果蔬：{SortedProduceCount}/{targetSortCount}，累计求助：{TotalHelpCount}次，已体验：{Mathf.RoundToInt(Time.time - _sessionStartTime)}秒");

            if (playerTransform != null)
            {
                Vector3 p = playerTransform.position;
                if (aliCompanion != null) sb.AppendLine($"阿狸位置：{DescribeRelativeDirection(p, aliCompanion.transform.position)}");
                if (!HasSeedBag && !TaskSowPatchDone && seedBagTransform != null) sb.AppendLine($"花种子袋位置：{DescribeRelativeDirection(p, seedBagTransform.position)}");
                if (!HasWateringCan && wateringCanTransform != null) sb.AppendLine($"小水壶位置：{DescribeRelativeDirection(p, wateringCanTransform.position)}");
                if (flowerPatchTransform != null) sb.AppendLine($"右侧栅栏花田位置：{DescribeRelativeDirection(p, flowerPatchTransform.position)}");
                if (fruitBasket != null) sb.AppendLine($"收获果篮位置：{DescribeRelativeDirection(p, fruitBasket.transform.position)}");
                if (windmillTransform != null) sb.AppendLine($"果园大风车位置：{DescribeRelativeDirection(p, windmillTransform.position)}");
                if (sortingStationTransform != null) sb.AppendLine($"东侧果蔬颜色分类台位置：{DescribeRelativeDirection(p, sortingStationTransform.position)}");

                AppleItem nearest = FindNearestUnpickedApple(p);
                if (nearest != null) sb.AppendLine($"最近的一颗未采摘红苹果位置：{DescribeRelativeDirection(p, nearest.transform.position)}");
            }

            return sb.ToString();
        }

        /// <summary>
        /// 解析玩家口语中是否询问了某个交互点位置或请求小狸带路（支持语音转文字、打字与快捷求助）。
        /// </summary>
        public bool TryParseGuideIntent(string userText, out GuideTargetKind kind)
        {
            kind = GuideTargetKind.None;
            if (string.IsNullOrWhiteSpace(userText)) return false;

            string t = userText.Trim();
            bool hasLocationOrLeadCue =
                ContainsAny(t, "哪", "找", "带", "怎么走", "怎么去", "在哪", "位置", "去哪", "看不见", "找不到", "拿", "去", "指引", "领路", "帮");

            // 1. 优先匹配具体交互物体关键词
            if (ContainsAny(t, "水壶", "浇水壶", "洒水壶", "喷壶"))
            {
                if (hasLocationOrLeadCue || ContainsAny(t, "浇水", "浇花", "给花", "需要", "要"))
                {
                    kind = GuideTargetKind.WateringCan;
                    return true;
                }
            }
            if (ContainsAny(t, "种子袋", "花种子", "种子", "菜籽", "花籽", "袋子"))
            {
                if (hasLocationOrLeadCue || ContainsAny(t, "播种", "撒种", "种花", "要"))
                {
                    kind = GuideTargetKind.SeedBag;
                    return true;
                }
            }
            if (ContainsAny(t, "花田", "花圃", "花丛", "花园", "种花", "浇花", "播种", "浇水", "沃土"))
            {
                if (hasLocationOrLeadCue)
                {
                    kind = GuideTargetKind.FlowerPatch;
                    return true;
                }
            }
            if (ContainsAny(t, "果篮", "篮子", "果筐", "筐子", "放苹果", "放果子", "交苹果"))
            {
                if (hasLocationOrLeadCue || ContainsAny(t, "放", "装"))
                {
                    kind = GuideTargetKind.FruitBasket;
                    return true;
                }
            }
            if (ContainsAny(t, "苹果", "果树", "果子", "摘果", "采摘"))
            {
                if (hasLocationOrLeadCue || ContainsAny(t, "摘", "采"))
                {
                    kind = GuideTargetKind.NearestApple;
                    return true;
                }
            }
            if (ContainsAny(t, "风车"))
            {
                if (hasLocationOrLeadCue || ContainsAny(t, "转", "加速"))
                {
                    kind = GuideTargetKind.Windmill;
                    return true;
                }
            }
            if (ContainsAny(t, "分类台", "果蔬分类", "分类", "香蕉", "橙子", "彩椒", "蔬菜", "颜色篮"))
            {
                if (hasLocationOrLeadCue || ContainsAny(t, "整理", "分", "放", "水果"))
                {
                    kind = GuideTargetKind.SortingStation;
                    return true;
                }
            }

            // 2. 泛化迷茫/求带路意图（如“不知道做什么了”“带我去吧”“下一步干什么”）
            if (ContainsAny(t, "带我去", "带我走", "带路", "领我去", "不知道干什么", "不知道做什么", "不知道该做什么", "下一步", "帮帮我", "去哪里", "干什么"))
            {
                kind = GuideTargetKind.NextTask;
                return true;
            }

            return false;
        }

        /// <summary>
        /// 解析 DeepSeek 返回的领路指令标签（如 watering_can / seed_bag / flower_patch / apple / basket / windmill / next）。
        /// </summary>
        public static GuideTargetKind ParseGuideTagName(string tagValue)
        {
            if (string.IsNullOrWhiteSpace(tagValue)) return GuideTargetKind.None;
            switch (tagValue.Trim().ToLowerInvariant())
            {
                case "watering_can":
                case "wateringcan":
                case "water":
                    return GuideTargetKind.WateringCan;
                case "seed_bag":
                case "seedbag":
                case "seed":
                    return GuideTargetKind.SeedBag;
                case "flower_patch":
                case "flowerpatch":
                case "flower":
                    return GuideTargetKind.FlowerPatch;
                case "apple":
                case "apples":
                case "nearest_apple":
                    return GuideTargetKind.NearestApple;
                case "basket":
                case "fruit_basket":
                case "fruitbasket":
                    return GuideTargetKind.FruitBasket;
                case "windmill":
                    return GuideTargetKind.Windmill;
                case "sorting_station":
                case "sortingstation":
                case "sorting":
                case "sort":
                case "produce":
                    return GuideTargetKind.SortingStation;
                case "next":
                case "next_task":
                    return GuideTargetKind.NextTask;
                default:
                    return GuideTargetKind.None;
            }
        }

        /// <summary>
        /// 启动小狸 3D 领路前往指定交互点（自动处理已拿在手里/已完成等边缘情况，并返回适配离线语音的引导话术）。
        /// </summary>
        public bool TryStartAliGuide(GuideTargetKind requestedKind, out string offlineLeadReply)
        {
            offlineLeadReply = null;
            if (requestedKind == GuideTargetKind.None || aliCompanion == null) return false;

            Vector3 playerPos = playerTransform != null ? playerTransform.position : Vector3.zero;
            GuideTargetKind resolved = requestedKind == GuideTargetKind.NextTask
                ? ResolveNextTaskGuideKind()
                : requestedKind;

            // 智能处理“已经在手里”的情况，直接顺畅带去真正需要操作的目的地
            if (resolved == GuideTargetKind.WateringCan && HasWateringCan)
            {
                resolved = GuideTargetKind.FlowerPatch;
            }
            else if (resolved == GuideTargetKind.SeedBag && HasSeedBag)
            {
                resolved = GuideTargetKind.FlowerPatch;
            }
            else if (resolved == GuideTargetKind.SeedBag && TaskSowPatchDone && !TaskBloomPatchDone)
            {
                resolved = HasWateringCan ? GuideTargetKind.FlowerPatch : GuideTargetKind.WateringCan;
            }

            // 小狸出发带路时，同步为该目的地物体点亮明显的呼吸光环与星尘特效
            _aliExplicitHintKind = resolved;
            _aliExplicitHintUntil = Time.time + 30f;
            _lastInteractionTime = Time.time;
            UpdateOnDemandInteractableHints();

            switch (resolved)
            {
                case GuideTargetKind.WateringCan:
                    if (wateringCanTransform != null)
                    {
                        aliCompanion.StartGuidingTo(wateringCanTransform, "小水壶", "按 E 拿起小水壶吧！", 1.35f, 2.9f);
                        OnSystemToast?.Invoke("小狸正在带你去找「小水壶」，跟着小狸走吧～");
                        offlineLeadReply = $"小水壶就在你的{DescribeRelativeDirection(playerPos, wateringCanTransform.position)}，跟着我走，我带你去拿小水壶吧！";
                        return true;
                    }
                    break;

                case GuideTargetKind.SeedBag:
                    if (seedBagTransform != null)
                    {
                        aliCompanion.StartGuidingTo(seedBagTransform, "花种子袋", "按 E 拿起花种子袋吧！", 1.35f, 2.9f);
                        OnSystemToast?.Invoke("小狸正在带你去找「花种子袋」，跟着小狸走吧～");
                        offlineLeadReply = $"花种子袋就在你的{DescribeRelativeDirection(playerPos, seedBagTransform.position)}，跟着我走，我带你去拿花种子袋哦！";
                        return true;
                    }
                    break;

                case GuideTargetKind.FlowerPatch:
                    if (flowerPatchTransform != null)
                    {
                        // 领路到右侧花田西侧敞开入口处，绝不撞栅栏
                        Vector3 gatePos = flowerPatchTransform.position + new Vector3(-3.2f, 0f, 0f);
                        string hint = !TaskSowPatchDone
                            ? (HasSeedBag ? "按 E 撒下花种子吧！" : "先拿旁边的种子袋再按 E 播种哦！")
                            : (!TaskBloomPatchDone
                                ? (HasWateringCan ? "按 E 给花田浇水开花吧！" : "先拿旁边的小水壶再来浇水哦！")
                                : "满园鲜花开得真好看呀！");
                        aliCompanion.StartGuidingTo(gatePos, "阳光花田", hint, 1.35f, 3.6f);
                        OnSystemToast?.Invoke("小狸正在带你去「阳光花田」，跟着小狸走吧～");
                        offlineLeadReply = $"阳光花田就在你的{DescribeRelativeDirection(playerPos, gatePos)}，跟着我走，我带你去花田入口吧！";
                        return true;
                    }
                    break;

                case GuideTargetKind.NearestApple:
                    AppleItem nearest = FindNearestUnpickedApple(playerPos);
                    if (nearest != null)
                    {
                        Vector3 groundSpot = new Vector3(nearest.transform.position.x, 0f, nearest.transform.position.z);
                        aliCompanion.StartGuidingTo(groundSpot, "红苹果树", "走到树下按 E 摘红苹果吧！", 1.55f, 3.2f);
                        OnSystemToast?.Invoke("小狸正在带你去找「成熟红苹果」，跟着小狸走吧～");
                        offlineLeadReply = $"成熟的红苹果就在你的{DescribeRelativeDirection(playerPos, groundSpot)}，跟着我走，我带你去果树下摘苹果吧！";
                        return true;
                    }
                    break;

                case GuideTargetKind.FruitBasket:
                    if (fruitBasket != null)
                    {
                        aliCompanion.StartGuidingTo(fruitBasket.transform, "收获果篮", "按 E 把红苹果放进果篮吧！", 1.45f, 3.0f);
                        OnSystemToast?.Invoke("小狸正在带你去找「收获果篮」，跟着小狸走吧～");
                        offlineLeadReply = $"收获果篮就在你的{DescribeRelativeDirection(playerPos, fruitBasket.transform.position)}，跟着我走，我带你去果篮旁吧！";
                        return true;
                    }
                    break;

                case GuideTargetKind.Windmill:
                    if (windmillTransform != null)
                    {
                        aliCompanion.StartGuidingTo(windmillTransform, "果园大风车", "按 E 让大风车加速转起来吧！", 2.0f, 3.5f);
                        OnSystemToast?.Invoke("小狸正在带你去找「果园大风车」，跟着小狸走吧～");
                        offlineLeadReply = $"果园大风车就在你的{DescribeRelativeDirection(playerPos, windmillTransform.position)}，跟着我走，我带你去看大风车吧！";
                        return true;
                    }
                    break;

                case GuideTargetKind.SortingStation:
                    if (sortingStationTransform != null)
                    {
                        Vector3 approachSpot = sortingStationTransform.position + new Vector3(-2.95f, 0f, -1.65f);
                        string hint = HasSortingProduce
                            ? $"把「{HeldSortingProduce.produceDisplayName}」按颜色放进对应篮子吧！"
                            : "按 E 抱起木台上的果蔬，放进对应颜色的果蔬篮吧！";
                        aliCompanion.StartGuidingTo(approachSpot, "果蔬颜色分类台", hint, 1.45f, 3.4f);
                        OnSystemToast?.Invoke("小狸正在带你去东侧「果蔬颜色分类台」，跟着小狸走吧～");
                        offlineLeadReply = $"果蔬颜色分类台就在你的{DescribeRelativeDirection(playerPos, approachSpot)}，跟着我走，我带你去按颜色整理果蔬吧！";
                        return true;
                    }
                    break;
            }

            return false;
        }

        private GuideTargetKind ResolveNextTaskGuideKind()
        {
            if ((IsTaskEnabled(AllTaskCodes[1]) || IsTaskEnabled(AllTaskCodes[2])) && !TaskSowPatchDone) return HasSeedBag ? GuideTargetKind.FlowerPatch : GuideTargetKind.SeedBag;
            if (IsTaskEnabled(AllTaskCodes[2]) && !TaskBloomPatchDone) return HasWateringCan ? GuideTargetKind.FlowerPatch : GuideTargetKind.WateringCan;
            if ((IsTaskEnabled(AllTaskCodes[3]) || IsTaskEnabled(AllTaskCodes[4])) && !TaskPickDone) return GuideTargetKind.NearestApple;
            if (IsTaskEnabled(AllTaskCodes[4]) && !TaskDeliverDone) return GuideTargetKind.FruitBasket;
            if (IsTaskEnabled(AllTaskCodes[5]) && !TaskWindmillDone) return GuideTargetKind.Windmill;
            if (IsTaskEnabled(AllTaskCodes[6]) && !TaskSortProduceDone) return GuideTargetKind.SortingStation;
            return GuideTargetKind.FlowerPatch;
        }

        private static bool ContainsAny(string source, params string[] keywords)
        {
            for (int i = 0; i < keywords.Length; i++)
            {
                if (source.Contains(keywords[i])) return true;
            }
            return false;
        }

        public string GetOfflineContextHint(string userSpeech)
        {
            // 若玩家明确询问了某个交互点位置或请求带路，优先围绕该具体地点作答
            if (TryParseGuideIntent(userSpeech, out GuideTargetKind kind) && kind != GuideTargetKind.None)
            {
                Vector3 pos = playerTransform != null ? playerTransform.position : Vector3.zero;
                if (kind == GuideTargetKind.WateringCan)
                {
                    if (HasWateringCan) return "小水壶已经拿在小奥手里啦！跟着我走，我带你去右边花田按 E 浇水吧！";
                    if (wateringCanTransform != null) return $"小水壶就在你的{DescribeRelativeDirection(pos, wateringCanTransform.position)}，跟着我走，我带你去拿小水壶吧！";
                }
                else if (kind == GuideTargetKind.SeedBag)
                {
                    if (HasSeedBag) return "花种子袋已经在小奥手里啦！跟着我走，我带你去右边花田按 E 播种吧！";
                    if (seedBagTransform != null) return $"花种子袋就在你的{DescribeRelativeDirection(pos, seedBagTransform.position)}，跟着我走，我带你去拿花种子袋吧！";
                }
                else if (kind == GuideTargetKind.FlowerPatch && flowerPatchTransform != null)
                {
                    return $"阳光花田就在你的{DescribeRelativeDirection(pos, flowerPatchTransform.position)}，跟着我走，我带你去花田入口吧！";
                }
                else if (kind == GuideTargetKind.NearestApple)
                {
                    AppleItem a = FindNearestUnpickedApple(pos);
                    if (a != null) return $"成熟的红苹果就在你的{DescribeRelativeDirection(pos, a.transform.position)}，跟着我走，我带你去摘苹果吧！";
                }
                else if (kind == GuideTargetKind.FruitBasket && fruitBasket != null)
                {
                    return $"收获果篮就在你的{DescribeRelativeDirection(pos, fruitBasket.transform.position)}，跟着我走，我带你去放苹果吧！";
                }
                else if (kind == GuideTargetKind.Windmill && windmillTransform != null)
                {
                    return $"果园大风车就在你的{DescribeRelativeDirection(pos, windmillTransform.position)}，跟着我走，我带你去转风车吧！";
                }
                else if (kind == GuideTargetKind.SortingStation && sortingStationTransform != null)
                {
                    return $"果蔬颜色分类台就在你的{DescribeRelativeDirection(pos, sortingStationTransform.position)}，跟着我走，我带你去按颜色整理果蔬吧！";
                }
            }

            if (AllTasksCompleted)
            {
                return "今天表现太棒啦！农场小任务全都完成啦，随时可以按住 V 键陪阿狸聊天，或者在农场里自由逛一逛哦！";
            }

            Vector3 p = playerTransform != null ? playerTransform.position : Vector3.zero;

            if ((IsTaskEnabled(AllTaskCodes[1]) || IsTaskEnabled(AllTaskCodes[2])) && !TaskSowPatchDone)
            {
                if (!HasSeedBag && seedBagTransform != null)
                {
                    return $"小奥别着急，花种子袋就在你的{DescribeRelativeDirection(p, seedBagTransform.position)}，跟着我走，我带你去拿种子袋吧！";
                }
                if (flowerPatchTransform != null)
                {
                    return $"小奥已经拿到花种子袋啦！栅栏花田就在你的{DescribeRelativeDirection(p, flowerPatchTransform.position)}，跟着我走，我带你去撒种子吧！";
                }
            }
            if (IsTaskEnabled(AllTaskCodes[2]) && !TaskBloomPatchDone)
            {
                if (!HasWateringCan && wateringCanTransform != null)
                {
                    return $"种子播好啦！小水壶就在你的{DescribeRelativeDirection(p, wateringCanTransform.position)}，跟着我走，我带你去拿小水壶吧！";
                }
                if (flowerPatchTransform != null)
                {
                    return $"快提着小水壶跟着我走，我带你去花田（在你的{DescribeRelativeDirection(p, flowerPatchTransform.position)}）按 E 浇水开花吧！";
                }
            }
            if ((IsTaskEnabled(AllTaskCodes[3]) || IsTaskEnabled(AllTaskCodes[4])) && !TaskPickDone)
            {
                int left = Mathf.Max(0, targetAppleCount - TotalPickedApples);
                AppleItem nearest = FindNearestUnpickedApple(p);
                string dirText = nearest != null ? DescribeRelativeDirection(p, nearest.transform.position) : "前面的果树下";
                return $"我们还需要再摘 {left} 个红苹果，最近的一颗就在你的{dirText}，跟着我走，我带你去摘苹果吧！";
            }
            if (IsTaskEnabled(AllTaskCodes[4]) && !TaskDeliverDone && fruitBasket != null)
            {
                return $"红苹果摘够啦！收获果篮在你的{DescribeRelativeDirection(p, fruitBasket.transform.position)}，跟着我走，我带你把苹果放进果篮吧！";
            }
            if (IsTaskEnabled(AllTaskCodes[5]) && !TaskWindmillDone && windmillTransform != null)
            {
                return $"去果园入口的大风车（在你的{DescribeRelativeDirection(p, windmillTransform.position)}），跟着我走，按 E 让它加速转起来吧！";
            }
            if (IsTaskEnabled(AllTaskCodes[6]) && !TaskSortProduceDone && sortingStationTransform != null)
            {
                return $"最后去东侧草地的果蔬颜色分类台（在你的{DescribeRelativeDirection(p, sortingStationTransform.position)}），跟着我走，把红、黄果蔬按颜色放进小篮子吧！";
            }

            return "你好呀小奥！阿狸一直陪着你，一步一步慢慢来就好哦！";
        }

        private AppleItem FindNearestUnpickedApple(Vector3 fromPos)
        {
            AppleItem[] apples = FindObjectsByType<AppleItem>();
            AppleItem best = null;
            float bestSqr = float.MaxValue;
            for (int i = 0; i < apples.Length; i++)
            {
                if (apples[i] == null || apples[i].IsPicked) continue;
                float d = (apples[i].transform.position - fromPos).sqrMagnitude;
                if (d < bestSqr)
                {
                    bestSqr = d;
                    best = apples[i];
                }
            }
            return best;
        }

        private static string DescribeRelativeDirection(Vector3 from, Vector3 to)
        {
            Vector3 diff = to - from;
            diff.y = 0f;
            float dist = diff.magnitude;
            if (dist < 2.2f) return "身旁（很近）";

            string ns = "";
            string ew = "";
            if (diff.z > 1.2f) ns = "前方（北边）";
            else if (diff.z < -1.2f) ns = "后方（南边）";

            if (diff.x > 1.2f) ew = "右边（东边）";
            else if (diff.x < -1.2f) ew = "左边（西边）";

            string dir = string.IsNullOrEmpty(ns) ? ew : (string.IsNullOrEmpty(ew) ? ns : ns + "偏" + ew);
            return $"{dir}约 {Mathf.RoundToInt(dist)} 米处";
        }
    }
}
