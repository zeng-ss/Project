using Custom.Activity;
using UnityEngine;
using UnityEngine.UI;

namespace CasualGame
{
    /// <summary>
    /// 幸运转盘入口按钮：转盘骨架只在面板里用，
    /// 入口这里换成一张静态图标（Resources/Activity/icon_wheel）。
    /// </summary>
    public class LuckyWheelActivityButton : ActivityButton
    {
        private const float IconSize = 118f;

        private Image _wheelIcon;

        protected override void RefreshIcon()
        {
            IconSpine.gameObject.SetActive(false);

            if (_wheelIcon == null)
            {
                _wheelIcon = new GameObject("Icon", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
                _wheelIcon.raycastTarget = false;

                var rect = (RectTransform)_wheelIcon.transform;
                rect.SetParent(Badge, false);
                rect.anchorMin = new Vector2(0.5f, 0.5f);
                rect.anchorMax = new Vector2(0.5f, 0.5f);
                rect.pivot = new Vector2(0.5f, 0.5f);
                rect.sizeDelta = new Vector2(IconSize, IconSize);
                rect.anchoredPosition = new Vector2(0f, -4f);
                rect.SetSiblingIndex(IconSpine.transform.GetSiblingIndex() + 1);
            }

            _wheelIcon.sprite = Resources.Load<Sprite>("Activity/icon_wheel");
        }
    }
}
