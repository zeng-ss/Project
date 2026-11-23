using System;
using System.Collections.Generic;
using System.IO;
using Custom.Activity;
using UnityEditor;
using UnityEngine;

namespace CasualGame.Editor
{
    /// <summary>
    /// 时间调度面板：本次运行内给游戏时钟加倍速/加减时间，用来测随时间变化的活动。
    /// 偏移和倍速只存在内存里，退出播放就没了；存档快照按钮可以把测试期间写入的活动/体力数据还原回去。
    /// </summary>
    public class DebugTimeWindow : EditorWindow
    {
        private const string BackupPath = "Library/DebugTimeSaveBackup.json";

        private float _speedInput = 5f;
        private int _offsetHours = 6;
        private int _offsetMinutes = 30;
        private string _message;

        [MenuItem("Tools/调试/时间调度")]
        public static void Open()
        {
            var window = GetWindow<DebugTimeWindow>("时间调度");
            window.minSize = new Vector2(380f, 420f);
        }

        private void OnEnable() => EditorApplication.update += Repaint;

        private void OnDisable() => EditorApplication.update -= Repaint;

        private void OnGUI()
        {
            if (!EditorApplication.isPlaying)
            {
                EditorGUILayout.Space(6f);
                EditorGUILayout.HelpBox("进入播放模式后才能调整游戏时间。\n偏移和倍速只保存在内存里，退出播放就恢复真实时间。",
                    MessageType.Info);
                return;
            }

            DrawStatus();
            EditorGUILayout.Space(8f);
            DrawSpeed();
            EditorGUILayout.Space(8f);
            DrawOffset();
            EditorGUILayout.Space(8f);
            DrawActivities();
            EditorGUILayout.Space(8f);
            DrawSave();

            if (!string.IsNullOrEmpty(_message)) EditorGUILayout.HelpBox(_message, MessageType.None);
        }

        // ---------------- 状态 ----------------

        private void DrawStatus()
        {
            GameManager gameManager = GameManager.Instance;
            bool serverClock = gameManager != null && gameManager.pastTimeMillTime > 0;
            long virtualNow = serverClock ? gameManager.GetTimeStampOfSeconds() : DebugTime.VirtualNowSeconds;
            long realNow = DateTimeOffset.UtcNow.ToUnixTimeSeconds();

            EditorGUILayout.LabelField("时间调度（仅本次运行）", EditorStyles.boldLabel);
            EditorGUILayout.LabelField("时间源", serverClock ? "GameManager 服务器时钟" : "DebugTime 虚拟时钟");
            EditorGUILayout.LabelField("虚拟时间", DebugTime.FormatTime(virtualNow));
            EditorGUILayout.LabelField("真实时间", DebugTime.FormatTime(realNow));
            EditorGUILayout.LabelField("时间偏移", DebugTime.OffsetText());
            EditorGUILayout.LabelField("时间倍速", "x" + DebugTime.Speed);
        }

        // ---------------- 倍速 ----------------

        private void DrawSpeed()
        {
            EditorGUILayout.LabelField("时间倍速", EditorStyles.boldLabel);

            EditorGUILayout.BeginHorizontal();
            SpeedButton(0f, "暂停");
            SpeedButton(0.5f, "x0.5");
            SpeedButton(1f, "x1");
            SpeedButton(2f, "x2");
            SpeedButton(5f, "x5");
            EditorGUILayout.EndHorizontal();

            EditorGUILayout.BeginHorizontal();
            SpeedButton(10f, "x10");
            SpeedButton(60f, "x60");
            SpeedButton(300f, "x300");
            SpeedButton(3600f, "x3600");
            EditorGUILayout.EndHorizontal();

            EditorGUILayout.BeginHorizontal();
            _speedInput = EditorGUILayout.FloatField("自定义倍速", _speedInput, GUILayout.Width(220f));
            if (GUILayout.Button("应用", GUILayout.Width(60f)))
            {
                DebugTimeSaveGuard.EnsureSnapshot();
                DebugTime.SetSpeed(_speedInput);
                RefreshGameUI();
                _message = null;
            }

            EditorGUILayout.EndHorizontal();
        }

        private void SpeedButton(float speed, string label)
        {
            bool selected = Mathf.Approximately(DebugTime.Speed, speed);
            Color old = GUI.backgroundColor;
            if (selected) GUI.backgroundColor = new Color(0.4f, 0.85f, 0.4f);

            if (GUILayout.Button(label, GUILayout.Height(24f)))
            {
                DebugTimeSaveGuard.EnsureSnapshot();
                DebugTime.SetSpeed(speed);
                RefreshGameUI();
                _message = $"已应用：倍速 x{DebugTime.Speed}，偏移 {DebugTime.OffsetText()}";
            }

            GUI.backgroundColor = old;
        }

