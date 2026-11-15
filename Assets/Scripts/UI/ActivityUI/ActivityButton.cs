using Cysharp.Threading.Tasks;
using Custom.Activity;
using DG.Tweening;
using Framework;
using Spine.Unity;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CasualGame
{
    public abstract class ActivityButton : MonoBehaviour
    {
        [SerializeField] private float badgeBreathScale = 1.05f, badgeBreathDuration = 1.1f;

        protected Button Button;
        protected RectTransform Badge;
        protected SkeletonGraphic IconSpine, FootSpine;
        protected GameObject RedDot, LockMask;
        protected TMP_Text NameTxt, LockLvTxt;

        protected IHomeActivity Activity;

        /// 入口骨架的 Addressables 地址
        protected abstract string SpineAsset { get; }

        /// 入口骨架要播的动画
        protected abstract string SpineAniName { get; }

        /// Spine 的 Scale大小
        protected abstract float Scale { get; }

        private Tween _badgeTween;
        private SkeletonDataAsset _spine;
        private bool _spineLoading;
        private bool _spineReady;

        protected void Awake()
        {
            Button = GetComponent<Button>();
            Badge = (RectTransform)transform.Find("Badge");
            FootSpine = transform.Find("Plate").GetComponent<SkeletonGraphic>();
            IconSpine = transform.Find("Plate/IconSpine").GetComponent<SkeletonGraphic>();
            RedDot = Badge.Find("RedDot").gameObject;
            NameTxt = transform.Find("Plate/name").GetComponent<TMP_Text>();
            LockMask = transform.Find("LockMask").gameObject;
            LockLvTxt = LockMask.transform.Find("LockLv").GetComponent<TMP_Text>();

            // 骨架是按活动异步加载的，加载完成前先藏着，避免露出预制体里的默认骨架
            IconSpine.gameObject.SetActive(false);
            Button.onClick.AddListener(OnClick);
        }

        public void Setup(IHomeActivity homeActivity)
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

        /// 每个活动用自己的入口骨架，所以按地址加载后再播动画
        private void RefreshIcon() => LoadIconSpineAsync().Forget();

        protected virtual void OnIconSpineReady()
        {
        }

        /// <summary>骨架已经初始化过，之后刷新只切动画时调用。</summary>
        protected virtual void OnIconSpineRefreshed()
        {
        }

        private async UniTaskVoid LoadIconSpineAsync()
        {
            if (_spine == null)
            {
                if (_spineLoading) return;

                _spineLoading = true;
                _spine = await GameRoot.Res.LoadAsset<SkeletonDataAsset>(SpineAsset);
                if (_spine == null) Debug.LogError($"[ActivityButton] 入口骨架加载失败: {SpineAsset}");
                _spineLoading = false;
            }

            if (_spine == null) return;

            // 骨架只初始化一次，之后刷新只换动画（存钱罐空/满这种）
            if (_spineReady)
            {
                SkeletonHelper.PlayAnimation(IconSpine, SpineAniName);
                OnIconSpineRefreshed();
                return;
            }

            _spineReady = true;
            IconSpine.skeletonDataAsset = _spine;
            SkeletonHelper.SetupSkeleton(IconSpine, SpineAniName);
            IconSpine.transform.localScale = Vector3.one * Scale;
            NameTxt.alpha = 0;
            SkeletonHelper.PlaySequence(FootSpine, "Open", "Idle", () => { NameTxt.DOFade(1, 0.5f); });
            OnIconSpineReady();
        }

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