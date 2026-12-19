using System;
using System.Collections;
using GuduRehab.Core;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UI;

namespace GuduRehab.Companion
{
    /// <summary>
    /// 农场唯一 AI 小伙伴「阿狸 / 小狸」控制器：
    /// - 待机呼吸、面向玩家、状态气泡、表扬跳动与语音播报源；
    /// - 主动 3D 领路模式（StartGuidingTo）：收到玩家询问交互点在哪时，亲自小跑带路前往目标，
    ///   具备简单绕障、领先过远自动停下回头等小奥、目标地面发光信标与到达欢呼反馈。
    /// </summary>
    public class AliCompanion : MonoBehaviour
    {
        public Transform playerTransform;
        public Transform visualBody;
        public Transform worldBubbleRoot;
        public Image worldBubbleBg;
        public Text worldBubbleText;
        public AudioSource voiceAudioSource;
        public bool gentleFollowPlayer = false;
        public float followStopDistance = 3.8f;
        public float followMoveSpeed = 3.2f;

        [Header("3D Leading / Guide Settings")]
        public float guideMoveSpeed = 4.6f;
        public float guideWaitPlayerDist = 4.6f;
        public float guideResumePlayerDist = 3.1f;
        public Vector2 farmBoundsMin = new Vector2(-13.6f, -11.2f);
        public Vector2 farmBoundsMax = new Vector2(13.6f, 11.2f);

        public bool IsGuiding { get; private set; }
        public string CurrentGuideTargetLabel { get; private set; } = "";
        public event Action<string> OnGuideArrived;

        private Vector3 _homePosition;
        private Quaternion _homeRotation;
        private Vector3 _bodyBasePos;
        private bool _isSpeaking;
        private bool _isHopping;

        private Transform _guideTargetTransform;
        private Vector3 _guideTargetPos;
        private Vector3 _guideStandPos;
        private string _guideArrivalHint = "靠近按 E 交互吧！";
        private float _guideStopOffset = 1.45f;
        private float _guidePlayerArriveDist = 3.1f;
        private bool _guideWaitingForPlayer;
        private bool _guideAliReachedSpot;
        private float _guideWalkAnimTime;
        private float _guideStartTime;
        private float _lastWaitHopTime;

        private GameObject _beaconRoot;
        private Transform _beaconBaseRing;
        private Transform _beaconOuterBeam;
        private Transform _beaconCoreBeam;
        private Transform _beaconPointerGroup;
        private Transform _beaconDiamond;
        private readonly Transform[] _beaconRipples = new Transform[2];
        private readonly Material[] _beaconRippleMats = new Material[2];
        private ParticleSystem _beaconSparkles;
        private Light _beaconLight;
        private TrailRenderer _aliGuideTrail;
        private ParticleSystem _aliGuideSparkles;

        private static Material _beaconArrowMat;
        private static Material _beaconBeamOuterMat;
        private static Material _beaconBeamCoreMat;
        private static Material _beaconRingMat;
        private static Material _beaconSparkleMat;
        private static Material _aliTrailMat;

        private void Awake()
        {
            _homePosition = transform.position;
            _homeRotation = transform.rotation;

            if (visualBody != null)
            {
                _bodyBasePos = visualBody.localPosition;
            }
            if (worldBubbleRoot != null)
            {
                ChineseFontHelper.ApplyToHierarchy(worldBubbleRoot);
            }
            if (worldBubbleBg != null)
            {
                UIStyleHelper.ApplyPillStyle(worldBubbleBg, new Color(0.90f, 0.43f, 0.22f, 0.94f), true);
            }
        }

        private void Start()
        {
            SetStatusBubble("阿狸（按住 V 跟我说话）");
        }

        private void Update()
        {
            if (IsGuiding)
            {
                UpdateGuidingBehavior();
                UpdateGuideBeacon();
            }
            else
            {
                FacePlayerAndMaybeFollow();
                AnimateIdleAndSpeaking();
            }

            BillboardBubble();
        }

        /// <summary>
        /// 启动 3D 领路模式，带领小奥前往指定目标物体（动态跟踪 Transform）。
        /// </summary>
        public void StartGuidingTo(
            Transform targetTransform, string targetLabel, string arrivalHint = null,
            float stopOffset = 1.45f, float playerArriveDist = 3.1f)
        {
            if (targetTransform == null) return;
            _guideTargetTransform = targetTransform;
            StartGuidingInternal(targetTransform.position, targetLabel, arrivalHint, stopOffset, playerArriveDist);
        }

        /// <summary>
        /// 启动 3D 领路模式，带领小奥前往指定世界坐标点（如花田敞开入口或苹果树下）。
        /// </summary>
        public void StartGuidingTo(
            Vector3 targetWorldPos, string targetLabel, string arrivalHint = null,
            float stopOffset = 1.45f, float playerArriveDist = 3.1f)
        {
            _guideTargetTransform = null;
            StartGuidingInternal(targetWorldPos, targetLabel, arrivalHint, stopOffset, playerArriveDist);
        }

