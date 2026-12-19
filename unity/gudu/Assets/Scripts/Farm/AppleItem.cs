using System.Collections;
using GuduRehab.Player;
using UnityEngine;

namespace GuduRehab.Farm
{
    /// <summary>
    /// 农场红苹果：靠近按 E 采摘，带飞入吸收动画与任务计数联动。
    /// </summary>
    public class AppleItem : FarmInteractable
    {
        public string appleLabel = "成熟红苹果";
        public bool IsPicked { get; private set; }

        private Vector3 _initialPosition;
        private Vector3 _initialScale;
        private bool _isPicking;

        public override bool CanInteract => !IsPicked && !_isPicking;
        protected override bool SuppressScaleReset => _isPicking;

        protected override void Awake()
        {
            base.Awake();
            _initialPosition = transform.position;
            _initialScale = transform.localScale;
            defaultPrompt = $"按 E 采摘 {appleLabel}";
        }

        public override string GetPromptText()
        {
            FarmTaskManager mgr = FarmTaskManager.Instance;
            if (mgr != null && mgr.CurrentStage == FarmTaskStage.GreetAli)
            {
                return $"按 E 采摘 {appleLabel}（提示：也可以先按住 V 跟阿狸打招呼哦）";
            }
            return $"按 E 采摘 {appleLabel}";
        }

        public override void Interact(PlayerController player)
        {
            if (!CanInteract) return;
            _isPicking = true;
            SetHighlighted(false);
            StartCoroutine(PickAnimationRoutine(player.transform));
        }

        private IEnumerator PickAnimationRoutine(Transform playerTransform)
        {
            Vector3 startPos = transform.position;
            Vector3 startScale = transform.localScale;
            float elapsed = 0f;
            const float duration = 0.28f;

            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / duration);
                Vector3 targetPos = playerTransform.position + Vector3.up * 1.1f;
                Vector3 mid = Vector3.Lerp(startPos, targetPos, t);
                mid.y += Mathf.Sin(t * Mathf.PI) * 0.7f;
                transform.position = mid;
                transform.localScale = Vector3.Lerp(startScale, Vector3.zero, t);
                yield return null;
            }

            IsPicked = true;
            _isPicking = false;
            gameObject.SetActive(false);

            FarmTaskManager.Instance?.NotifyApplePicked();
        }

        public void ResetApple()
        {
            StopAllCoroutines();
            IsPicked = false;
            _isPicking = false;
            transform.position = _initialPosition;
            transform.localScale = _initialScale;
            gameObject.SetActive(true);
        }
    }
}
