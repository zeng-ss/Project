//------------------------------------------------------------
// 配置表：活动配置表
// 数据来源：Assets/StreamingAssets/LubanConfig/tbactivityinfo.json
// 读取方式：GameRoot.Config.GetTable<DRActivityInfo>()
//------------------------------------------------------------

namespace CasualGame
{
    /// <summary>
    /// 活动配置表。
    /// 属性必须带 setter，否则 Newtonsoft 反序列化会全部落成默认值（Id=0）。
    /// </summary>
    public class DRActivityInfo
    {
        public int Id { get; set; }
        public int UnlockLv { get; set; }
        public int ConditionType { get; set; }
        public int Duration { get; set; }
        public int Interval { get; set; }
        public string SpinePath { get; set; }
    }
}
