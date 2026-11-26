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
        protected Image BgFill;

        protected IHomeActivity Activity;

        protected string SpineAsset => Activity?.ActivityInfo?.SpinePath;

        /// 入口骨架要播的动画
        protected abstract string SpineAniName { get; }

        /// Spine 的 Scale大小
        protected abstract float Scale { get; }

        private Tween _badgeTween;
        private bool _spineReady;

        protected void Awake()
        {
            Button = GetComponent<Button>();
            Badge = (RectTransform)transform.Find("Badge");
            BgFill = Badge.Find("Fill").GetComponent<Image>();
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
            BgFill.fillAmount = Mathf.Clamp01(Activity.EntryProgress);
            int unlockLv = Activity.ActivityInfo.UnlockLv;
            bool locked = ProxyManager.UserProxy.GameLevel < unlockLv;

            LockMask.SetActive(locked);
            if (locked) LockLvTxt.text = $"Lv.{unlockLv}";
            LoadIconSpineAsync().Forget();
            PlayIdle();
        }

        protected virtual void OnIconSpineReady()
        {
        }

        /// 每个活动用自己的入口骨架，所以按地址加载后再播动画
        protected virtual void OnIconSpineRefreshed()
        {
        }

        private async UniTaskVoid LoadIconSpineAsync()
        {
            string address = SpineAsset;
            if (string.IsNullOrEmpty(address) || address == "-1")
            {
                Debug.LogError($"[ActivityButton] 活动 {Activity?.ActivityInfo?.Id} 没配入口 Spine");
                return;
            }

            var spineAsset = await GameRoot.Res.LoadAsset<SkeletonDataAsset>(address);
            if (spineAsset == null)
            {
                Debug.LogError($"[ActivityButton] 入口骨架加载失败: {address}");
                return;
            }

            // 骨架只初始化一次，之后刷新只换动画
            if (_spineReady)
            {
                SkeletonHelper.PlayAnimation(IconSpine, SpineAniName);
                OnIconSpineRefreshed();
                return;
            }

            _spineReady = true;
            IconSpine.skeletonDataAsset = spineAsset;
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
            PlaySoundManager.Instance.PlaySound(Constant.Audio.ClickButton);
            Activity.ClickActivityUI();
        }

        private void OnDestroy()
        {
            _badgeTween?.Kill();
        }
    }
}