        private void StartGuidingInternal(
            Vector3 targetWorldPos, string targetLabel, string arrivalHint,
            float stopOffset, float playerArriveDist)
        {
            IsGuiding = true;
            CurrentGuideTargetLabel = string.IsNullOrEmpty(targetLabel) ? "目标地点" : targetLabel;
            _guideArrivalHint = string.IsNullOrEmpty(arrivalHint) ? "靠近按 E 就可以啦！" : arrivalHint;
            _guideStopOffset = Mathf.Max(0.8f, stopOffset);
            _guidePlayerArriveDist = Mathf.Max(2.4f, playerArriveDist);
            _guideTargetPos = new Vector3(targetWorldPos.x, 0f, targetWorldPos.z);
            _guideStandPos = ComputeApproachStandPosition(_guideTargetPos);
            _guideWaitingForPlayer = false;
            _guideAliReachedSpot = false;
            _guideStartTime = Time.time;
            _lastWaitHopTime = Time.time;

            EnsureBeaconObject();
            if (_beaconRoot != null)
            {
                _beaconRoot.SetActive(true);
                _beaconRoot.transform.position = new Vector3(_guideTargetPos.x, 0.04f, _guideTargetPos.z);
                if (_beaconSparkles != null) _beaconSparkles.Play();
            }

            EnsureAliGuideTrail();
            SetAliGuideTrailActive(true);

            SetStatusBubble($"跟我走！带你去找{CurrentGuideTargetLabel} →");
            PlayHappyHop();
        }

        /// <summary>
        /// 结束领路模式，关闭地面引导信标。
        /// </summary>
        public void StopGuiding(bool resetIdleBubble = true)
        {
            if (!IsGuiding) return;
            IsGuiding = false;
            _guideTargetTransform = null;
            _guideWaitingForPlayer = false;
            _guideAliReachedSpot = false;
            CurrentGuideTargetLabel = "";

            if (_beaconRoot != null)
            {
                if (_beaconSparkles != null) _beaconSparkles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                _beaconRoot.SetActive(false);
            }
            SetAliGuideTrailActive(false);
            if (resetIdleBubble)
            {
                SetStatusBubble("阿狸（按住 V 跟我说话）");
            }
        }

        /// <summary>
        /// 重新开始本轮时让小狸停止领路并回到广场初始位置。
        /// </summary>
        public void ResetPositionToHome()
        {
            StopGuiding(true);
            transform.position = _homePosition;
            transform.rotation = _homeRotation;
        }

        private Vector3 ComputeApproachStandPosition(Vector3 targetPos)
        {
            // 阿狸停在目标靠近玩家一侧约 stopOffset 米处，绝不挡在交互物正中间
            Vector3 refPos = playerTransform != null ? playerTransform.position : transform.position;
            Vector3 backDir = refPos - targetPos;
            backDir.y = 0f;
            if (backDir.sqrMagnitude < 0.05f) backDir = new Vector3(-0.6f, 0f, -0.8f);
            backDir.Normalize();

            // 轻微侧偏 28°，让阿狸站在目标侧前方为小奥让出正面交互空间
            Vector3 sideDir = Quaternion.Euler(0f, 28f, 0f) * backDir;
            Vector3 stand = targetPos + sideDir * _guideStopOffset;
            stand.x = Mathf.Clamp(stand.x, farmBoundsMin.x, farmBoundsMax.x);
            stand.z = Mathf.Clamp(stand.z, farmBoundsMin.y, farmBoundsMax.y);
            stand.y = 0f;
            return stand;
        }

