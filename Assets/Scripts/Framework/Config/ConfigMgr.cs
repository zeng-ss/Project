using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using CasualGame;
using UnityEngine;

namespace Framework
{
    /// <summary>
    /// 配置表管理器：启动时把全部表读进内存，业务代码按 Id 查询。
    /// </summary>
    public class ConfigMgr
    {
        private readonly Dictionary<Type, object> _tables = new(); // 特定配置表
        private readonly Dictionary<string, string> _values = new(); // 全局数值配置

        private bool _loaded;

        #region 特定配置表

        public void LoadAll()
        {
            if (_loaded) return;

            LoadGlobalConfig();
            Register<DRActivityInfo>("tbactivityinfo", r => r.Id);
            Register<DRDialogGuide>("tbdialogguide", r => r.Id);
            Register<DRFingerGuide>("tbfingerguide", r => r.Id);
            Register<DRGuide>("tbguide", r => r.Id);
            Register<DRItem>("tbitem", r => r.Id);
            Register<DRItemIAP>("tbitemiap", r => r.Id);
            Register<DRSound>("tbsound", r => r.Id);
            Register<DRUIForm>("tbuiform", r => r.Id);
            Register<DRPiggyBank>("tbpiggybank", r => r.Id);
            Register<DRLuckyWheel>("tbluckywheel", r => r.Id);
            Register<DRSevenDayLogin>("tbsevendaylogin", r => r.Id);
            Register<DRCupRank>("tbcuprank", r => r.Id);
            Register<DRTopActivity>("tbtopactivity", r => r.Id);
            _loaded = true;
        }

        /// <summary>取一张表，未加载返回 null。</summary>
        public ConfigTable<T> GetTable<T>() where T : class
        {
            return _tables.TryGetValue(typeof(T), out object table) ? table as ConfigTable<T> : null;
        }

        private void Register<T>(string fileName, Func<T, int> idSelector) where T : class
        {
            List<T> rows = JsonMgr.Instance.LoadData<List<T>>(fileName);
            var table = new ConfigTable<T>(rows, idSelector);
            _tables[typeof(T)] = table;
            Debug.Log($"[ConfigMgr] {fileName}: {table.Count} 行");
        }

        #endregion

        #region 全局数值配置

        private void LoadGlobalConfig()
        {
            _values.Clear();

            string path = Path.Combine(Application.streamingAssetsPath, "Configs", "GlobalConfig.csv");
            if (!File.Exists(path))
            {
                Debug.LogError($"[GameConfig] 配置文件不存在: {path}");
                return;
            }

            foreach (string line in File.ReadAllLines(path))
            {
                if (string.IsNullOrWhiteSpace(line) || line.TrimStart().StartsWith("#")) continue;

                string[] parts = line.Trim().Trim('|').Split('|');
                if (parts.Length < 3) continue;

                // Luban 导出的值列带 ,,,,, 填充（如 40,,,,,），必须去掉尾部逗号，否则 int.TryParse 失败
                _values[parts[1].Trim()] = parts[2].Trim().TrimEnd(',');
            }

            Debug.Log($"[GameConfig] {_values.Count} 项");
        }

        public string GetGlobalString(string key, string defaultValue = "")
        {
            return _values.GetValueOrDefault(key, defaultValue);
        }

        public int GetGlobalInt(string key, int defaultValue = 0)
        {
            return _values.TryGetValue(key, out string value) && int.TryParse(value, out int result)
                ? result
                : defaultValue;
        }

        public float GetGlobalFloat(string key, float defaultValue = 0f)
        {
            return _values.TryGetValue(key, out string value) &&
                   float.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out float result)
                ? result
                : defaultValue;
        }

        public bool GetGlobalBool(string key, bool defaultValue = false)
        {
            return _values.TryGetValue(key, out string value) && bool.TryParse(value, out bool result)
                ? result
                : defaultValue;
        }

        #endregion
    }
}