using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace CasualGame.Editor
{
    [Serializable]
    public class DebugSaveBackup
    {
        public bool auto;
        public List<string> keys = new();
        public List<string> values = new();
    }

    /// <summary>
    /// 时间调试的存档保护：
    /// 第一次改时间前自动拍一张存档快照，退出播放时自动还原，
    /// 这样跳天领的奖励、体力、活动进度不会留到下一次运行。
    /// </summary>
    [InitializeOnLoad]
    public static class DebugTimeSaveGuard
    {
        private const string BackupPath = "Library/DebugTimeSaveBackup.json";
        private const string AutoRestoreKey = "DebugTime.AutoRestore";

        public static string FullPath => System.IO.Path.GetFullPath(System.IO.Path.Combine(Application.dataPath, "..", BackupPath));

        public static bool HasBackup => File.Exists(FullPath);

        /// <summary>退出播放时是否自动还原存档（默认开）。</summary>
        public static bool AutoRestore
        {
            get => EditorPrefs.GetBool(AutoRestoreKey, true);
            set => EditorPrefs.SetBool(AutoRestoreKey, value);
        }

        static DebugTimeSaveGuard()
        {
            EditorApplication.playModeStateChanged += OnPlayModeChanged;

            // 上次退出播放时没来得及还原（比如编辑器崩了），进编辑器时补一次
            if (!EditorApplication.isPlaying) Restore(true);
        }

        private static void OnPlayModeChanged(PlayModeStateChange state)
        {
            if (state == PlayModeStateChange.EnteredEditMode) Restore(true);
        }

        /// <summary>改时间之前调用：没有快照就先拍一张，标记为自动。</summary>
        public static void EnsureSnapshot()
        {
            if (!AutoRestore || HasBackup) return;
            if (!EditorApplication.isPlaying) return;

            Write(Capture(true));
            Debug.Log("[DebugTime] 已自动备份存档，退出播放时会还原");
        }

        /// <summary>手动备份（会覆盖自动快照，退出播放时不再自动还原）。</summary>
        public static int BackupManual()
        {
            DebugSaveBackup backup = Capture(false);
            Write(backup);
            return backup.keys.Count;
        }

        /// <summary>手动还原。</summary>
        public static int RestoreManual() => Restore(false);

        private static int Restore(bool onlyAuto)
        {
            if (!HasBackup) return 0;

            DebugSaveBackup backup;
            try
            {
                backup = JsonUtility.FromJson<DebugSaveBackup>(File.ReadAllText(FullPath));
            }
            catch (Exception e)
            {
                Debug.LogError($"[DebugTime] 存档快照读取失败: {e.Message}");
                return 0;
            }

            if (backup == null) return 0;
            if (onlyAuto && !backup.auto) return 0;

            for (int i = 0; i < backup.keys.Count; i++)
            {
                PlayerPrefs.SetString(backup.keys[i], backup.values[i]);
            }

            PlayerPrefs.Save();
            File.Delete(FullPath);

            Debug.Log($"[DebugTime] 已还原 {backup.keys.Count} 项存档");
            return backup.keys.Count;
        }

        private static DebugSaveBackup Capture(bool auto)
        {
            var backup = new DebugSaveBackup { auto = auto };
            if (ProxyManager.Instance == null) return backup;

            foreach (KeyValuePair<string, object> pair in ProxyManager.Instance.ProxyMap)
            {
                backup.keys.Add(pair.Key);
                backup.values.Add(PlayerPrefs.GetString(pair.Key, string.Empty));
            }

            return backup;
        }

        private static void Write(DebugSaveBackup backup)
        {
            Directory.CreateDirectory(System.IO.Path.GetDirectoryName(FullPath) ?? "Library");
            File.WriteAllText(FullPath, JsonUtility.ToJson(backup, true));
        }
    }
}