        private void UpdateGuidingBehavior()
        {
            if (_guideTargetTransform != null && _guideTargetTransform.gameObject.activeInHierarchy)
            {
                Vector3 livePos = new Vector3(_guideTargetTransform.position.x, 0f, _guideTargetTransform.position.z);
                if ((livePos - _guideTargetPos).sqrMagnitude > 0.04f)
                {
                    _guideTargetPos = livePos;
                    _guideStandPos = ComputeApproachStandPosition(_guideTargetPos);
                }
            }

            Vector3 aliXZ = new Vector3(transform.position.x, 0f, transform.position.z);
            Vector3 playerXZ = playerTransform != null
                ? new Vector3(playerTransform.position.x, 0f, playerTransform.position.z)
                : aliXZ;

            float distPlayerToTarget = Vector3.Distance(playerXZ, _guideTargetPos);
            float distAliToStand = Vector3.Distance(aliXZ, _guideStandPos);
            float distAliToPlayer = Vector3.Distance(aliXZ, playerXZ);
            float distAliToTarget = Vector3.Distance(aliXZ, _guideTargetPos);

            // 到达判定：小奥已经走到目标旁（无论阿狸是否刚好停稳），或超时 45 秒自动收尾
            if (distPlayerToTarget <= _guidePlayerArriveDist && (Time.time - _guideStartTime > 0.6f || distAliToStand <= 1.2f))
            {
                CompleteGuideArrival();
                return;
            }
            if (Time.time - _guideStartTime > 45f)
            {
                StopGuiding(true);
                return;
            }

            // 阿狸已先抵达目标旁：转身面向小奥并挥手等待
            if (distAliToStand <= 0.35f)
            {
                if (!_guideAliReachedSpot)
                {
                    _guideAliReachedSpot = true;
                    SetStatusBubble($"到啦！{CurrentGuideTargetLabel}在这里，过来吧～");
                    PlayHappyHop();
                }

                FaceDirection(playerXZ - aliXZ);
                AnimateIdleAndSpeaking();
                return;
            }

            // 温柔防丢机制：如果阿狸领先小奥太远（且阿狸离目标更近），停下回头等小奥跟上
            if (!_guideWaitingForPlayer && distAliToPlayer > guideWaitPlayerDist && distAliToTarget < distPlayerToTarget)
            {
                _guideWaitingForPlayer = true;
                SetStatusBubble($"小奥跟上来呀～{CurrentGuideTargetLabel}就在前面！");
                if (Time.time - _lastWaitHopTime > 3.2f)
                {
                    _lastWaitHopTime = Time.time;
                    PlayHappyHop();
                }
            }
            else if (_guideWaitingForPlayer && distAliToPlayer <= guideResumePlayerDist)
            {
                _guideWaitingForPlayer = false;
                SetStatusBubble($"跟我走！带你去找{CurrentGuideTargetLabel} →");
            }

            if (_guideWaitingForPlayer)
            {
                FaceDirection(playerXZ - aliXZ);
                AnimateIdleAndSpeaking();
                return;
            }

            // 沿平滑绕障方向欢快小跑带路
            Vector3 desiredDir = (_guideStandPos - aliXZ).normalized;
            Vector3 steerDir = ComputeSteeredDirection(aliXZ, desiredDir);

            float stepDist = Mathf.Min(guideMoveSpeed * Time.deltaTime, distAliToStand);
            Vector3 nextPos = aliXZ + steerDir * stepDist;
            nextPos.x = Mathf.Clamp(nextPos.x, farmBoundsMin.x, farmBoundsMax.x);
            nextPos.z = Mathf.Clamp(nextPos.z, farmBoundsMin.y, farmBoundsMax.y);
            nextPos.y = 0f;
            transform.position = nextPos;

            FaceDirection(steerDir);
            AnimateGuideTrot();
        }

        private Vector3 ComputeSteeredDirection(Vector3 currentPos, Vector3 desiredDir)
        {
            Vector3 rayOrigin = currentPos + Vector3.up * 0.65f;
            if (!IsBlockedAhead(rayOrigin, desiredDir, 1.05f))
            {
                return desiredDir;
            }

            float[] testAngles = { 35f, -35f, 65f, -65f, 95f, -95f };
            for (int i = 0; i < testAngles.Length; i++)
            {
                Vector3 candidate = Quaternion.Euler(0f, testAngles[i], 0f) * desiredDir;
                if (!IsBlockedAhead(rayOrigin, candidate, 1.15f))
                {
                    return candidate.normalized;
                }
            }

            return desiredDir;
        }

        private bool IsBlockedAhead(Vector3 origin, Vector3 dir, float distance)
        {
            RaycastHit[] hits = Physics.SphereCastAll(origin, 0.36f, dir, distance, ~0, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < hits.Length; i++)
            {
                Collider col = hits[i].collider;
                if (col == null) continue;
                Transform t = col.transform;
                if (t.IsChildOf(transform) || t == transform) continue;
                if (playerTransform != null && (t.IsChildOf(playerTransform) || t == playerTransform)) continue;
                if (_guideTargetTransform != null && (t.IsChildOf(_guideTargetTransform) || t == _guideTargetTransform)) continue;
                if (col.gameObject.name.Contains("Ground")) continue;
                return true;
            }
            return false;
        }

        private void CompleteGuideArrival()
        {
            string label = CurrentGuideTargetLabel;
            string hint = _guideArrivalHint;
            StopGuiding(false);

            if (playerTransform != null)
            {
                FaceDirection(playerTransform.position - transform.position);
            }
            SetStatusBubble($"找到{label}啦！{hint}");
            PlayHappyHop();
            OnGuideArrived?.Invoke($"小狸带你找到「{label}」啦！{hint}");
            StartCoroutine(ResetBubbleAfterArrivalRoutine());
        }

