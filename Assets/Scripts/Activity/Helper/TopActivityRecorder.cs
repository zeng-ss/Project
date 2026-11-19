using Custom.Activity;

namespace CasualGame
{
    /// <summary>
    /// 把游戏内的通关/失败结果喂给顶部横条活动（头盔连赢）。
    /// 同一关的通关只记一次，避免重复打开结算界面重复加头盔。
    /// </summary>
    public static class TopActivityRecorder
    {
        private static int _lastWinLevel = -1;

        public static void RecordWin()
        {
            TopActivity activity = ActivityManager.GetActivity<TopActivity>();
            if (activity == null || !activity.IsActivated) return;

            int level = ProxyManager.UserProxy.GameLevel;
            if (level == _lastWinLevel) return;

            _lastWinLevel = level;
            activity.AddWin();
        }

        public static void RecordLose()
        {
            TopActivity activity = ActivityManager.GetActivity<TopActivity>();
            if (activity == null || !activity.IsActivated) return;

            activity.AddLose();
        }
    }
}
