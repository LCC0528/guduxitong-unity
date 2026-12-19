using GuduRehab.AI;
using GuduRehab.Player;
using UnityEngine;

namespace GuduRehab.Farm
{
    /// <summary>
    /// 农场可交互物体基类（果子、果篮继承此类；也可直接挂载作为水壶等趣味彩蛋交互道具）。
    /// </summary>
    public class FarmInteractable : MonoBehaviour
    {
        public string defaultPrompt = "按 E 交互";
        public float customRange = 2.8f;
        public float highlightScaleMultiplier = 1.18f;

        [Header("Bonus Prop Mode (e.g. Watering Can)")]
        public string bonusToastMessage = "";
        public AudioSource bonusSfxSource;

        private Vector3 _baseScale;
        private bool _highlighted;
        private float _bonusCooldownUntil;
        private AudioClip _bonusChime;

        public virtual bool CanInteract => string.IsNullOrEmpty(bonusToastMessage) || Time.time >= _bonusCooldownUntil;
        public float CustomRange => customRange;

        protected virtual void Awake()
        {
            _baseScale = transform.localScale;
            if (!string.IsNullOrEmpty(bonusToastMessage))
            {
                _bonusChime = WavUtility.CreateChimeClip(480f, 760f, 0.22f);
            }
        }

        protected virtual void Update()
        {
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
            return defaultPrompt;
        }

        public virtual void Interact(PlayerController player)
        {
            if (string.IsNullOrEmpty(bonusToastMessage) || Time.time < _bonusCooldownUntil) return;
            _bonusCooldownUntil = Time.time + 1.5f;

            if (bonusSfxSource != null && _bonusChime != null)
            {
                bonusSfxSource.PlayOneShot(_bonusChime, 0.7f);
            }
            FarmTaskManager.Instance?.aliCompanion?.PlayHappyHop();
            FarmTaskManager.Instance?.NotifyBonusInteraction(bonusToastMessage);
        }
    }
}
