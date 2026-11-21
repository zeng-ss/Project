using System;
using UnityEngine;

namespace CasualGame
{
    /// <summary>
    /// 仅本次运行有效的调试时间：时间倍速 + 时间偏移。
    /// 不写任何存档，退出播放就恢复真实时间，用来测「随时间变化」的活动。
    /// 面板入口：Tools/调试/时间调度。
    /// </summary>
    public static class DebugTime
    {
        private const float MaxSpeed = 1000f;

        private static float _speed = 1f;
        private static long _offsetSeconds;

        // 自己维护一条虚拟时钟：GameManager 没有服务器时间时直接用它
        private static long _startUnixMs;
        private static double _virtualMs;
        private static double _lastRealTime;

        /// <summary>时间倍速，1 = 正常，0 = 时间暂停。</summary>
        public static float Speed
        {
            get => _speed;
            private set => _speed = Mathf.Clamp(value, 0f, MaxSpeed);
        }

        /// <summary>相对真实时间的偏移（秒），可以为负。</summary>
        public static long OffsetSeconds => _offsetSeconds;

        public static bool IsDefault => Mathf.Approximately(_speed, 1f) && _offsetSeconds == 0;

        /// <summary>倍速/偏移变化时触发，界面收到后立刻重刷时间显示。</summary>
        public static event Action Changed;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void ResetClock()
        {
            _startUnixMs = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
            _virtualMs = 0;
            _lastRealTime = Time.realtimeSinceStartupAsDouble;
            _speed = 1f;
            _offsetSeconds = 0;
            Changed = null;

            Time.timeScale = 1f;
        }

        /// <summary>按倍速累积的虚拟时间（毫秒，未加偏移）。</summary>
        public static long NowMilliseconds
        {
            get
            {
                // 编译脚本会重载域，静态字段被清零；这里兜底重新锚定一次
                if (_startUnixMs <= 0) ResetClock();

                double real = Time.realtimeSinceStartupAsDouble;
                _virtualMs += (real - _lastRealTime) * 1000.0 * _speed;
                _lastRealTime = real;
                return _startUnixMs + (long)_virtualMs;
            }
        }

        /// <summary>真实时间 + 倍速累积 + 偏移，可直接当 Unix 秒用。</summary>
        public static long VirtualNowSeconds => NowMilliseconds / 1000 + _offsetSeconds;

        /// <summary>
        /// 倍速同时作用到整局游戏：Time.timeScale 直接决定动画/逻辑快慢，
        /// 时钟那边按同一倍率累积，两边才不会错位。
        /// </summary>
        public static void SetSpeed(float speed)
        {
            Speed = speed;
            Time.timeScale = _speed;
            Changed?.Invoke();
        }

        public static void AddOffset(long seconds)
        {
            _offsetSeconds += seconds;
            Changed?.Invoke();
        }

        public static void Reset()
        {
            Speed = 1f;
            Time.timeScale = 1f;
            _offsetSeconds = 0;
            Changed?.Invoke();
        }

        /// <summary>偏移的可读文案，例如 "+2天3小时"。</summary>
        public static string OffsetText()
        {
            long left = _offsetSeconds;
            if (left == 0) return "0";

            string sign = left > 0 ? "+" : "-";
            left = Math.Abs(left);

            long day = left / 86400;
            long hour = left % 86400 / 3600;
            long minute = left % 3600 / 60;

            var sb = new System.Text.StringBuilder(sign);
            if (day > 0) sb.Append(day).Append('天');
            if (hour > 0) sb.Append(hour).Append("小时");
            if (minute > 0) sb.Append(minute).Append('分');
            return sb.Length == 1 ? "0" : sb.ToString();
        }

        /// <summary>把 Unix 秒格式化成可读本地时间。</summary>
        public static string FormatTime(long timestamp)
        {
            if (timestamp <= 0) return "-";
            return DateTimeOffset.FromUnixTimeSeconds(timestamp).ToLocalTime().ToString("yyyy-MM-dd HH:mm:ss");
        }
    }
}
