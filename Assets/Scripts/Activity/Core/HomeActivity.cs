using CasualGame;

namespace Custom.Activity
{
    /// <summary>
    /// 主頁入口活動基底：實作 <see cref="IHomeActivity"/>，子類覆寫顯示條件、圖示與點擊行為。
    /// </summary>
    public abstract class HomeActivity<T> : AbstractActivity<T>, IHomeActivity where T : ActivityData
    {
        /// <summary>
        /// 是否显示入口
        /// </summary>
        public virtual bool ShowEntry => true;

        /// <summary>
        /// 位置
        /// </summary>
        public abstract ActivityPos ActivityPos { get; }

        /// <summary>
        /// 优先级
        /// </summary>
        public abstract int ShowPriority { get; }

        /// <summary>
        /// 红点数量
        /// </summary>
        public virtual int RedPointCount() => 0;

        /// <summary>
        /// 入口图标底下的进度 0~1：默认按本轮剩余时间算，收集类活动覆写成收集进度
        /// </summary>
        public virtual float EntryProgress => ActivityHelper.TimeProgress(ActivityInfo);

        /// <summary>
        /// 获取图标名称
        /// </summary>
        public abstract string GetIconName();

        /// <summary>
        /// 获取文本键值
        /// </summary>
        public abstract int GetTextKey();

        /// <summary>
        /// 获取入口名称
        /// </summary>
        public virtual string GetEntranceName() => IsActivated ? GetRemainTimeText() : GetNextRoundRemainTimeText();

        /// <summary>
        /// 生成入口
        /// </summary>
        public virtual void OnSpawnEntrance(HomePanelEntrance entrance)
        {
        }

        /// <summary>
        /// 销毁入口
        /// </summary>
        public virtual void OnDespawnEntrance(HomePanelEntrance entrance)
        {
        }

        /// <summary>
        /// 默认点击打开的界面
        /// </summary>
        protected abstract UIFormType HomeClickForm { get; }

        /// <summary>
        /// 点击活动UI
        /// </summary>
        public virtual void ClickActivityUI()
        {
            if (BlockClickIfUnavailable()) return;

            UIFormType form = HomeClickForm;
            if (form != UIFormType.Undefined) Framework.UIMgr.Instance.OpenUIForm(form);
        }

        /// <summary>
        /// 未解锁 / 没到开启时间就弹对应提示并返回 true，调用方直接 return。
        /// 没开启时提示"距离下一轮开启还有多久"（GetNextRoundRemainTimeText），
        /// 之前用的 GetRemainTimeText 在活动窗口外会返回 -1，弹出来是 0H0M 这种默认文案。
        /// </summary>
        protected bool BlockClickIfUnavailable()
        {
            if (!ActivityInfo.IsLevelCondition(ProxyManager.UserProxy.GameLevel + 1))
            {
                Framework.UIMgr.Instance.OpenUIForm(UIFormType.GlobalToast,
                    UGUIParams.Create().AddValue("Toast",
                        LocalizationMgr.Instance.GetString("655", ActivityInfo.UnlockLv)));
                return true;
            }

            if (!IsActivated)
            {
                string remain = ActivityInfo.Duration > 0 ? GetNextRoundRemainTimeText() : string.Empty;
                string toast = string.IsNullOrEmpty(remain)
                    ? "The event is not open yet."
                    : $"The event will start in {remain}.";
                Framework.UIMgr.Instance.OpenUIForm(UIFormType.GlobalToast,
                    UGUIParams.Create().AddValue("Toast", toast));
                return true;
            }

            return false;
        }

        /// <summary>
        /// 检查自动弹窗
        /// </summary>
        /// <param name="backHome"></param>
        public virtual void CheckAutoPopup(BackHomeType backHome)
        {
        }

        /// <summary>
        /// 是否需要刷新时间
        /// </summary>
        /// <returns></returns>
        public virtual bool ShouldRefreshTime() => false;
    }
}