        // ---------------- 偏移 ----------------

        private void DrawOffset()
        {
            EditorGUILayout.LabelField("时间偏移", EditorStyles.boldLabel);

            EditorGUILayout.BeginHorizontal();
            OffsetButton(-86400, "-1天");
            OffsetButton(86400, "+1天");
            OffsetButton(-3600, "-1小时");
            OffsetButton(3600, "+1小时");
            EditorGUILayout.EndHorizontal();

            EditorGUILayout.BeginHorizontal();
            _offsetHours = Mathf.Max(1, EditorGUILayout.IntField("小时", _offsetHours, GUILayout.Width(160f)));
            OffsetButton(-_offsetHours * 3600, "-加");
            OffsetButton(_offsetHours * 3600, "+加");
            EditorGUILayout.EndHorizontal();

            EditorGUILayout.BeginHorizontal();
            _offsetMinutes = Mathf.Max(1, EditorGUILayout.IntField("分钟", _offsetMinutes, GUILayout.Width(160f)));
            OffsetButton(-_offsetMinutes * 60, "-加");
            OffsetButton(_offsetMinutes * 60, "+加");
            EditorGUILayout.EndHorizontal();

            EditorGUILayout.Space(4f);
            if (GUILayout.Button("重置为真实时间", GUILayout.Height(26f)))
            {
                DebugTime.Reset();
                RefreshGameUI();
                _message = "已恢复：倍速 x1，偏移 0。";
            }
        }

        private void OffsetButton(long seconds, string label)
        {
            if (!GUILayout.Button(label, GUILayout.Height(24f))) return;

            DebugTimeSaveGuard.EnsureSnapshot();
            DebugTime.AddOffset(seconds);
            RefreshGameUI();
            _message = $"已应用：偏移 {DebugTime.OffsetText()}，倍速 x{DebugTime.Speed}";
        }

        /// <summary>时间变了，让主界面的活动栏/横条立刻重刷，不用等 30 秒。</summary>
        private static void RefreshGameUI()
        {
            if (!Application.isPlaying) return;

            HomeActivityBar bar = UnityEngine.Object.FindFirstObjectByType<HomeActivityBar>();
            if (bar != null) bar.RefreshActivityBtn();

            TopActivityForm form = UnityEngine.Object.FindFirstObjectByType<TopActivityForm>();
            if (form != null) form.Refresh();
        }

        // ---------------- 活动进度 ----------------

        private void DrawActivities()
        {
            EditorGUILayout.LabelField("活动进度", EditorStyles.boldLabel);
            EditorGUILayout.HelpBox("清空连赢/阶段、转盘次数、存钱罐、七天登录等进度，活动开关保持不变。", MessageType.None);

            if (!GUILayout.Button("清空所有活动进度", GUILayout.Height(26f))) return;

            ActivityManager manager = UnityEngine.Object.FindFirstObjectByType<ActivityManager>();
            if (manager == null)
            {
                _message = "ActivityManager 还没初始化，稍后再试";
                return;
            }

            manager.ResetAll();
            RefreshGameUI();
            _message = "已清空所有活动进度";
        }

        // ---------------- 存档快照 ----------------

        private void DrawSave()
        {
            EditorGUILayout.LabelField("存档保护", EditorStyles.boldLabel);

            bool autoRestore = DebugTimeSaveGuard.AutoRestore;
            bool newAutoRestore = EditorGUILayout.Toggle("退出播放时自动还原存档", autoRestore);
            if (newAutoRestore != autoRestore) DebugTimeSaveGuard.AutoRestore = newAutoRestore;

            EditorGUILayout.HelpBox(
                "开启后：第一次改时间前自动备份，退出播放时自动还原活动进度、体力、金币等，\n下一次运行就是测试前的样子。" +
                (DebugTimeSaveGuard.HasBackup ? "\n当前有快照。" : "\n当前没有快照。"),
                MessageType.None);

            EditorGUILayout.BeginHorizontal();
            if (GUILayout.Button("手动备份", GUILayout.Height(24f)))
            {
                int count = DebugTimeSaveGuard.BackupManual();
                _message = count > 0 ? $"已备份 {count} 项存档" : "ProxyManager 还没初始化，稍后再试";
            }

            if (GUILayout.Button("立即还原", GUILayout.Height(24f)))
            {
                int count = DebugTimeSaveGuard.RestoreManual();
                _message = count > 0 ? $"已还原 {count} 项存档，要重进播放才看得到" : "没有可还原的快照";
            }

            EditorGUILayout.EndHorizontal();
        }
    }
}
