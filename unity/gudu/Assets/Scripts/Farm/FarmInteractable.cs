using System.Collections;
using System.Collections.Generic;
using GuduRehab.AI;
using GuduRehab.Player;
using UnityEngine;

namespace GuduRehab.Farm
{
    public enum FarmPropMode
    {
        Default = 0,
        WateringCan = 1,
        FlowerPatch = 2,
        Windmill = 3
    }

    /// <summary>
    /// 农场可交互物体基类：
    /// - 苹果、果篮继承此类；
    /// - 直接支持「单水壶拾取随身携带」「大片花丛浇水波浪绽放」「祈愿小风车转动探索」交互。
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

        [Header("Flower Patch Settings")]
        public List<Transform> patchFlowers = new List<Transform>();
        public List<Vector3> flowerFullScales = new List<Vector3>();
        public int maxGrowthStage = 2;
        public Vector3 budScaleMultiplier = new Vector3(0.40f, 0.48f, 0.40f);
        public Vector3 bloomScaleMultiplier = new Vector3(1.0f, 1.0f, 1.0f);

        public bool IsPickedUp { get; private set; }
        public int CurrentGrowthStage { get; private set; }
        public bool IsFullyBloomed => propMode == FarmPropMode.FlowerPatch && CurrentGrowthStage >= maxGrowthStage;

        private Transform _initialParent;
        private Vector3 _initialLocalPos;
        private Quaternion _initialLocalRot;
        private Vector3 _baseScale;

        private bool _highlighted;
        private float _cooldownUntil;
        private bool _isPouring;
        private bool _isSpinning;
        private Quaternion _heldBaseLocalRot = Quaternion.Euler(0f, 18f, 0f);

        private readonly List<Vector3> _flowerBaseScales = new List<Vector3>();
        private readonly List<Quaternion> _flowerBaseRots = new List<Quaternion>();
        private readonly List<float> _flowerPopTimers = new List<float>();
        private readonly List<float> _flowerStartDelays = new List<float>();
        private readonly List<int> _flowerVisualStages = new List<int>();

        private AudioClip _pickupChime;
        private AudioClip _waterChime;
        private AudioClip _bloomChime;
        private AudioClip _windChime;
        private static Material _sharedDropletMat;
        private static Material _sharedSparkleMat;

        public virtual bool CanInteract
        {
            get
            {
                if (propMode == FarmPropMode.WateringCan)
                {
                    return !IsPickedUp && Time.time >= _cooldownUntil;
                }
                if (propMode == FarmPropMode.FlowerPatch)
                {
                    return CurrentGrowthStage < maxGrowthStage && Time.time >= _cooldownUntil;
                }
                if (propMode == FarmPropMode.Windmill)
                {
                    return !_isSpinning && Time.time >= _cooldownUntil;
                }
                return string.IsNullOrEmpty(bonusToastMessage) || Time.time >= _cooldownUntil;
            }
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
                _waterChime = WavUtility.CreateChimeClip(440f, 720f, 0.24f);
                _bloomChime = WavUtility.CreateChimeClip(587.33f, 1046.5f, 0.34f);
                _windChime = WavUtility.CreateChimeClip(659.25f, 987.77f, 0.28f);
            }

