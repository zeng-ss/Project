//------------------------------------------------------------
// File : ActivityChild.cs
// Desc : 活动子面板基类
//------------------------------------------------------------

using UnityEngine.UI;

namespace Custom.Activity
{
    public abstract class ActivityChild<T> : ScaleDialog where T : class, IActivity
    {
        protected static T Activity => ActivityManager.GetActivity<T>();

        protected void BindClose(Button button)
        {
            if (button == null) return;

            button.onClick.RemoveListener(Close);
            button.onClick.AddListener(Close);
        }
    }
}