        private IEnumerator ResetBubbleAfterArrivalRoutine()
        {
            yield return new WaitForSeconds(4.2f);
            if (!IsGuiding && !_isSpeaking)
            {
                SetStatusBubble("阿狸（按住 V 跟我说话）");
            }
        }

        private void FaceDirection(Vector3 dir)
        {
            dir.y = 0f;
            if (dir.sqrMagnitude < 0.01f) return;
            Quaternion targetRot = Quaternion.LookRotation(dir.normalized, Vector3.up);
            transform.rotation = Quaternion.Slerp(transform.rotation, targetRot, Time.deltaTime * 8f);
        }

        private void AnimateGuideTrot()
        {
            if (visualBody == null || _isHopping) return;
            _guideWalkAnimTime += Time.deltaTime * 13f;
            float bobY = Mathf.Abs(Mathf.Sin(_guideWalkAnimTime)) * 0.16f;
            visualBody.localPosition = _bodyBasePos + new Vector3(0f, bobY, 0f);
        }

        private void EnsureAliGuideTrail()
        {
            if (_aliGuideTrail != null) return;

            if (_aliTrailMat == null)
            {
                _aliTrailMat = FarmVfxHelper.CreateUrpVfxMaterial(
                    FarmVfxHelper.GetSoftOrbTexture(),
                    new Color(1.55f, 1.32f, 0.45f, 0.95f),
                    true);
            }
            if (_beaconSparkleMat == null)
            {
                _beaconSparkleMat = FarmVfxHelper.CreateUrpVfxMaterial(
                    FarmVfxHelper.GetSoftStarTexture(),
                    new Color(1.85f, 1.65f, 0.72f, 1f),
                    true);
            }

            GameObject trailObj = new GameObject("AliGuideTrail");
            trailObj.transform.SetParent(transform, false);
            trailObj.transform.localPosition = new Vector3(0f, 0.22f, -0.18f);

            _aliGuideTrail = trailObj.AddComponent<TrailRenderer>();
            _aliGuideTrail.time = 1.25f;
            _aliGuideTrail.minVertexDistance = 0.08f;
            _aliGuideTrail.numCornerVertices = 4;
            _aliGuideTrail.numCapVertices = 4;
            _aliGuideTrail.shadowCastingMode = ShadowCastingMode.Off;
            _aliGuideTrail.receiveShadows = false;
            _aliGuideTrail.sharedMaterial = _aliTrailMat;
            _aliGuideTrail.widthCurve = new AnimationCurve(
                new Keyframe(0f, 0.26f),
                new Keyframe(0.45f, 0.16f),
                new Keyframe(1f, 0f));

            Gradient grad = new Gradient();
            grad.SetKeys(
                new[]
                {
                    new GradientColorKey(new Color(1f, 0.88f, 0.34f), 0f),
                    new GradientColorKey(new Color(1f, 0.68f, 0.24f), 0.6f),
                    new GradientColorKey(Color.white, 1f)
                },
                new[]
                {
                    new GradientAlphaKey(0.85f, 0f),
                    new GradientAlphaKey(0.42f, 0.6f),
                    new GradientAlphaKey(0f, 1f)
                });
            _aliGuideTrail.colorGradient = grad;
            _aliGuideTrail.emitting = false;

            GameObject sparkObj = new GameObject("AliGuideSparkles");
            sparkObj.transform.SetParent(transform, false);
            sparkObj.transform.localPosition = new Vector3(0f, 0.35f, -0.12f);

            _aliGuideSparkles = sparkObj.AddComponent<ParticleSystem>();
            _aliGuideSparkles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = _aliGuideSparkles.main;
            main.loop = true;
            main.playOnAwake = false;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.75f, 1.15f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.15f, 0.45f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.18f, 0.34f);
            main.startColor = new ParticleSystem.MinMaxGradient(
                new Color(1f, 0.90f, 0.36f, 1f),
                new Color(1f, 0.72f, 0.26f, 1f));
            main.gravityModifier = -0.12f;
            main.maxParticles = 48;

            var em = _aliGuideSparkles.emission;
            em.enabled = false;
            em.rateOverTime = 14f;

            var sh = _aliGuideSparkles.shape;
            sh.enabled = true;
            sh.shapeType = ParticleSystemShapeType.Sphere;
            sh.radius = 0.22f;

            var colLife = _aliGuideSparkles.colorOverLifetime;
            colLife.enabled = true;
            Gradient pGrad = new Gradient();
            pGrad.SetKeys(
                new[] { new GradientColorKey(new Color(1f, 0.92f, 0.42f), 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.2f), new GradientAlphaKey(0f, 1f) });
            colLife.color = new ParticleSystem.MinMaxGradient(pGrad);

