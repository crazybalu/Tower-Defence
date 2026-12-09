using System;
using UnityEngine;

namespace Prototype
{
    /// <summary>
    /// 战斗内经济：灵力（Qi）的回复、消耗与变更通知。
    /// 灵力为战斗内临时资源，不跨局继承（策划案 §4.3/§8）。
    /// </summary>
    public class EconomyManager : MonoBehaviour
    {
        public static EconomyManager Instance { get; private set; }

        /// <summary>当前灵力值</summary>
        public float Qi { get; private set; }

        /// <summary>灵力变化事件（UI 刷新用）</summary>
        public event Action<float> OnQiChanged;

        private void Awake()
        {
            Instance = this;
            Qi = Balance.StartQi;
        }

        /// <summary>每帧回复灵力（仅战斗进行状态；灰盒无暂停功能）</summary>
        private void Update()
        {
            // 胜负已定后停止回复
            if (GameManager.Instance == null || GameManager.Instance.IsOver) return;

            Add(Balance.QiRegen * Time.deltaTime);
        }

        /// <summary>增加灵力（击杀奖励等），并广播变更</summary>
        public void Add(float amount)
        {
            Qi = Mathf.Min(Qi + amount, Balance.QiCap);
            OnQiChanged?.Invoke(Qi);
        }

        /// <summary>尝试消耗灵力：不足返回 false 且不扣减（召唤按钮置灰依赖此返回值）</summary>
        public bool TrySpend(float amount)
        {
            if (Qi < amount) return false;
            Qi -= amount;
            OnQiChanged?.Invoke(Qi);
            return true;
        }
    }
}
