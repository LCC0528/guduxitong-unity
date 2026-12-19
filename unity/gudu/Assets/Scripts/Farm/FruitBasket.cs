using System.Collections.Generic;
using GuduRehab.Player;
using UnityEngine;

namespace GuduRehab.Farm
{
    /// <summary>
    /// 阿狸身旁的收获果篮：玩家采满苹果后靠近按 E 放入果篮完成分享任务。
    /// </summary>
    public class FruitBasket : FarmInteractable
    {
        public List<GameObject> visualApplesInBasket = new List<GameObject>();

        public override bool CanInteract
        {
            get
            {
                FarmTaskManager mgr = FarmTaskManager.Instance;
                return mgr != null && mgr.ApplesInBag > 0 && mgr.CurrentStage != FarmTaskStage.AllCompleted;
            }
        }

        protected override void Awake()
        {
            base.Awake();
            defaultPrompt = "按 E 把红苹果放进果篮";
            customRange = 3.2f;
            SetVisualApplesCount(0);
        }

        public override string GetPromptText()
        {
            FarmTaskManager mgr = FarmTaskManager.Instance;
            if (mgr == null) return defaultPrompt;
            if (mgr.ApplesInBag >= mgr.targetAppleCount)
            {
                return $"按 E 将 {mgr.ApplesInBag} 个红苹果放进阿狸的果篮";
            }
            return $"按 E 先放进果篮（当前手里有 {mgr.ApplesInBag}/{mgr.targetAppleCount} 个）";
        }

        public override void Interact(PlayerController player)
        {
            FarmTaskManager mgr = FarmTaskManager.Instance;
            if (mgr == null || mgr.ApplesInBag <= 0) return;

            int deliveredTotal = mgr.NotifyDeliverApplesToBasket();
            SetVisualApplesCount(deliveredTotal);
        }

        public void SetVisualApplesCount(int count)
        {
            for (int i = 0; i < visualApplesInBasket.Count; i++)
            {
                if (visualApplesInBasket[i] != null)
                {
                    visualApplesInBasket[i].SetActive(i < count);
                }
            }
        }

        public void ResetBasket()
        {
            SetVisualApplesCount(0);
        }
    }
}
