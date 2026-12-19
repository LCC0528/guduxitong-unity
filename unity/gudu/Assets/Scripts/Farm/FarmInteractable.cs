using GuduRehab.Player;
using UnityEngine;

namespace GuduRehab.Farm
{
    /// <summary>
    /// 农场可交互物体基类（果子、果篮等均继承此类）。
    /// </summary>
    public abstract class FarmInteractable : MonoBehaviour
    {
        public string defaultPrompt = "按 E 交互";
        public float customRange = 2.8f;
        public float highlightScaleMultiplier = 1.18f;

        private Vector3 _baseScale;
        private bool _highlighted;

        public virtual bool CanInteract => true;
        public float CustomRange => customRange;

        protected virtual void Awake()
        {
            _baseScale = transform.localScale;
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

        public abstract void Interact(PlayerController player);
    }
}
