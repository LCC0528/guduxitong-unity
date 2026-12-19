using GuduRehab.AI;
using GuduRehab.Player;
using UnityEngine;

namespace GuduRehab.Farm
{
    /// <summary>
    /// 农场趣味彩蛋道具交互（例如靠近水壶按 E 给花朵浇水，增加温暖正向反馈）。
    /// Unity 6.6 Assembly-CSharp 运行时脚本。
    /// </summary>
    public class BonusPropInteractable : FarmInteractable
    {
        public string actionToastMessage = "小奥用小水壶给花朵浇了水，花坛变得更鲜亮啦！";
        public AudioSource sfxSource;

        private AudioClip _waterClip;
        private float _cooldownUntil;

        protected override void Awake()
        {
            base.Awake();
            _waterClip = WavUtility.CreateChimeClip(480f, 760f, 0.22f);
            customRange = 2.7f;
        }

        public override bool CanInteract => Time.time >= _cooldownUntil;

        public override void Interact(PlayerController player)
        {
            if (!CanInteract) return;
            _cooldownUntil = Time.time + 1.5f;

            if (sfxSource != null && _waterClip != null)
            {
                sfxSource.PlayOneShot(_waterClip, 0.7f);
            }
            FarmTaskManager.Instance?.aliCompanion?.PlayHappyHop();
            FarmTaskManager.Instance?.NotifyBonusInteraction(actionToastMessage);
        }
    }
}
