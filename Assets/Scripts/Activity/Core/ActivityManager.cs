using System;
using System.Collections.Generic;
using UnityEngine;
using CasualGame;
using System.Linq;

namespace Custom.Activity
{
    public class ActivityManager : MonoBehaviour
    {
        private static ActivityManager _instance;

        public static ActivityManager Instance
        {
            get
            {
                if (_instance == null)
                {
                    var go = new GameObject("ActivityManager");
                    _instance = go.AddComponent<ActivityManager>();
                    DontDestroyOnLoad(go);
                }

                return _instance;
            }
        }

        private Dictionary<Type, IActivity> _activities = new();
        private float _updatePerSecond = 0;
        public Framework.ConfigTable<DRActivityInfo> TableActivityInfo { get; set; }

        private void Awake()
        {
            if (_instance == null)
            {
                _instance = this;
                DontDestroyOnLoad(gameObject);
            }
            else if (_instance != this)
            {
                Destroy(gameObject);
            }
        }

        private void Update()
        {
            float realTime = Time.unscaledDeltaTime;

            _updatePerSecond += realTime;
            if (_updatePerSecond < 1) return;
            _updatePerSecond = 0;

            bool stateChanged = false;
            foreach (var activity in _activities.Values)
            {
                bool wasActivated = activity.IsActivated;
                try
                {
                    activity.UpdatePerSecond();
                }
                catch (Exception e)
                {
                    Debug.LogError($"更新活动 {activity.ActivityType} 失败: {e.Message}");
                }

                if (wasActivated != activity.IsActivated) stateChanged = true;
            }

            // 活动到点开/关，主界面入口要立刻跟着变
            if (stateChanged) EventManager.NotifyEvent(Constant.Event.UpdateBtnActive);
        }

        /// <summary>
        /// 初始化
        /// </summary>
        public void Initialize()
        {
            TableActivityInfo = Framework.GameRoot.Config.GetTable<DRActivityInfo>();
            RegisterActivity(new HomePanelActivity());
            RegisterActivity(new SevenDayLoginActivity());
            RegisterActivity(new PiggyBankActivity());
            RegisterActivity(new LuckyWheelActivity());
            RegisterActivity(new CupActivity());
            RegisterActivity(new TopActivity());

#if UNITY_EDITOR
            var checkActivityTypes = System.Reflection.Assembly.GetExecutingAssembly()
                .GetTypes()
                .Where(t => t.IsClass && !t.IsAbstract && typeof(IActivity).IsAssignableFrom(t) &&
                            t != typeof(IActivity))
                .ToList();

            foreach (var activityType in checkActivityTypes)
            {
                var checkActivity = Activator.CreateInstance(activityType) as IActivity;
                Type type = checkActivity.GetType();
                if (!_activities.ContainsKey(type))
                {
                    Debug.LogError($"==> lyly 活动类型 {type} 未注册");
                }
            }
#endif

            InitializeActivities();
        }

        /// <summary>
        /// 初始化
        /// </summary>
        private void InitializeActivities()
        {
            foreach (var activity in _activities.Values)
            {
                try
                {
                    activity.Initial();
                    activity.CheckActivity();
                }
                catch (Exception e)
                {
                    Debug.LogError($"初始化活动 {activity.ActivityType} 失败: {e.Message}");
                }
            }
        }

        /// <summary>
        /// 新的一天
        /// </summary>
        public void NewDay()
        {
            foreach (var activity in _activities.Values)
            {
                try
                {
                    activity.NewDay();
                    activity.CheckActivity();
                }
                catch (Exception e)
                {
                    UnityEngine.Debug.LogError($"新的一天 {activity.ActivityType} 失败: {e.Message}");
                }
            }

            // 跨天后红点/进度/倒计时都要重刷，不然主界面入口还停在昨天的状态
            EventManager.NotifyEvent(Constant.Event.UpdateBtnActive);
        }

        /// <summary>
        /// 手动注册活动
        /// </summary>
        public void RegisterActivity(IActivity activity)
        {
            if (activity == null) return;

            Type type = activity.GetType();
            if (_activities.ContainsKey(type))
            {
                UnityEngine.Debug.LogWarning($"活动类型 {activity.ActivityType} 已存在，将被替换");
            }

            _activities[type] = activity;
        }

        /// <summary>
        /// 获取指定类型的活动
        /// </summary>
        public T TryGetActivity<T>() where T : class, IActivity
        {
            if (_activities.TryGetValue(typeof(T), out var activity))
            {
                return activity as T;
            }

            UnityEngine.Debug.LogError($"获取活动 {typeof(T)} 失败");
            return null;
        }

        /// <summary>
        /// 获取指定类型的活动
        /// </summary>
        public IActivity TryGetActivityByType(ActivityType activityType)
        {
            foreach (var item in _activities)
            {
                if (item.Value.ActivityType == activityType)
                {
                    return item.Value;
                }
            }

            UnityEngine.Debug.LogError($"获取活动 {activityType} 失败");
            return null;
        }

        /// <summary>
        /// 活动检查
        /// </summary>
        public void CheckActivity(string reason = "")
        {
            foreach (var activity in _activities.Values)
            {
                activity.CheckActivity(reason);
            }

            EventManager.NotifyEvent(Constant.Event.UpdateBtnActive);
        }

        /// <summary>
        /// 获取显示入口的活动
        /// </summary>
        /// <returns></returns>
        public List<IHomeActivity> GetShowEntryActivities()
        {
            List<IHomeActivity> activities = new List<IHomeActivity>();
            foreach (var activity in _activities.Values)
            {
                if (activity is IHomeActivity homeActivity && homeActivity.ShowEntry &&
                    homeActivity.ActivityPos != ActivityPos.None)
                {
                    activities.Add(homeActivity);
                }
            }

            return activities;
        }

        /// <summary>
        /// 获取活动
        /// </summary>
        public static T GetActivity<T>() where T : class, IActivity
        {
            return Instance.TryGetActivity<T>();
        }

        /// <summary>
        /// 检查新功能
        /// </summary>
        /// <returns></returns>
        public bool CheckNewFunction()
        {
            bool hasNewFunc = false;
            foreach (var activity in _activities.Values)
            {
                if (activity.IsNewFunction && activity is IHomeActivity homeActivity)
                {
                    homeActivity.HandleNewFunc();
                    hasNewFunc = true;
                }
            }

            return hasNewFunc;
        }

        /// <summary>
        /// 检查自动弹窗
        /// </summary>
        /// <param name="backHome"></param>
        public void CheckAutoPopup(BackHomeType backHome)
        {
            foreach (var activity in _activities.Values)
            {
                if (activity is IHomeActivity homeActivity)
                {
                    homeActivity.CheckAutoPopup(backHome);
                }
            }
        }

        /// <summary>
        /// 清空所有活动的进度（连赢、阶段、次数、存钱罐、登录等），活动开关保持不变。
        /// </summary>
        public void ResetAll()
        {
            foreach (var activity in _activities.Values)
            {
                try
                {
                    activity.ResetProgress();
                }
                catch (Exception e)
                {
                    Debug.LogError($"重置活动 {activity.ActivityType} 失败: {e.Message}");
                }
            }

            ProxyManager.UserProxy.SaveImmediately();
            EventManager.NotifyEvent(Constant.Event.UpdateBtnActive);
            Debug.Log("已清空所有活动进度");
        }
    }
}
