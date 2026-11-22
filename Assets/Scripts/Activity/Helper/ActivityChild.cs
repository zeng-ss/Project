//------------------------------------------------------------
// File : ActivityChild.cs
// Desc : 活动子面板基类
//------------------------------------------------------------

using CasualGame;
using UnityEngine;
using UnityEngine.UI;

namespace Custom.Activity
{
    public abstract class ActivityChild<T> : ScaleDialog where T : class, IActivity
    {
        [SerializeField] private ExplainUIForm explainUIForm;
        [SerializeField] private Button explainBtn;
        protected static T Activity => ActivityManager.GetActivity<T>();

        protected void BindBtn(Button closeBtn)
        {
            if (closeBtn == null) return;
            closeBtn.onClick.RemoveListener(Close);
            closeBtn.onClick.AddListener(Close);
            if (explainBtn == null) return;
            explainBtn.onClick.RemoveListener(ShowExplain);
            explainBtn.onClick.AddListener(ShowExplain);
        }

        private void ShowExplain() => explainUIForm?.gameObject.SetActive(true);
    }
}