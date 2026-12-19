using System;
using System.Collections;
using GuduRehab.Core;
using UnityEngine;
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
        private Transform _beaconRing;
        private Transform _beaconDiamond;
        private static Material _beaconMat;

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
            }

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
                _beaconRoot.SetActive(false);
            }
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

        private void EnsureBeaconObject()
        {
            if (_beaconRoot != null) return;

            _beaconRoot = new GameObject("AliGuideBeacon");

            if (_beaconMat == null)
            {
                Shader shader = Shader.Find("Universal Render Pipeline/Lit")
                                ?? Shader.Find("Universal Render Pipeline/Simple Lit")
                                ?? Shader.Find("Standard");
                _beaconMat = new Material(shader);
                Color gold = new Color(1f, 0.84f, 0.24f, 1f);
                _beaconMat.color = gold;
                if (_beaconMat.HasProperty("_BaseColor")) _beaconMat.SetColor("_BaseColor", gold);
                if (_beaconMat.HasProperty("_EmissionColor"))
                {
                    _beaconMat.EnableKeyword("_EMISSION");
                    _beaconMat.SetColor("_EmissionColor", new Color(1f, 0.72f, 0.14f) * 1.4f);
                }
                if (_beaconMat.HasProperty("_Smoothness")) _beaconMat.SetFloat("_Smoothness", 0.35f);
            }

            // 地面扁平发光圆盘光环
            GameObject ring = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            ring.name = "BeaconRing";
            ring.transform.SetParent(_beaconRoot.transform, false);
            ring.transform.localPosition = new Vector3(0f, 0.03f, 0f);
            ring.transform.localScale = new Vector3(1.45f, 0.025f, 1.45f);
            ring.GetComponent<Renderer>().sharedMaterial = _beaconMat;
            Collider ringCol = ring.GetComponent<Collider>();
            if (ringCol != null) Destroy(ringCol);
            _beaconRing = ring.transform;

            // 上方悬浮旋转金菱形指引标
            GameObject diamond = GameObject.CreatePrimitive(PrimitiveType.Cube);
            diamond.name = "BeaconDiamond";
            diamond.transform.SetParent(_beaconRoot.transform, false);
            diamond.transform.localPosition = new Vector3(0f, 1.45f, 0f);
            diamond.transform.localRotation = Quaternion.Euler(45f, 45f, 45f);
            diamond.transform.localScale = new Vector3(0.32f, 0.32f, 0.32f);
            diamond.GetComponent<Renderer>().sharedMaterial = _beaconMat;
            Collider dCol = diamond.GetComponent<Collider>();
            if (dCol != null) Destroy(dCol);
            _beaconDiamond = diamond.transform;

            _beaconRoot.SetActive(false);
        }

        private void UpdateGuideBeacon()
        {
            if (_beaconRoot == null || !_beaconRoot.activeSelf) return;
            _beaconRoot.transform.position = new Vector3(_guideTargetPos.x, 0.04f, _guideTargetPos.z);

            if (_beaconRing != null)
            {
                float pulse = 1.25f + Mathf.Sin(Time.time * 4.5f) * 0.22f;
                _beaconRing.localScale = new Vector3(pulse, 0.025f, pulse);
            }
            if (_beaconDiamond != null)
            {
                float floatY = 1.42f + Mathf.Sin(Time.time * 3.8f) * 0.22f;
                _beaconDiamond.localPosition = new Vector3(0f, floatY, 0f);
                _beaconDiamond.Rotate(Vector3.up, 110f * Time.deltaTime, Space.World);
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
            if (worldBubbleText != null)
            {
                worldBubbleText.text = message;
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
