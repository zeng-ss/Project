//------------------------------------------------------------
// File : DRExcelExtend.cs
// Desc : 配置表的数据扩展方法
//------------------------------------------------------------

namespace CasualGame
{
    public enum ItemShowStyle
    {
        Add = 1, // +100
        Mult = 2, // x100
        Time = 3, // 2h3min
        Empty = 4,
    }

    public static class DRExcelExtend
    {
        public static bool IsTableEmpty(string str)
        {
            if (string.IsNullOrEmpty(str)) return true;
            return str is "-1" or "-1.0";
        }

        public static ItemShowStyle GetItemShowStyle(this DRItem item)
        {
            return (ItemShowStyle)item.Style;
        }
    }
}