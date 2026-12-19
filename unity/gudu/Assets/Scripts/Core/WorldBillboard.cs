using GuduRehab.Core;
using UnityEngine;
using UnityEngine.UI;

namespace GuduRehab.Core
{
    /// <summary>
    /// 让世界空间头顶铭牌始终正对主摄像机，并在运行时自动套用中文字体与圆角胶囊样式。
    /// </summary>
    public class WorldBillboard : MonoBehaviour
    {
        public Image backgroundImage;
        public Color pillColor = new Color(0.18f, 0.50f, 0.80f, 0.94f);

        private void Awake()
        {
            ChineseFontHelper.ApplyToHierarchy(transform);
            if (backgroundImage != null)
            {
                UIStyleHelper.ApplyPillStyle(backgroundImage, pillColor, true);
            }
        }

        private void LateUpdate()
        {
            Camera cam = Camera.main;
            if (cam != null)
            {
                transform.rotation = cam.transform.rotation;
            }
        }
    }
}
