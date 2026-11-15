using UnityEngine;

namespace CasualGame
{
    /// <summary>
    /// 七日登录格子的公共基类，面板只关心「刷新数据」和「播动效」两件事。
    /// </summary>
    public abstract class SevenDayLoginCellBase : MonoBehaviour
    {
        /// <summary>按当前活动状态刷新显示。</summary>
        public abstract void Refresh();

        /// <summary>入场 + 可领时的呼吸动效。</summary>
        public abstract void PlayAnimation();
    }
}
