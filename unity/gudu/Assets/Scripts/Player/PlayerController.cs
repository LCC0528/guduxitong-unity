using System;
using GuduRehab.Farm;
using GuduRehab.UI;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace GuduRehab.Player
{
    /// <summary>
    /// 玩家角色（小奥）控制器：完全基于 Unity 6 New Input System（WASD/方向键移动 + E 交互）。
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    public class PlayerController : MonoBehaviour
    {
        public float moveSpeed = 5.5f;
        public float turnSpeed = 12f;
        public float interactRange = 2.8f;
        public Vector2 farmBoundsMin = new Vector2(-13.5f, -11.5f);
        public Vector2 farmBoundsMax = new Vector2(13.5f, 11.5f);
        public Transform visualRoot;

        public FarmInteractable CurrentFocused { get; private set; }
        public event Action<string> OnInteractPromptChanged;

        private CharacterController _controller;
        private float _bobTimer;
        private Vector3 _visualBasePos;
        private string _lastPrompt = "";

        private void Awake()
        {
            _controller = GetComponent<CharacterController>();
            if (visualRoot != null)
            {
                _visualBasePos = visualRoot.localPosition;
            }
        }

        public void SetDisplayName(string displayName)
        {
            if (string.IsNullOrWhiteSpace(displayName)) return;
            Text[] labels = GetComponentsInChildren<Text>(true);
            for (int i = 0; i < labels.Length; i++)
            {
                if (labels[i] != null)
                {
                    labels[i].text = displayName.Trim();
                }
            }
        }

        public static bool IsTypingInUI()
        {
            if (FarmHUDController.IsProfileModalOpen) return true;
            if (EventSystem.current == null) return false;
            GameObject selected = EventSystem.current.currentSelectedGameObject;
            if (selected == null) return false;
            return selected.GetComponent<InputField>() != null;
        }

        private void Update()
        {
            if (IsTypingInUI())
            {
                UpdateVisualBob(false);
                return;
            }

            HandleMovement();
            ScanNearestInteractable();
            HandleInteractInput();
        }

        private void HandleMovement()
        {
            Keyboard kb = Keyboard.current;
            if (kb == null) return;

            float h = 0f;
            float v = 0f;
            if (kb.aKey.isPressed || kb.leftArrowKey.isPressed) h -= 1f;
            if (kb.dKey.isPressed || kb.rightArrowKey.isPressed) h += 1f;
            if (kb.sKey.isPressed || kb.downArrowKey.isPressed) v -= 1f;
            if (kb.wKey.isPressed || kb.upArrowKey.isPressed) v += 1f;

            Vector3 dir = new Vector3(h, 0f, v);
            bool moving = dir.sqrMagnitude > 0.01f;

            if (moving)
            {
                dir.Normalize();
                Vector3 motion = dir * moveSpeed * Time.deltaTime;
                motion.y = -2f * Time.deltaTime; // 保持贴地
                _controller.Move(motion);

                // 限制在农场围栏范围内
                Vector3 pos = transform.position;
                pos.x = Mathf.Clamp(pos.x, farmBoundsMin.x, farmBoundsMax.x);
                pos.z = Mathf.Clamp(pos.z, farmBoundsMin.y, farmBoundsMax.y);
                transform.position = pos;

                Quaternion targetRot = Quaternion.LookRotation(dir, Vector3.up);
                transform.rotation = Quaternion.Slerp(transform.rotation, targetRot, turnSpeed * Time.deltaTime);
            }
            else
            {
                _controller.Move(new Vector3(0f, -2f * Time.deltaTime, 0f));
            }

            UpdateVisualBob(moving);
        }

        private void UpdateVisualBob(bool moving)
        {
            if (visualRoot == null) return;
            if (moving)
            {
                _bobTimer += Time.deltaTime * 11f;
                float bobY = Mathf.Abs(Mathf.Sin(_bobTimer)) * 0.12f;
                visualRoot.localPosition = _visualBasePos + new Vector3(0f, bobY, 0f);
            }
            else
            {
                visualRoot.localPosition = Vector3.Lerp(visualRoot.localPosition, _visualBasePos, Time.deltaTime * 10f);
            }
        }

        private void ScanNearestInteractable()
        {
            FarmInteractable[] all = FindObjectsByType<FarmInteractable>();
            FarmInteractable best = null;
            int bestPriority = int.MinValue;
            float bestDist = float.MaxValue;

            for (int i = 0; i < all.Length; i++)
            {
                FarmInteractable item = all[i];
                if (item == null || !item.isActiveAndEnabled || !item.CanInteract) continue;

                float dist = Vector3.Distance(
                    new Vector3(transform.position.x, 0f, transform.position.z),
                    new Vector3(item.transform.position.x, 0f, item.transform.position.z));

                float allowedRange = item.CustomRange > 0f ? item.CustomRange : interactRange;
                if (dist <= allowedRange)
                {
                    int prio = item.GetInteractionPriority();
                    if (prio > bestPriority || (prio == bestPriority && dist < bestDist))
                    {
                        bestPriority = prio;
                        bestDist = dist;
                        best = item;
                    }
                }
            }

            if (CurrentFocused != best)
            {
                if (CurrentFocused != null) CurrentFocused.SetHighlighted(false);
                CurrentFocused = best;
                if (CurrentFocused != null) CurrentFocused.SetHighlighted(true);
            }

            string prompt = CurrentFocused != null ? CurrentFocused.GetPromptText() : "";
            if (prompt != _lastPrompt)
            {
                _lastPrompt = prompt;
                OnInteractPromptChanged?.Invoke(prompt);
            }
        }

        private void HandleInteractInput()
        {
            Keyboard kb = Keyboard.current;
            if (kb == null || CurrentFocused == null) return;

            if (kb.eKey.wasPressedThisFrame)
            {
                CurrentFocused.Interact(this);
                // 交互后刷新提示
                string prompt = (CurrentFocused != null && CurrentFocused.CanInteract)
                    ? CurrentFocused.GetPromptText()
                    : "";
                if (prompt != _lastPrompt)
                {
                    _lastPrompt = prompt;
                    OnInteractPromptChanged?.Invoke(prompt);
                }
            }
        }
    }
}