            ParticleSystemRenderer psr = sparkObj.GetComponent<ParticleSystemRenderer>();
            if (psr != null)
            {
                psr.renderMode = ParticleSystemRenderMode.Billboard;
                psr.sharedMaterial = _beaconSparkleMat;
                psr.shadowCastingMode = ShadowCastingMode.Off;
                psr.receiveShadows = false;
            }
        }

        private void SetAliGuideTrailActive(bool active)
        {
            if (_aliGuideTrail != null)
            {
                if (active) _aliGuideTrail.Clear();
                _aliGuideTrail.emitting = active;
            }
            if (_aliGuideSparkles != null)
            {
                var em = _aliGuideSparkles.emission;
                em.enabled = active;
                if (active) _aliGuideSparkles.Play();
                else _aliGuideSparkles.Stop(true, ParticleSystemStopBehavior.StopEmitting);
            }
        }

        private void EnsureBeaconObject()
        {
            if (_beaconRoot != null) return;

            _beaconRoot = new GameObject("AliGuideBeacon");

            if (_beaconArrowMat == null)
            {
                _beaconArrowMat = FarmVfxHelper.CreateUrpEmissiveMaterial(
                    new Color(1f, 0.86f, 0.24f, 1f),
                    new Color(1f, 0.74f, 0.14f) * 2.15f);
            }
            if (_beaconBeamOuterMat == null)
            {
                _beaconBeamOuterMat = FarmVfxHelper.CreateUrpVfxMaterial(
                    FarmVfxHelper.GetVerticalBeamTexture(),
                    new Color(1.0f, 0.84f, 0.28f, 0.48f),
                    true);
            }
            if (_beaconBeamCoreMat == null)
            {
                _beaconBeamCoreMat = FarmVfxHelper.CreateUrpVfxMaterial(
                    FarmVfxHelper.GetVerticalBeamTexture(),
                    new Color(1.0f, 0.95f, 0.62f, 0.62f),
                    true);
            }
            if (_beaconRingMat == null)
            {
                _beaconRingMat = FarmVfxHelper.CreateUrpVfxMaterial(
                    FarmVfxHelper.GetGlowRingTexture(),
                    new Color(1.45f, 1.15f, 0.34f, 0.96f),
                    true);
            }
            if (_beaconSparkleMat == null)
            {
                _beaconSparkleMat = FarmVfxHelper.CreateUrpVfxMaterial(
                    FarmVfxHelper.GetSoftStarTexture(),
                    new Color(1.85f, 1.65f, 0.72f, 1f),
                    true);
            }

            // 1. 冲天暖金半透明光柱（外层柔光柱 + 内层高光核心柱，跨越全农场一眼可见）
            Mesh beamMesh = FarmVfxHelper.GetOpenBeamCylinderMesh();

            GameObject outerBeam = new GameObject("BeaconOuterBeam");
            outerBeam.transform.SetParent(_beaconRoot.transform, false);
            outerBeam.transform.localPosition = Vector3.zero;
            outerBeam.transform.localScale = new Vector3(2.05f, 5.6f, 2.05f);
            outerBeam.AddComponent<MeshFilter>().sharedMesh = beamMesh;
            MeshRenderer outerMr = outerBeam.AddComponent<MeshRenderer>();
            outerMr.sharedMaterial = _beaconBeamOuterMat;
            outerMr.shadowCastingMode = ShadowCastingMode.Off;
            outerMr.receiveShadows = false;
            _beaconOuterBeam = outerBeam.transform;

            GameObject coreBeam = new GameObject("BeaconCoreBeam");
            coreBeam.transform.SetParent(_beaconRoot.transform, false);
            coreBeam.transform.localPosition = Vector3.zero;
            coreBeam.transform.localScale = new Vector3(0.86f, 4.8f, 0.86f);
            coreBeam.AddComponent<MeshFilter>().sharedMesh = beamMesh;
            MeshRenderer coreMr = coreBeam.AddComponent<MeshRenderer>();
            coreMr.sharedMaterial = _beaconBeamCoreMat;
            coreMr.shadowCastingMode = ShadowCastingMode.Off;
            coreMr.receiveShadows = false;
            _beaconCoreBeam = coreBeam.transform;

            // 2. 地面主魔法光环（贴地旋转呼吸）
            GameObject baseRing = GameObject.CreatePrimitive(PrimitiveType.Quad);
            baseRing.name = "BeaconBaseRing";
            baseRing.transform.SetParent(_beaconRoot.transform, false);
            baseRing.transform.localPosition = new Vector3(0f, 0.05f, 0f);
            baseRing.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            baseRing.transform.localScale = new Vector3(2.35f, 2.35f, 1f);
            MeshRenderer baseRingMr = baseRing.GetComponent<MeshRenderer>();
            baseRingMr.sharedMaterial = _beaconRingMat;
            baseRingMr.shadowCastingMode = ShadowCastingMode.Off;
            baseRingMr.receiveShadows = false;
            Collider brCol = baseRing.GetComponent<Collider>();
            if (brCol != null) Destroy(brCol);
            _beaconBaseRing = baseRing.transform;

            // 3. 双层向外扩散的声呐脉冲波纹环
            for (int i = 0; i < _beaconRipples.Length; i++)
            {
                GameObject rip = GameObject.CreatePrimitive(PrimitiveType.Quad);
                rip.name = $"BeaconRipple_{i}";
                rip.transform.SetParent(_beaconRoot.transform, false);
                rip.transform.localPosition = new Vector3(0f, 0.06f + i * 0.01f, 0f);
                rip.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
                rip.transform.localScale = new Vector3(1.5f, 1.5f, 1f);
                Material ripMat = FarmVfxHelper.CreateUrpVfxMaterial(
                    FarmVfxHelper.GetGlowRingTexture(),
                    new Color(1.55f, 1.28f, 0.36f, 0.9f),
                    true);
                MeshRenderer ripMr = rip.GetComponent<MeshRenderer>();
                ripMr.sharedMaterial = ripMat;
                ripMr.shadowCastingMode = ShadowCastingMode.Off;
                ripMr.receiveShadows = false;
                Collider rCol = rip.GetComponent<Collider>();
                if (rCol != null) Destroy(rCol);
                _beaconRipples[i] = rip.transform;
                _beaconRippleMats[i] = ripMat;
            }

            // 4. 高空悬浮大号向下发光指引箭头 + 旋转金星晶钻（清晰高于栅栏与道具）
            GameObject pointerGroup = new GameObject("BeaconPointerGroup");
            pointerGroup.transform.SetParent(_beaconRoot.transform, false);
            pointerGroup.transform.localPosition = new Vector3(0f, 2.25f, 0f);
            _beaconPointerGroup = pointerGroup.transform;

            GameObject arrowHead = new GameObject("BeaconArrowHead");
            arrowHead.transform.SetParent(pointerGroup.transform, false);
            arrowHead.transform.localPosition = new Vector3(0f, -0.15f, 0f);
            arrowHead.transform.localScale = new Vector3(0.82f, 0.78f, 0.82f);
            arrowHead.AddComponent<MeshFilter>().sharedMesh = FarmVfxHelper.GetDownwardArrowHeadMesh();
            MeshRenderer headMr = arrowHead.AddComponent<MeshRenderer>();
            headMr.sharedMaterial = _beaconArrowMat;
            headMr.shadowCastingMode = ShadowCastingMode.Off;

            GameObject arrowStem = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            arrowStem.name = "BeaconArrowStem";
            arrowStem.transform.SetParent(pointerGroup.transform, false);
            arrowStem.transform.localPosition = new Vector3(0f, 0.72f, 0f);
            arrowStem.transform.localScale = new Vector3(0.24f, 0.34f, 0.24f);
            arrowStem.GetComponent<Renderer>().sharedMaterial = _beaconArrowMat;
            Collider stemCol = arrowStem.GetComponent<Collider>();
            if (stemCol != null) Destroy(stemCol);

            GameObject diamond = GameObject.CreatePrimitive(PrimitiveType.Cube);
            diamond.name = "BeaconDiamond";
            diamond.transform.SetParent(pointerGroup.transform, false);
            diamond.transform.localPosition = new Vector3(0f, 1.38f, 0f);
            diamond.transform.localRotation = Quaternion.Euler(45f, 45f, 45f);
            diamond.transform.localScale = new Vector3(0.32f, 0.32f, 0.32f);
            diamond.GetComponent<Renderer>().sharedMaterial = _beaconArrowMat;
            Collider dCol = diamond.GetComponent<Collider>();
            if (dCol != null) Destroy(dCol);
            _beaconDiamond = diamond.transform;

            // 5. 螺旋升空的金色星光粒子柱
            GameObject sparkObj = new GameObject("BeaconSparkles");
            sparkObj.transform.SetParent(_beaconRoot.transform, false);
            sparkObj.transform.localPosition = new Vector3(0f, 0.15f, 0f);

            _beaconSparkles = sparkObj.AddComponent<ParticleSystem>();
            _beaconSparkles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = _beaconSparkles.main;
            main.loop = true;
            main.playOnAwake = true;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.startLifetime = new ParticleSystem.MinMaxCurve(1.4f, 2.2f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.2f, 0.5f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.22f, 0.44f);
            main.startColor = new ParticleSystem.MinMaxGradient(
                new Color(1f, 0.92f, 0.38f, 1f),
                new Color(1f, 0.76f, 0.22f, 1f));
            main.maxParticles = 90;

            var em = _beaconSparkles.emission;
            em.enabled = true;
            em.rateOverTime = 24f;

            var sh = _beaconSparkles.shape;
            sh.enabled = true;
            sh.shapeType = ParticleSystemShapeType.Circle;
            sh.radius = 1.05f;
            sh.radiusThickness = 0.65f;
            sh.rotation = new Vector3(-90f, 0f, 0f);

            var vel = _beaconSparkles.velocityOverLifetime;
            vel.enabled = true;
            vel.x = new ParticleSystem.MinMaxCurve(0f);
            vel.y = new ParticleSystem.MinMaxCurve(1.85f);
            vel.z = new ParticleSystem.MinMaxCurve(0f);
            vel.orbitalX = new ParticleSystem.MinMaxCurve(0f);
            vel.orbitalY = new ParticleSystem.MinMaxCurve(1.1f);
            vel.orbitalZ = new ParticleSystem.MinMaxCurve(0f);
            vel.radial = new ParticleSystem.MinMaxCurve(0f);
            vel.speedModifier = new ParticleSystem.MinMaxCurve(1f);

            var colLife = _beaconSparkles.colorOverLifetime;
            colLife.enabled = true;
            Gradient sGrad = new Gradient();
            sGrad.SetKeys(
                new[]
                {
                    new GradientColorKey(new Color(1f, 0.88f, 0.30f), 0f),
                    new GradientColorKey(new Color(1f, 0.98f, 0.72f), 0.5f),
                    new GradientColorKey(Color.white, 1f)
                },
                new[]
                {
                    new GradientAlphaKey(0f, 0f),
                    new GradientAlphaKey(1f, 0.18f),
                    new GradientAlphaKey(0.85f, 0.72f),
                    new GradientAlphaKey(0f, 1f)
                });
            colLife.color = new ParticleSystem.MinMaxGradient(sGrad);

            var sizeLife = _beaconSparkles.sizeOverLifetime;
            sizeLife.enabled = true;
            sizeLife.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(
                new Keyframe(0f, 0.3f),
                new Keyframe(0.25f, 1f),
                new Keyframe(1f, 0f)));

