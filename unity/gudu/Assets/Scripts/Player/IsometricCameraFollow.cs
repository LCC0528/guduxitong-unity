using UnityEngine;
using UnityEngine.InputSystem;

namespace GuduRehab.Player
{
    /// <summary>
    /// 45° 固定斜俯视角平滑跟随摄像机（动森风，防 3D 眩晕，支持滚轮轻度缩放）。
    /// </summary>
    public class IsometricCameraFollow : MonoBehaviour
    {
        public Transform target;
        public Vector3 offset = new Vector3(0f, 11.5f, -10.5f);
        public Vector3 fixedEulerAngles = new Vector3(47f, 0f, 0f);
        public float smoothTime = 0.18f;
        public float minZoom = 0.72f;
        public float maxZoom = 1.35f;

        private Vector3 _velocity = Vector3.zero;
        private float _zoomFactor = 1f;

        private void Start()
        {
            transform.rotation = Quaternion.Euler(fixedEulerAngles);
            if (target != null)
            {
                transform.position = target.position + offset * _zoomFactor;
            }
        }

        private void LateUpdate()
        {
            if (target == null) return;

            Mouse mouse = Mouse.current;
            if (mouse != null)
            {
                float scrollY = mouse.scroll.ReadValue().y;
                if (Mathf.Abs(scrollY) > 0.01f)
                {
                    _zoomFactor = Mathf.Clamp(_zoomFactor - Mathf.Sign(scrollY) * 0.06f, minZoom, maxZoom);
                }
            }

            Vector3 desiredPos = target.position + offset * _zoomFactor;
            transform.position = Vector3.SmoothDamp(transform.position, desiredPos, ref _velocity, smoothTime);
            transform.rotation = Quaternion.Euler(fixedEulerAngles);
        }
    }
}