            if (propMode == FarmPropMode.FlowerPatch)
            {
                InitFlowerPatch();
            }
        }

        private void InitFlowerPatch()
        {
            _flowerBaseScales.Clear();
            _flowerBaseRots.Clear();
            _flowerPopTimers.Clear();
            _flowerStartDelays.Clear();
            _flowerVisualStages.Clear();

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
                    // 浇水前完全隐藏收起，确保按 E 浇水前不会提前看到盛开的花朵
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
            CurrentGrowthStage = 0;
        }

        protected virtual void Update()
        {
            if (propMode == FarmPropMode.FlowerPatch)
            {
                UpdateFlowerPatchVisuals();
                return;
            }

            if (propMode == FarmPropMode.WateringCan && IsPickedUp)
            {
                return;
            }

            if (propMode == FarmPropMode.Windmill && _isSpinning)
            {
                return;
            }

            if (_highlighted)
            {
                float pulse = 1f + (highlightScaleMultiplier - 1f) * (0.65f + 0.35f * Mathf.Sin(Time.time * 6f));
                transform.localScale = Vector3.Lerp(transform.localScale, _baseScale * pulse, Time.deltaTime * 12f);
            }
            else
            {
                transform.localScale = Vector3.Lerp(transform.localScale, _baseScale, Time.deltaTime * 10f);
            }
        }

        public void SetHighlighted(bool highlighted)
        {
            _highlighted = highlighted;
        }

        public virtual string GetPromptText()
        {
            FarmTaskManager mgr = FarmTaskManager.Instance;

            if (propMode == FarmPropMode.WateringCan)
            {
                return "按 E 拿起小水壶（准备去给花丛浇水）";
            }

            if (propMode == FarmPropMode.FlowerPatch)
            {
                if (mgr == null || !mgr.HasWateringCan)
                {
                    return "先去广场旁按 E 拿起小水壶，再来给栅栏花田浇水哦";
                }
                if (CurrentGrowthStage <= 0)
                {
                    return $"按 E 提水壶给这片花田浇水（花丛冒芽 0/{maxGrowthStage}）";
                }
                if (CurrentGrowthStage < maxGrowthStage)
                {
                    return $"按 E 再浇一次水，让整片花田灿烂盛开！（{CurrentGrowthStage}/{maxGrowthStage}）";
                }
                return "这片阳光花田已经繁花盛开啦";
            }

            if (propMode == FarmPropMode.Windmill)
            {
                return (mgr != null && mgr.TaskWindmillDone)
                    ? "按 E 再次转动祈愿小风车"
                    : "按 E 转动果园入口的祈愿小风车";
            }

            return defaultPrompt;
        }

        public virtual void Interact(PlayerController player)
        {
            if (propMode == FarmPropMode.WateringCan)
            {
                PickupWateringCan(player);
                return;
            }

            if (propMode == FarmPropMode.FlowerPatch)
            {
                WaterFlowerPatch(player);
                return;
            }

            if (propMode == FarmPropMode.Windmill)
            {
                SpinWindmill();
                return;
            }

            if (string.IsNullOrEmpty(bonusToastMessage) || Time.time < _cooldownUntil) return;
            _cooldownUntil = Time.time + 1.5f;

            PlayLocalClip(_waterChime, 0.7f);
            FarmTaskManager.Instance?.aliCompanion?.PlayHappyHop();
            FarmTaskManager.Instance?.NotifyBonusInteraction(bonusToastMessage);
        }

        private void PickupWateringCan(PlayerController player)
        {
            if (IsPickedUp || player == null) return;
            IsPickedUp = true;
            SetHighlighted(false);

            Transform attachParent = player.visualRoot != null ? player.visualRoot : player.transform;
            transform.SetParent(attachParent, false);
            transform.localPosition = new Vector3(0.50f, 0.56f, 0.28f);
            transform.localRotation = _heldBaseLocalRot;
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
            Quaternion startRot = _heldBaseLocalRot;
            Quaternion tiltRot = _heldBaseLocalRot * Quaternion.Euler(44f, 0f, -12f);

            float t = 0f;
            while (t < 0.22f)
            {
                t += Time.deltaTime;
                transform.localRotation = Quaternion.Slerp(startRot, tiltRot, Mathf.Clamp01(t / 0.22f));
                yield return null;
            }

            Vector3 spoutOrigin = transform.position + transform.forward * 0.28f + Vector3.up * 0.12f;
            Vector3 toPatch = (targetWorldPos - spoutOrigin);
            toPatch.y = 0f;
            Vector3 sprayDir = toPatch.sqrMagnitude > 0.01f ? toPatch.normalized : transform.forward;
            SpawnWaterDroplets(spoutOrigin, sprayDir, 14);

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

        private void WaterFlowerPatch(PlayerController player)
        {
            if (CurrentGrowthStage >= maxGrowthStage || Time.time < _cooldownUntil) return;
            FarmTaskManager mgr = FarmTaskManager.Instance;

            if (mgr == null || !mgr.HasWateringCan)
            {
                _cooldownUntil = Time.time + 0.8f;
                PlayLocalClip(_pickupChime, 0.45f);
                mgr?.NotifyBonusInteraction("手里还没有水壶呢！先走去广场旁按 E 拿起小水壶再来浇花吧～");
                return;
            }

            _cooldownUntil = Time.time + 0.85f;
            CurrentGrowthStage = Mathf.Min(maxGrowthStage, CurrentGrowthStage + 1);

            // 触发小奥手里的水壶倾斜倒水动画 + 花田上空水花雨
            if (mgr.HeldWateringCan != null)
            {
                mgr.HeldWateringCan.PlayHeldPourAnimation(transform.position + Vector3.up * 0.5f);
            }
            SpawnWaterDroplets(transform.position + Vector3.up * 1.25f, Vector3.zero, 20);

            // 让整片花田里的全部花朵呈波浪式依次冒芽 / 盛放
            for (int i = 0; i < _flowerStartDelays.Count; i++)
            {
                _flowerStartDelays[i] = i * 0.045f;
            }

            bool bloomedNow = CurrentGrowthStage >= maxGrowthStage;
            PlayLocalClip(bloomedNow ? _bloomChime : _waterChime, bloomedNow ? 0.85f : 0.75f);
            if (bloomedNow)
            {
                SetHighlighted(false);
            }

            mgr.NotifyFlowerPatchWatered(CurrentGrowthStage, maxGrowthStage);
        }

        private void UpdateFlowerPatchVisuals()
        {
            float dt = Time.deltaTime;
            for (int i = 0; i < patchFlowers.Count && i < _flowerBaseScales.Count; i++)
            {
                Transform f = patchFlowers[i];
                if (f == null) continue;

                if (_flowerVisualStages[i] < CurrentGrowthStage)
                {
                    _flowerStartDelays[i] -= dt;
                    if (_flowerStartDelays[i] <= 0f)
                    {
                        _flowerVisualStages[i] = CurrentGrowthStage;
                        _flowerPopTimers[i] = 0.52f;
                        if (!f.gameObject.activeSelf)
                        {
                            f.gameObject.SetActive(true);
                            f.localScale = Vector3.zero;
                        }
                    }
                }

                int stage = _flowerVisualStages[i];
                if (stage <= 0)
                {
                    continue;
                }

                Vector3 stageMult = GetStageScaleMultiplier(stage);
                Vector3 targetScale = Vector3.Scale(_flowerBaseScales[i], stageMult);

                if (_flowerPopTimers[i] > 0f)
                {
                    _flowerPopTimers[i] = Mathf.Max(0f, _flowerPopTimers[i] - dt);
                    float p = _flowerPopTimers[i] / 0.52f;
                    targetScale *= (1f + Mathf.Sin(p * Mathf.PI) * 0.26f);
                }

                if (_highlighted && CanInteract)
                {
                    float pulse = 1f + 0.07f * (0.5f + 0.5f * Mathf.Sin(Time.time * 5.5f + i * 0.35f));
                    targetScale *= pulse;
                }

                f.localScale = Vector3.Lerp(f.localScale, targetScale, dt * 8.0f);

                // 盛开后随微风轻盈摇曳
                float swayAmp = stage >= maxGrowthStage ? 5.2f : 2.2f;
                float swaySpeed = stage >= maxGrowthStage ? 2.4f : 1.7f;
                float phase = i * 0.73f;
                float sx = Mathf.Sin(Time.time * swaySpeed + phase) * swayAmp;
                float sz = Mathf.Cos(Time.time * (swaySpeed * 0.85f) + phase) * (swayAmp * 0.7f);
                f.localRotation = _flowerBaseRots[i] * Quaternion.Euler(sx, 0f, sz);
            }
        }

        private void SpinWindmill()
        {
            if (_isSpinning || Time.time < _cooldownUntil) return;
            _cooldownUntil = Time.time + 1.6f;
            PlayLocalClip(_windChime, 0.8f);
            StartCoroutine(WindmillJoySpinRoutine());
            SpawnBreezeSparkles(transform.position + Vector3.up * 1.6f, 10);
            FarmTaskManager.Instance?.NotifyWindmillSpun();
        }

        private IEnumerator WindmillJoySpinRoutine()
        {
            _isSpinning = true;
            Quaternion startRot = _initialLocalRot;
            float elapsed = 0f;
            const float duration = 1.25f;

            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / duration);
                float decay = 1f - t;
                // 欢快地旋转一圈并带轻微弹性摇摆
                float spinY = Mathf.SmoothStep(0f, 360f, t);
                float wobbleZ = Mathf.Sin(t * Mathf.PI * 5f) * 8f * decay;
                float bounce = 1f + Mathf.Sin(t * Mathf.PI) * 0.10f;
                transform.localRotation = startRot * Quaternion.Euler(0f, spinY, wobbleZ);
                transform.localScale = _baseScale * bounce;
                yield return null;
            }

            transform.localRotation = startRot;
            transform.localScale = _baseScale;
            _isSpinning = false;
        }

        public void ResetProp()
        {
            StopAllCoroutines();
            _isPouring = false;
            _isSpinning = false;
            _cooldownUntil = 0f;
            SetHighlighted(false);

            if (propMode == FarmPropMode.WateringCan)
            {
                IsPickedUp = false;
                transform.SetParent(_initialParent, false);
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

        private Vector3 GetStageScaleMultiplier(int stage)
        {
            if (stage <= 0) return Vector3.zero;
            if (stage == 1) return budScaleMultiplier;
            return bloomScaleMultiplier;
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
            StartCoroutine(FxBurstRoutine(origin, forwardBias, count, GetWaterDropletMaterial(), 0.65f, 7.2f, 0.11f));
        }

        private void SpawnBreezeSparkles(Vector3 origin, int count)
        {
            if (!gameObject.activeInHierarchy) return;
            StartCoroutine(FxBurstRoutine(origin, Vector3.zero, count, GetSparkleMaterial(), 0.78f, 1.8f, 0.12f));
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
                float speed = Random.Range(0.75f, 1.75f);
                d.transform.position = origin + new Vector3(Mathf.Cos(angle) * 0.22f, Random.Range(-0.08f, 0.16f), Mathf.Sin(angle) * 0.22f);
                d.transform.localScale = Vector3.one * Random.Range(baseRadius * 0.8f, baseRadius * 1.25f);

                drops[i] = d;
                velocities[i] = new Vector3(Mathf.Cos(angle) * speed, Random.Range(1.3f, 2.3f), Mathf.Sin(angle) * speed)
                                + forwardBias * Random.Range(1.4f, 2.4f);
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
