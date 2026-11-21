using DG.Tweening;
using TMPro;
using UnityEngine;

namespace CasualGame
{
    /// <summary>
    /// 顶部横条动画里飞行的 "+N" 文字。
    /// 预制体放在 AttachParentPrefabPool 里复用，不要运行时 new + Destroy。
    /// </summary>
    public class GainTextCell : AttachPoolPrefabBase
    {
        [SerializeField] private TextMeshProUGUI txt;

        public RectTransform Rect => (RectTransform)transform;

        public TextMeshProUGUI Txt => txt;

        /// <summary>设置要显示的数字（显示成 +N），并把位置/缩放/透明度重置到初始状态。</summary>
        public void SetValue(int value, Vector2 position)
        {
            txt.text = "x" + value;
            Rect.anchoredPosition = position;
            Rect.localScale = Vector3.one * 0.4f;
            txt.alpha = 0f;
        }

        public override void Spawn()
        {
            gameObject.SetActive(true);
            Rect.localScale = Vector3.one * 0.4f;
            if (txt != null) txt.alpha = 0f;
        }

        public override void DeSpawn()
        {
            Rect.DOKill();
            if (txt != null)
            {
                txt.DOKill();
                txt.alpha = 0f;
            }

            gameObject.SetActive(false);
        }
    }
}