using UnityEngine;

namespace GuduRehab.Farm
{
    /// <summary>
    /// 让导入的 3D 蝴蝶模型在花坛与果园上方轻柔、低刺激地盘旋飞舞。
    /// Unity 6.6 Assembly-CSharp 运行时脚本。
    /// </summary>
    public class ButterflyFloater : MonoBehaviour
    {
        public float orbitRadiusX = 1.6f;
        public float orbitRadiusZ = 1.1f;
        public float bobAmplitude = 0.28f;
        public float speed = 0.85f;
        public float phaseOffset = 0f;

        private Vector3 _centerPos;

        private void Start()
        {
            _centerPos = transform.position;
        }

        private void Update()
        {
            float t = Time.time * speed + phaseOffset;
            float x = Mathf.Sin(t) * orbitRadiusX;
            float z = Mathf.Sin(t * 2f) * 0.5f * orbitRadiusZ;
            float y = Mathf.Sin(t * 2.3f) * bobAmplitude;

            Vector3 nextPos = _centerPos + new Vector3(x, y, z);
            Vector3 delta = nextPos - transform.position;
            delta.y = 0f;

            transform.position = nextPos;
            if (delta.sqrMagnitude > 0.00001f)
            {
                Quaternion targetRot = Quaternion.LookRotation(delta.normalized, Vector3.up);
                transform.rotation = Quaternion.Slerp(transform.rotation, targetRot, Time.deltaTime * 4f);
            }
        }
    }
}
