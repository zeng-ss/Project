using Custom.Activity;
using DG.Tweening;
using Spine.Unity;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CasualGame
{
    public class ActivityButton : MonoBehaviour
    {
        [Header("动效参数")] [SerializeField] private float badgeBreathScale = 1.05f;
        [SerializeField] private float badgeBreathDuration = 1.1f;

        protected Button Button;
        protected RectTransform Badge;
        protected SkeletonGraphic IconSpine;
        protected GameObject RedDot;
        protected TMP_Text NameTxt;
        protected GameObject LockMask;
        protected TMP_Text LockLvTxt;

        protected IHomeActivity Activity;

        private Tween _badgeTween;

        protected virtual void Awake()
        {
            Button = GetComponent<Button>();
            Badge = (RectTransform)transform.Find("Badge");
            IconSpine = Badge.Find("IconSpine").GetComponent<SkeletonGraphic>();
            RedDot = Badge.Find("RedDot").gameObject;
            NameTxt = transform.Find("Plate/name").GetComponent<TMP_Text>();
            LockMask = transform.Find("LockMask").gameObject;
            LockLvTxt = LockMask.transform.Find("LockLv").GetComponent<TMP_Text>();

            Button.onClick.AddListener(OnClick);
        }

        public virtual void Setup(IHomeActivity homeActivity)
        {
            Activity = homeActivity;
            NameTxt.text = homeActivity.GetEntranceName();
            Refresh();
        }

        public void Refresh()
        {
            RedDot.SetActive(Activity.RedPointCount() > 0);
            int unlockLv = Activity.ActivityInfo.UnlockLv;
            bool locked = ProxyManager.UserProxy.GameLevel < unlockLv;

            LockMask.SetActive(locked);
            if (locked) LockLvTxt.text = $"Lv.{unlockLv}";
            RefreshIcon();
            PlayIdle();
        }

        /// <summary>图标显示，默认播 IconSpine 的待机动画；子类可换成别的表现。</summary>
        protected virtual void RefreshIcon() => SkeletonHelper.SetupSkeleton(IconSpine);

        private void PlayIdle()
        {
            _badgeTween?.Kill();
            Badge.localScale = Vector3.one;
            _badgeTween = Badge
                .DOScale(badgeBreathScale, badgeBreathDuration)
                .SetLoops(-1, LoopType.Yoyo)
                .SetEase(Ease.InOutSine)
                .SetUpdate(true);
        }

        private void OnClick()
        {
            if (LockMask.activeSelf) return;
            Activity.ClickActivityUI();
        }

        private void OnDestroy()
        {
            _badgeTween?.Kill();
        }
    }
}