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
        GrowableFlower = 2
    }

    /// <summary>
    /// 农场可交互物体基类（果子、果篮继承此类；也直接支持小水壶浇水与可成长花朵交互）。
    /// </summary>
    public class FarmInteractable : MonoBehaviour
    {
        public string defaultPrompt = "按 E 交互";
        public float customRange = 2.8f;
        public float highlightScaleMultiplier = 1.15f;

        [Header("Interactive Prop Mode")]
        public FarmPropMode propMode = FarmPropMode.Default;
        public string bonusToastMessage = "";
        public AudioSource bonusSfxSource;

        [Header("Watering Can Settings")]
        public float wateringRadius = 5.8f;

        [Header("Growable Flower Settings")]
        public int maxGrowthStage = 2;
        public Vector3 budScaleMultiplier = new Vector3(0.46f, 0.48f, 0.46f);
        public Vector3 sproutScaleMultiplier = new Vector3(0.84f, 0.88f, 0.84f);
        public Vector3 bloomScaleMultiplier = new Vector3(1.30f, 1.22f, 1.30f);

        public int CurrentGrowthStage { get; private set; }
        public bool IsFullyBloomed => propMode == FarmPropMode.GrowableFlower && CurrentGrowthStage >= maxGrowthStage;

        private Vector3 _baseScale;
        private Quaternion _baseRotation;
        private bool _highlighted;
        private float _cooldownUntil;
        private float _popTimer;
        private float _swayPhase;
        private bool _isPouring;

        private AudioClip _waterChime;
        private AudioClip _bloomChime;
        private static Material _sharedDropletMat;

        private readonly List<Transform> _petalParts = new List<Transform>();
        private readonly List<Quaternion> _petalBaseRots = new List<Quaternion>();

        public virtual bool CanInteract
        {
            get
            {
                if (propMode == FarmPropMode.GrowableFlower)
                {
                    return CurrentGrowthStage < maxGrowthStage && Time.time >= _cooldownUntil;
                }
                if (propMode == FarmPropMode.WateringCan)
                {
                    return !_isPouring && Time.time >= _cooldownUntil;
                }
                return string.IsNullOrEmpty(bonusToastMessage) || Time.time >= _cooldownUntil;
            }
        }

        public float CustomRange => customRange;

        protected virtual void Awake()
        {
            _baseScale = transform.localScale;
            _baseRotation = transform.localRotation;
            _swayPhase = (transform.position.x * 0.7f + transform.position.z * 1.1f);

            if (propMode != FarmPropMode.Default || !string.IsNullOrEmpty(bonusToastMessage))
            {
                _waterChime = WavUtility.CreateChimeClip(480f, 760f, 0.22f);
                _bloomChime = WavUtility.CreateChimeClip(587.33f, 1046.5f, 0.30f);
            }

            if (propMode == FarmPropMode.GrowableFlower)
            {
                DiscoverPetalParts();
                CurrentGrowthStage = 0;
                transform.localScale = Vector3.Scale(_baseScale, GetStageScaleMultiplier(0));
                ApplyPetalBloomAngles(0f);
            }
        }

        protected virtual void Update()
        {
            if (propMode == FarmPropMode.GrowableFlower)
            {
                UpdateFlowerAnimation();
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
            if (propMode == FarmPropMode.GrowableFlower)
            {
                if (CurrentGrowthStage <= 0)
                {
                    return $"按 E 给小花浇水（让花朵长大 0/{maxGrowthStage}）";
                }
                if (CurrentGrowthStage < maxGrowthStage)
                {
                    return $"按 E 再浇一次水（让花朵完全绽放 {CurrentGrowthStage}/{maxGrowthStage}）";
                }
                return "这朵小花已经灿烂绽放啦";
            }

            if (propMode == FarmPropMode.WateringCan)
            {
                return string.IsNullOrEmpty(defaultPrompt) ? "按 E 用小水壶给花朵浇水" : defaultPrompt;
            }

            return defaultPrompt;
        }

        public virtual void Interact(PlayerController player)
        {
            if (propMode == FarmPropMode.WateringCan)
            {
                InteractAsWateringCan();
                return;
            }

            if (propMode == FarmPropMode.GrowableFlower)
            {
                WaterFlower(true);
                return;
            }

            if (string.IsNullOrEmpty(bonusToastMessage) || Time.time < _cooldownUntil) return;
            _cooldownUntil = Time.time + 1.5f;

            PlayLocalClip(_waterChime, 0.7f);
            FarmTaskManager.Instance?.aliCompanion?.PlayHappyHop();
            FarmTaskManager.Instance?.NotifyBonusInteraction(bonusToastMessage);
        }

        private void InteractAsWateringCan()
        {
            if (_isPouring || Time.time < _cooldownUntil) return;
            _cooldownUntil = Time.time + 1.0f;

            StartCoroutine(WateringCanPourRoutine());
            SpawnWaterDroplets(transform.position + Vector3.up * 0.55f, 10);
            PlayLocalClip(_waterChime, 0.75f);

            FarmTaskManager mgr = FarmTaskManager.Instance;
            mgr?.SetWateringCanPicked(true);

            // 让水壶附近的花朵一起喝饱水长大
            int grownCount = 0;
            int newlyBloomed = 0;
            FarmInteractable[] allProps = FindObjectsByType<FarmInteractable>();
            for (int i = 0; i < allProps.Length; i++)
            {
                FarmInteractable prop = allProps[i];
                if (prop == null || prop.propMode != FarmPropMode.GrowableFlower) continue;
                if (prop.IsFullyBloomed) continue;

                float dist = Vector3.Distance(
                    new Vector3(transform.position.x, 0f, transform.position.z),
                    new Vector3(prop.transform.position.x, 0f, prop.transform.position.z));

                if (dist <= wateringRadius)
                {
                    bool bloomedNow = prop.WaterFlower(false);
                    grownCount++;
                    if (bloomedNow) newlyBloomed++;
                }
            }

            mgr?.aliCompanion?.PlayHappyHop();

            string toast;
            if (grownCount > 0)
            {
                toast = newlyBloomed > 0
                    ? $"哗啦啦～小奥用小水壶浇灌了 {grownCount} 朵小花，其中 {newlyBloomed} 朵灿烂绽放啦！"
                    : $"哗啦啦～小奥用小水壶给旁边的 {grownCount} 朵小花浇了水，花朵喝饱水长高啦！";
            }
            else
            {
                toast = "小奥提起了小水壶！走近农场里其他还没盛开的小花按 E，就能浇水让花朵长大哦～";
            }

            mgr?.NotifyBonusInteraction(toast);
        }

        /// <summary>
        /// 给当前花朵浇一次水，使其成长一个阶段；返回本次浇水是否刚好达到完全绽放。
        /// </summary>
        public bool WaterFlower(bool emitToast)
        {
            if (propMode != FarmPropMode.GrowableFlower || CurrentGrowthStage >= maxGrowthStage)
            {
                return false;
            }

            _cooldownUntil = Time.time + 0.55f;
            CurrentGrowthStage = Mathf.Min(maxGrowthStage, CurrentGrowthStage + 1);
            _popTimer = 0.45f;

            SpawnWaterDroplets(transform.position + Vector3.up * (0.45f + CurrentGrowthStage * 0.25f), 8);

            bool bloomedNow = CurrentGrowthStage >= maxGrowthStage;
            PlayLocalClip(bloomedNow ? _bloomChime : _waterChime, bloomedNow ? 0.8f : 0.65f);

            FarmTaskManager mgr = FarmTaskManager.Instance;
            if (bloomedNow)
            {
                SetHighlighted(false);
                mgr?.aliCompanion?.PlayHappyHop();
            }

            string toast = null;
            if (emitToast)
            {
                if (bloomedNow)
                {
                    int totalBloomed = (mgr != null ? mgr.BloomedFlowerCount : 0) + 1;
                    toast = $"哇！这朵小花喝饱水完全绽放啦！（已盛开 {totalBloomed} 朵鲜花）";
                }
                else
                {
                    toast = $"哗啦啦～小奥给小花浇了水，花朵长高啦！再浇一次就会完全盛开（{CurrentGrowthStage}/{maxGrowthStage}）";
                }
            }

            mgr?.NotifyFlowerWatered(bloomedNow, toast);
            return bloomedNow;
        }

        public void ResetFlower()
        {
            if (propMode != FarmPropMode.GrowableFlower) return;
            CurrentGrowthStage = 0;
            _popTimer = 0f;
            _cooldownUntil = 0f;
            transform.localScale = Vector3.Scale(_baseScale, GetStageScaleMultiplier(0));
            transform.localRotation = _baseRotation;
            ApplyPetalBloomAngles(0f);
        }

        private void UpdateFlowerAnimation()
        {
            Vector3 stageMult = GetStageScaleMultiplier(CurrentGrowthStage);
            Vector3 targetScale = Vector3.Scale(_baseScale, stageMult);

            if (_popTimer > 0f)
            {
                _popTimer = Mathf.Max(0f, _popTimer - Time.deltaTime);
                float p = _popTimer / 0.45f;
                float bounce = 1f + Mathf.Sin(p * Mathf.PI) * 0.22f;
                targetScale *= bounce;
            }

            if (_highlighted && CanInteract)
            {
                float pulse = 1f + (highlightScaleMultiplier - 1f) * (0.6f + 0.4f * Mathf.Sin(Time.time * 6f));
                targetScale *= pulse;
            }

            transform.localScale = Vector3.Lerp(transform.localScale, targetScale, Time.deltaTime * 7.5f);

            // 轻微自然的微风摇曳（越盛开越灵动）
            float swayAmp = CurrentGrowthStage >= maxGrowthStage ? 4.2f : (1.5f + CurrentGrowthStage * 1.1f);
            float swaySpeed = CurrentGrowthStage >= maxGrowthStage ? 2.4f : 1.7f;
            float sx = Mathf.Sin(Time.time * swaySpeed + _swayPhase) * swayAmp;
            float sz = Mathf.Cos(Time.time * (swaySpeed * 0.85f) + _swayPhase) * (swayAmp * 0.7f);
            transform.localRotation = _baseRotation * Quaternion.Euler(sx, 0f, sz);

            if (_petalParts.Count > 0)
            {
                float bloomRatio = maxGrowthStage > 0 ? (float)CurrentGrowthStage / maxGrowthStage : 1f;
                ApplyPetalBloomAngles(bloomRatio);
            }
        }

        private Vector3 GetStageScaleMultiplier(int stage)
        {
            if (stage <= 0) return budScaleMultiplier;
            if (stage == 1) return sproutScaleMultiplier;
            return bloomScaleMultiplier;
        }

        /// <summary>
        /// 若花朵 FBX 包含独立花瓣子物体（如名称含 petal / 花瓣），自动收集以便浇水时同步展开花瓣。
        /// </summary>
        private void DiscoverPetalParts()
        {
            _petalParts.Clear();
            _petalBaseRots.Clear();
            MeshRenderer[] renderers = GetComponentsInChildren<MeshRenderer>(true);
            if (renderers.Length <= 1) return;

            for (int i = 0; i < renderers.Length; i++)
            {
                string n = renderers[i].name.ToLowerInvariant();
                if (n.Contains("petal") || n.Contains("花瓣") || n.Contains("leaf"))
                {
                    _petalParts.Add(renderers[i].transform);
                    _petalBaseRots.Add(renderers[i].transform.localRotation);
                }
            }
        }

        private void ApplyPetalBloomAngles(float bloomRatio)
        {
            if (_petalParts.Count == 0) return;
            float openAngle = Mathf.Lerp(-24f, 12f, Mathf.Clamp01(bloomRatio));
            for (int i = 0; i < _petalParts.Count; i++)
            {
                if (_petalParts[i] != null)
                {
                    Quaternion target = _petalBaseRots[i] * Quaternion.Euler(openAngle, 0f, 0f);
                    _petalParts[i].localRotation = Quaternion.Slerp(_petalParts[i].localRotation, target, Time.deltaTime * 6f + 0.05f);
                }
            }
        }

        private IEnumerator WateringCanPourRoutine()
        {
            _isPouring = true;
            Quaternion startRot = _baseRotation;
            Quaternion tiltRot = _baseRotation * Quaternion.Euler(0f, 0f, 34f);

            float t = 0f;
            while (t < 0.25f)
            {
                t += Time.deltaTime;
                transform.localRotation = Quaternion.Slerp(startRot, tiltRot, Mathf.Clamp01(t / 0.25f));
                yield return null;
            }

            yield return new WaitForSeconds(0.28f);

            t = 0f;
            while (t < 0.30f)
            {
                t += Time.deltaTime;
                transform.localRotation = Quaternion.Slerp(tiltRot, startRot, Mathf.Clamp01(t / 0.30f));
                yield return null;
            }

            transform.localRotation = startRot;
            _isPouring = false;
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

        private void SpawnWaterDroplets(Vector3 origin, int count)
        {
            StartCoroutine(WaterDropletBurstRoutine(origin, count));
        }

        private IEnumerator WaterDropletBurstRoutine(Vector3 origin, int count)
        {
            Material mat = GetWaterDropletMaterial();
            GameObject[] drops = new GameObject[count];
            Vector3[] velocities = new Vector3[count];

            for (int i = 0; i < count; i++)
            {
                GameObject d = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                d.name = "WaterDropletFX";
                Collider col = d.GetComponent<Collider>();
                if (col != null) Destroy(col);

                Renderer r = d.GetComponent<Renderer>();
                if (r != null && mat != null) r.sharedMaterial = mat;

                float angle = (Mathf.PI * 2f * i) / count + Random.Range(-0.25f, 0.25f);
                float speed = Random.Range(0.75f, 1.55f);
                d.transform.position = origin + new Vector3(Mathf.Cos(angle) * 0.12f, Random.Range(0f, 0.12f), Mathf.Sin(angle) * 0.12f);
                d.transform.localScale = Vector3.one * Random.Range(0.08f, 0.13f);

                drops[i] = d;
                velocities[i] = new Vector3(Mathf.Cos(angle) * speed, Random.Range(1.4f, 2.3f), Mathf.Sin(angle) * speed);
            }

            float elapsed = 0f;
            const float lifetime = 0.58f;
            while (elapsed < lifetime)
            {
                float dt = Time.deltaTime;
                elapsed += dt;
                float fade = 1f - Mathf.Clamp01(elapsed / lifetime);

                for (int i = 0; i < count; i++)
                {
                    if (drops[i] == null) continue;
                    velocities[i].y -= 7.2f * dt;
                    drops[i].transform.position += velocities[i] * dt;
                    drops[i].transform.localScale = Vector3.one * (0.11f * fade);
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
            Shader shader = Shader.Find("Universal Render Pipeline/Lit")
                            ?? Shader.Find("Universal Render Pipeline/Simple Lit")
                            ?? Shader.Find("Standard");
            if (shader == null) return null;

            _sharedDropletMat = new Material(shader);
            Color dropColor = new Color(0.36f, 0.78f, 0.98f, 1f);
            _sharedDropletMat.color = dropColor;
            if (_sharedDropletMat.HasProperty("_BaseColor")) _sharedDropletMat.SetColor("_BaseColor", dropColor);
            if (_sharedDropletMat.HasProperty("_Smoothness")) _sharedDropletMat.SetFloat("_Smoothness", 0.78f);
            return _sharedDropletMat;
        }
    }
}