            ParticleSystemRenderer psr = sparkObj.GetComponent<ParticleSystemRenderer>();
            if (psr != null)
            {
                psr.renderMode = ParticleSystemRenderMode.Billboard;
                psr.sharedMaterial = _beaconSparkleMat;
                psr.shadowCastingMode = ShadowCastingMode.Off;
                psr.receiveShadows = false;
            }

            // 6. 暖金环境点光源照亮目标区域
            GameObject lightObj = new GameObject("BeaconPointLight");
            lightObj.transform.SetParent(_beaconRoot.transform, false);
            lightObj.transform.localPosition = new Vector3(0f, 1.35f, 0f);
            _beaconLight = lightObj.AddComponent<Light>();
            _beaconLight.type = LightType.Point;
            _beaconLight.color = new Color(1f, 0.84f, 0.34f);
            _beaconLight.range = 7.2f;
            _beaconLight.intensity = 2.8f;

            _beaconRoot.SetActive(false);
        }

        private void UpdateGuideBeacon()
        {
            if (_beaconRoot == null || !_beaconRoot.activeSelf) return;
            _beaconRoot.transform.position = new Vector3(_guideTargetPos.x, 0.04f, _guideTargetPos.z);

            float t = Time.time;

            if (_beaconOuterBeam != null)
            {
                float w = 1.95f + Mathf.Sin(t * 3.4f) * 0.22f;
                _beaconOuterBeam.localScale = new Vector3(w, 5.6f, w);
                _beaconOuterBeam.Rotate(Vector3.up, 34f * Time.deltaTime, Space.Self);
            }
            if (_beaconCoreBeam != null)
            {
                float cw = 0.80f + Mathf.Cos(t * 4.2f) * 0.14f;
                _beaconCoreBeam.localScale = new Vector3(cw, 4.8f, cw);
                _beaconCoreBeam.Rotate(Vector3.up, -52f * Time.deltaTime, Space.Self);
            }
            if (_beaconBaseRing != null)
            {
                float pulse = 2.25f + Mathf.Sin(t * 4.2f) * 0.28f;
                _beaconBaseRing.localScale = new Vector3(pulse, pulse, 1f);
                _beaconBaseRing.Rotate(Vector3.forward, 42f * Time.deltaTime, Space.Self);
            }

            // 交错向外扩散的声呐脉冲圆环
            for (int i = 0; i < _beaconRipples.Length; i++)
            {
                if (_beaconRipples[i] == null || _beaconRippleMats[i] == null) continue;
                float phase = Mathf.Repeat(t * 0.72f + i * 0.5f, 1f);
                float ease = 1f - Mathf.Pow(1f - phase, 2f);
                float scale = Mathf.Lerp(1.05f, 3.85f, ease);
                _beaconRipples[i].localScale = new Vector3(scale, scale, 1f);

                float alpha = Mathf.Sin(phase * Mathf.PI) * (1f - phase * 0.45f) * 0.92f;
                Color c = new Color(1.55f, 1.28f, 0.36f, alpha);
                _beaconRippleMats[i].color = c;
                if (_beaconRippleMats[i].HasProperty("_BaseColor"))
                {
                    _beaconRippleMats[i].SetColor("_BaseColor", c);
                }
            }

            if (_beaconPointerGroup != null)
            {
                float bobY = 2.25f + Mathf.Sin(t * 4.4f) * 0.30f;
                _beaconPointerGroup.localPosition = new Vector3(0f, bobY, 0f);
                _beaconPointerGroup.Rotate(Vector3.up, 95f * Time.deltaTime, Space.Self);
            }
            if (_beaconDiamond != null)
            {
                _beaconDiamond.Rotate(Vector3.up, 150f * Time.deltaTime, Space.World);
            }
            if (_beaconLight != null)
            {
                _beaconLight.intensity = 2.5f + Mathf.Sin(t * 4.2f) * 1.1f;
            }
        }

        private void FacePlayerAndMaybeFollow()
        {
            if (playerTransform == null) return;

            Vector3 toPlayer = playerTransform.position - transform.position;
            toPlayer.y = 0f;
            float dist = toPlayer.magnitude;

            if (dist > 0.25f)
            {
                Quaternion targetRot = Quaternion.LookRotation(toPlayer.normalized, Vector3.up);
                transform.rotation = Quaternion.Slerp(transform.rotation, targetRot, Time.deltaTime * 5f);
            }

            if (gentleFollowPlayer && dist > followStopDistance)
            {
                Vector3 step = toPlayer.normalized * followMoveSpeed * Time.deltaTime;
                transform.position += step;
            }
        }

        private void AnimateIdleAndSpeaking()
        {
            if (visualBody == null || _isHopping) return;

            if (_isSpeaking)
            {
                float bounce = Mathf.Abs(Mathf.Sin(Time.time * 9f)) * 0.14f;
                visualBody.localPosition = _bodyBasePos + new Vector3(0f, bounce, 0f);
            }
            else
            {
                float breathe = Mathf.Sin(Time.time * 2.4f) * 0.04f;
                visualBody.localPosition = _bodyBasePos + new Vector3(0f, breathe, 0f);
            }
        }

        private void BillboardBubble()
        {
            if (worldBubbleRoot == null) return;
            Camera cam = Camera.main;
            if (cam != null)
            {
                worldBubbleRoot.rotation = cam.transform.rotation;
            }
        }

        public void SetStatusBubble(string message)
        {
            if (worldBubbleText == null) return;
            string clean = string.IsNullOrEmpty(message) ? "" : message.Replace("\n", " ").Trim();
            worldBubbleText.text = clean;
            worldBubbleText.horizontalOverflow = HorizontalWrapMode.Wrap;
            worldBubbleText.verticalOverflow = VerticalWrapMode.Truncate;
            worldBubbleText.resizeTextForBestFit = true;
            worldBubbleText.resizeTextMinSize = 14;
            worldBubbleText.resizeTextMaxSize = 21;

            RectTransform txtRt = worldBubbleText.rectTransform;
            txtRt.offsetMin = new Vector2(22f, 6f);
            txtRt.offsetMax = new Vector2(-22f, -6f);

            if (worldBubbleRoot != null)
            {
                RectTransform rootRt = worldBubbleRoot.GetComponent<RectTransform>();
                if (rootRt != null)
                {
                    float estWidth = Mathf.Clamp(clean.Length * 21f + 72f, 260f, 430f);
                    rootRt.sizeDelta = new Vector2(estWidth, 54f);
                }
            }
        }

        public void SetSpeakingState(bool speaking)
        {
            _isSpeaking = speaking;
        }

        public void PlayHappyHop()
        {
            if (!gameObject.activeInHierarchy) return;
            StartCoroutine(HappyHopRoutine());
        }

        private IEnumerator HappyHopRoutine()
        {
            if (visualBody == null) yield break;
            _isHopping = true;

            for (int hop = 0; hop < 2; hop++)
            {
                float t = 0f;
                const float duration = 0.26f;
                while (t < duration)
                {
                    t += Time.deltaTime;
                    float y = Mathf.Sin(Mathf.Clamp01(t / duration) * Mathf.PI) * 0.55f;
                    visualBody.localPosition = _bodyBasePos + new Vector3(0f, y, 0f);
                    yield return null;
                }
            }

            visualBody.localPosition = _bodyBasePos;
            _isHopping = false;
        }
    }
}
