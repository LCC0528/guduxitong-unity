using System.Collections;
using GuduRehab.Core;
using UnityEngine;
using UnityEngine.UI;

namespace GuduRehab.Companion
{
    /// <summary>
    /// 农场唯一 AI 小伙伴「阿狸」控制器：待机呼吸、面向玩家、状态气泡、表扬跳动与语音播报源。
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

        private Vector3 _bodyBasePos;
        private bool _isSpeaking;
        private bool _isHopping;

        private void Awake()
        {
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
            FacePlayerAndMaybeFollow();
            AnimateIdleAndSpeaking();
            BillboardBubble();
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
