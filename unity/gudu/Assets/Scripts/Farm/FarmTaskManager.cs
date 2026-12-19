using System;
using System.Collections.Generic;
using System.Text;
using GuduRehab.AI;
using GuduRehab.Companion;
using GuduRehab.Data;
using UnityEngine;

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
        AllCompleted = 6
    }

    /// <summary>
    /// 农场六项结构化康复任务管理器（支持任意顺序独立实时勾选完成），
    /// 同步驱动蝴蝶振翅盘旋、大风车风叶持续迎风旋转与互动加速、种子袋播种→水壶浇水→36朵繁花盛开完整闭环，
    /// 并为 DeepSeek 组装实时任务进度与空间方位上下文。
    /// </summary>
    public class FarmTaskManager : MonoBehaviour
    {
        public static FarmTaskManager Instance { get; private set; }

        public const int TotalTaskCount = 6;

        public int targetAppleCount = 3;
        public Transform playerTransform;
        public AliCompanion aliCompanion;
        public FruitBasket fruitBasket;
        public Transform seedBagTransform;
        public Transform wateringCanTransform;
        public Transform flowerPatchTransform;
        public Transform windmillTransform;
        public AudioSource sfxAudioSource;
        public List<Transform> flutteringButterflies = new List<Transform>();
        public List<Transform> spinningWindmillBlades = new List<Transform>();

        private readonly List<Vector3> _butterflyCenters = new List<Vector3>();
        private readonly List<Transform> _butterflyLeftWings = new List<Transform>();
        private readonly List<Transform> _butterflyRightWings = new List<Transform>();
        private readonly List<float> _windmillBoostSpeeds = new List<float>();

        public FarmInteractable HeldSeedBag { get; private set; }
        public FarmInteractable HeldWateringCan { get; private set; }
        public bool HasSeedBag => HeldSeedBag != null && !TaskSowPatchDone;
        public bool HasWateringCan => HeldWateringCan != null;

        // 6 项独立康复任务完成状态
        public bool TaskGreetDone { get; private set; }
        public bool TaskSowPatchDone { get; private set; }
        public bool TaskBloomPatchDone { get; private set; }
        public bool TaskPickDone { get; private set; }
        public bool TaskDeliverDone { get; private set; }
        public bool TaskWindmillDone { get; private set; }

        public int CompletedTaskCount =>
            (TaskGreetDone ? 1 : 0) +
            (TaskSowPatchDone ? 1 : 0) +
            (TaskBloomPatchDone ? 1 : 0) +
            (TaskPickDone ? 1 : 0) +
            (TaskDeliverDone ? 1 : 0) +
            (TaskWindmillDone ? 1 : 0);

        public bool AllTasksCompleted => CompletedTaskCount >= TotalTaskCount;

        public FarmTaskStage CurrentStage
        {
            get
            {
                if (AllTasksCompleted) return FarmTaskStage.AllCompleted;
                if (!TaskGreetDone) return FarmTaskStage.GreetAli;
                if (!TaskSowPatchDone) return FarmTaskStage.SowFlowerField;
                if (!TaskBloomPatchDone) return FarmTaskStage.WaterAndBloomField;
                if (!TaskPickDone) return FarmTaskStage.PickApples;
                if (!TaskDeliverDone) return FarmTaskStage.DeliverToBasket;
                return FarmTaskStage.SpinWindmill;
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
            _pickClip = WavUtility.CreateChimeClip(660f, 880f, 0.16f);
            _successClip = WavUtility.CreateChimeClip(523.25f, 1046.5f, 0.35f);
        }

        private void Start()
        {
            _butterflyCenters.Clear();
            _butterflyLeftWings.Clear();
            _butterflyRightWings.Clear();

            for (int i = 0; i < flutteringButterflies.Count; i++)
            {
                Transform bf = flutteringButterflies[i];
                _butterflyCenters.Add(bf != null ? bf.position : Vector3.zero);
                ResolveButterflyWingPivots(bf, out Transform leftWing, out Transform rightWing);
                _butterflyLeftWings.Add(leftWing);
                _butterflyRightWings.Add(rightWing);
            }

            _windmillBoostSpeeds.Clear();
            for (int i = 0; i < spinningWindmillBlades.Count; i++)
            {
                _windmillBoostSpeeds.Add(0f);
            }

            OnTaskStateChanged?.Invoke();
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

        private void Update()
        {
            UpdateButterflies();
            UpdateWindmillBlades();
        }

        private void UpdateButterflies()
        {
            for (int i = 0; i < flutteringButterflies.Count && i < _butterflyCenters.Count; i++)
            {
                Transform bf = flutteringButterflies[i];
                if (bf == null) continue;

                float flapFreq = 12.5f + (i % 3) * 1.5f;
                float flapWave = Mathf.Sin(Time.time * flapFreq + i * 2.1f);
                float flapDeg = flapWave * 38f - 4f;

                Transform lw = i < _butterflyLeftWings.Count ? _butterflyLeftWings[i] : null;
                Transform rw = i < _butterflyRightWings.Count ? _butterflyRightWings[i] : null;
                if (lw != null) lw.localRotation = Quaternion.Euler(0f, 0f, -flapDeg);
                if (rw != null) rw.localRotation = Quaternion.Euler(0f, 0f, flapDeg);

                float speed = 0.68f + i * 0.10f;
                float t = Time.time * speed + i * 1.6f;
                float rx = 1.45f + (i % 2) * 0.45f;
                float rz = 0.75f + (i % 2) * 0.25f;
                float liftPulse = -flapWave * 0.035f;

                Vector3 nextPos = _butterflyCenters[i] + new Vector3(
                    Mathf.Sin(t) * rx,
                    Mathf.Sin(t * 2.1f) * 0.22f + liftPulse,
                    Mathf.Sin(t * 2f) * rz);

                Vector3 delta = nextPos - bf.position;
                Vector3 horiz = new Vector3(delta.x, 0f, delta.z);
                bf.position = nextPos;
                if (horiz.sqrMagnitude > 0.00001f)
                {
                    Quaternion lookRot = Quaternion.LookRotation(horiz.normalized, Vector3.up);
                    float pitchTilt = Mathf.Clamp(-delta.y * 28f, -12f, 12f);
                    bf.rotation = Quaternion.Slerp(bf.rotation, lookRot * Quaternion.Euler(pitchTilt, 0f, 0f), Time.deltaTime * 5f);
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
            RecordCompletedTask("greet_ali", "向小伙伴阿狸打招呼");
            PlaySfx(_successClip);
            aliCompanion?.PlayHappyHop();

            OnSystemToast?.Invoke(AllTasksCompleted
                ? "太棒了小奥！今日六项农场康复任务全部完成，阿狸为你鼓掌！"
                : "任务 1 完成！接下来去花田入口旁拿起花种子袋，给右侧花田播种吧～");
            OnTaskStateChanged?.Invoke();
        }

        public void NotifySeedBagPicked(FarmInteractable bag)
        {
            HeldSeedBag = bag;
            _stageInteractions++;
            aliCompanion?.PlayHappyHop();
            OnSystemToast?.Invoke("小奥拿起了花种子袋！快走到右边栅栏花田口按 E 撒下花种子吧～");
            OnTaskStateChanged?.Invoke();
        }

        public void NotifyFlowerPatchSeeded()
        {
            _stageInteractions++;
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
                    ? "太棒了小奥！今日六项农场康复任务全部完成！"
                    : nextHint);
            }
            OnTaskStateChanged?.Invoke();
        }

        public void NotifyWateringCanPicked(FarmInteractable can)
        {
            HeldWateringCan = can;
            _stageInteractions++;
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
            if (!TaskBloomPatchDone)
            {
                TaskBloomPatchDone = true;
                RecordCompletedTask("water_bloom_field", "提水壶浇灌花田让鲜花盛开");
                PlaySfx(_successClip);
                aliCompanion?.PlayHappyHop();

                OnSystemToast?.Invoke(AllTasksCompleted
                    ? "太棒了小奥！今日六项农场康复任务全部完成，阳光花田开满鲜花啦！"
                    : "任务 3 完成！哗啦啦～整片花田 36 朵大小不一的鲜花全部盛开啦，太美了！");
            }
            OnTaskStateChanged?.Invoke();
        }

        public void NotifyApplePicked()
        {
            ApplesInBag++;
            _stageInteractions++;
            PlaySfx(_pickClip);

            if (!TaskPickDone && TotalPickedApples >= targetAppleCount)
            {
                TaskPickDone = true;
                RecordCompletedTask("pick_apples", $"采摘 {targetAppleCount} 个成熟红苹果");
                PlaySfx(_successClip);
                aliCompanion?.PlayHappyHop();

                OnSystemToast?.Invoke(AllTasksCompleted
                    ? "恭喜小奥！今日六项农场康复任务全部完成！"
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
            PlaySfx(_pickClip);

            if (!TaskDeliverDone && ApplesDelivered >= targetAppleCount)
            {
                TaskDeliverDone = true;
                RecordCompletedTask("deliver_basket", "将红苹果放进果篮分享给阿狸");
                PlaySfx(_successClip);
                aliCompanion?.PlayHappyHop();

                OnSystemToast?.Invoke(AllTasksCompleted
                    ? "恭喜小奥！今日六项农场康复任务全部完成，阿狸为你鼓掌！"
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
                    ? "恭喜小奥！今日六项农场康复任务全部完成，你真是个了不起的小农夫！"
                    : "任务 6 完成！大风车的风叶呼呼地加速转起来啦，微风真舒服！");
                OnTaskStateChanged?.Invoke();
            }
            else
            {
                OnSystemToast?.Invoke("呼呼呼～大风车风叶又欢快地加速转了一大圈！");
            }
        }

        public void RestartAllTasks()
        {
            TaskGreetDone = false;
            TaskSowPatchDone = false;
            TaskBloomPatchDone = false;
            TaskPickDone = false;
            TaskDeliverDone = false;
            TaskWindmillDone = false;

            HeldSeedBag = null;
            HeldWateringCan = null;
            ApplesInBag = 0;
            ApplesDelivered = 0;
            CurrentStageHelpCount = 0;
            _stageInteractions = 0;
            _sessionStartTime = Time.time;
            _lastMilestoneTime = Time.time;

            for (int i = 0; i < _windmillBoostSpeeds.Count; i++) _windmillBoostSpeeds[i] = 0f;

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
            OnSystemToast?.Invoke("已重新开始农场体验！可以按住 V 跟阿狸打招呼，或去拿种子袋播种哦～");
            OnTaskStateChanged?.Invoke();
        }

        private void RecordCompletedTask(string taskCode, string taskName)
        {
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
                return "今日农场六项小任务已全部完成！可以继续跟阿狸自由聊天～";
            }
            if (!TaskGreetDone) return "任务 1：按住 V 键向阿狸打招呼";
            if (!TaskSowPatchDone) return HasSeedBag ? "任务 2：提着种子袋去右侧花田按 E 播种" : "任务 2：去花田入口旁按 E 拿起花种子袋";
            if (!TaskBloomPatchDone) return HasWateringCan ? "任务 3：提着水壶去右侧花田按 E 浇水开花" : "任务 3：去花田入口旁按 E 拿起小水壶";
            if (!TaskPickDone) return $"任务 4：去果树下按 E 采摘红苹果（{Mathf.Min(TotalPickedApples, targetAppleCount)}/{targetAppleCount}）";
            if (!TaskDeliverDone) return $"任务 5：把红苹果放进阿狸身旁的果篮（{Mathf.Min(ApplesDelivered, targetAppleCount)}/{targetAppleCount}）";
            return "任务 6：去果园入口按 E 加速转动大风车";
        }

        public string GetLiveContextForAI()
        {
            StringBuilder sb = new StringBuilder();
            sb.AppendLine($"总任务完成进度：{CompletedTaskCount}/{TotalTaskCount}");
            sb.AppendLine($"- 任务1（向阿狸打招呼）：{(TaskGreetDone ? "已完成" : "未完成")}");
            sb.AppendLine($"- 任务2（拿种子袋给右侧花田播种）：{(TaskSowPatchDone ? "已完成，已播好种子" : (HasSeedBag ? "进行中，已拿到种子袋，待去花田按E播种" : "未完成，需先拿种子袋"))}");
            sb.AppendLine($"- 任务3（拿水壶浇水让花田盛开）：{(TaskBloomPatchDone ? "已完成，满园鲜花盛开" : (HasWateringCan ? "进行中，已拿到水壶，待去花田按E浇水" : "未完成，需拿水壶给播好种的花田浇水"))}");
            sb.AppendLine($"- 任务4（采摘{targetAppleCount}个红苹果）：{(TaskPickDone ? "已完成" : $"进行中，已采 {TotalPickedApples}/{targetAppleCount}")}");
            sb.AppendLine($"- 任务5（把红苹果放进果篮）：{(TaskDeliverDone ? "已完成" : $"进行中，已放入 {ApplesDelivered}/{targetAppleCount}")}");
            sb.AppendLine($"- 任务6（加速转动果园入口大风车）：{(TaskWindmillDone ? "已完成" : "未完成")}");
            sb.AppendLine($"当前建议下一步：{GetCurrentTaskShortTitle()}");
            sb.AppendLine($"背包红苹果：{ApplesInBag}，果篮红苹果：{ApplesDelivered}，累计求助：{TotalHelpCount}次，已体验：{Mathf.RoundToInt(Time.time - _sessionStartTime)}秒");

            if (playerTransform != null)
            {
                Vector3 p = playerTransform.position;
                if (aliCompanion != null) sb.AppendLine($"阿狸位置：{DescribeRelativeDirection(p, aliCompanion.transform.position)}");
                if (!HasSeedBag && !TaskSowPatchDone && seedBagTransform != null) sb.AppendLine($"花种子袋位置：{DescribeRelativeDirection(p, seedBagTransform.position)}");
                if (!HasWateringCan && wateringCanTransform != null) sb.AppendLine($"小水壶位置：{DescribeRelativeDirection(p, wateringCanTransform.position)}");
                if (flowerPatchTransform != null) sb.AppendLine($"右侧栅栏花田位置：{DescribeRelativeDirection(p, flowerPatchTransform.position)}");
                if (fruitBasket != null) sb.AppendLine($"收获果篮位置：{DescribeRelativeDirection(p, fruitBasket.transform.position)}");
                if (windmillTransform != null) sb.AppendLine($"果园大风车位置：{DescribeRelativeDirection(p, windmillTransform.position)}");

                AppleItem nearest = FindNearestUnpickedApple(p);
                if (nearest != null) sb.AppendLine($"最近的一颗未采摘红苹果位置：{DescribeRelativeDirection(p, nearest.transform.position)}");
            }

            return sb.ToString();
        }

        public string GetOfflineContextHint(string userSpeech)
        {
            if (AllTasksCompleted)
            {
                return "小奥今天表现太棒啦！六项农场小任务全都完成啦，随时可以按住 V 键陪阿狸聊天哦！";
            }

            Vector3 p = playerTransform != null ? playerTransform.position : Vector3.zero;

            if (!TaskSowPatchDone)
            {
                if (!HasSeedBag && seedBagTransform != null)
                {
                    return $"小奥别着急，花种子袋就在你的{DescribeRelativeDirection(p, seedBagTransform.position)}，走过去按 E 拿起来就可以去花田播种啦！";
                }
                if (flowerPatchTransform != null)
                {
                    return $"小奥已经拿到花种子袋啦！栅栏花田就在你的{DescribeRelativeDirection(p, flowerPatchTransform.position)}，走过去按 E 撒下种子吧！";
                }
            }
            if (!TaskBloomPatchDone)
            {
                if (!HasWateringCan && wateringCanTransform != null)
                {
                    return $"种子播好啦！小水壶就在你的{DescribeRelativeDirection(p, wateringCanTransform.position)}，按 E 拿起来再去花田浇水就会开花哦！";
                }
                if (flowerPatchTransform != null)
                {
                    return $"快提着小水壶走到花田（在你的{DescribeRelativeDirection(p, flowerPatchTransform.position)}）按 E 浇水，满园鲜花就会盛开啦！";
                }
            }
            if (!TaskPickDone)
            {
                int left = Mathf.Max(0, targetAppleCount - TotalPickedApples);
                AppleItem nearest = FindNearestUnpickedApple(p);
                string dirText = nearest != null ? DescribeRelativeDirection(p, nearest.transform.position) : "前面的果树下";
                return $"我们还需要再摘 {left} 个红苹果，最近的一颗就在你的{dirText}，走过去按 E 键就能摘下来啦！";
            }
            if (!TaskDeliverDone && fruitBasket != null)
            {
                return $"红苹果摘够啦！现在走到我身旁的果篮（在你的{DescribeRelativeDirection(p, fruitBasket.transform.position)}），按 E 键放进去吧！";
            }
            if (!TaskWindmillDone && windmillTransform != null)
            {
                return $"最后去果园入口的大风车（在你的{DescribeRelativeDirection(p, windmillTransform.position)}），按 E 键让风叶加速转起来就大功告成啦！";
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
