using Custom.Activity;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.Serialization;
using UnityEngine.UI;

namespace CasualGame
{
    public class ActivityButton : MonoBehaviour
    {
        [FormerlySerializedAs("m_Icon")] [SerializeField]
        private Image mIcon;

        [SerializeField] private GameObject lockMask;
        [SerializeField] private TextMeshProUGUI lockLvTxt;
        [SerializeField] private TextMeshProUGUI nameTxt;

        [FormerlySerializedAs("m_RedDot")] [SerializeField]
        private GameObject mRedDot;

        [FormerlySerializedAs("m_Badge")] [SerializeField]
        private RectTransform mBadge;

        [FormerlySerializedAs("m_Button")] [SerializeField]
        private Button mButton;

        [Header("动效参数")] [SerializeField] private float mBadgeBreathScale = 1.05f;

        [SerializeField] private float mBadgeBreathDuration = 1.1f;

        [SerializeField] private float mIconPunchScale = 1.14f;

        [SerializeField] private float mIconSwingAngle = 9f;

        [SerializeField] private float mIconIdleInterval = 1.2f;

        private IHomeActivity _mActivity;
        private Tween _mBadgeTween;
        private Sequence _mIconTween;

        private void Awake()
        {
            mButton = GetComponent<Button>();
            mButton.onClick.AddListener(OnClick);
        }

        public void Setup(IHomeActivity activity, Sprite icon)
        {
            _mActivity = activity;
            mIcon.sprite = icon;
            nameTxt.text = activity.GetEntranceName();
            mRedDot.SetActive(activity.RedPointCount() > 0);
            RefreshLockMask();
            PlayIdle();
        }

        /// <summary>等级不足时盖住整个按钮。</summary>
        public void RefreshLockMask()
        {
            int unlockLv = _mActivity.ActivityInfo.UnlockLv;
            bool locked = ProxyManager.UserProxy.GameLevel < unlockLv;
            lockMask.SetActive(locked);
            if (locked) lockLvTxt.text = $"Lv.{unlockLv}";
        }

        /// <summary>徽章呼吸 + 图标弹跳摆动。相位错开，看起来更自然。</summary>
        private void PlayIdle()
        {
            _mBadgeTween?.Kill();
            _mIconTween?.Kill();

            float phase = Random.Range(0f, 0.5f);

            // 圆形徽章：只做缓慢呼吸缩放，底座不动
            mBadge.localScale = Vector3.one;
            mBadge.anchoredPosition = new Vector2(mBadge.anchoredPosition.x, 32);
            _mBadgeTween = mBadge
                .DOScale(mBadgeBreathScale, mBadgeBreathDuration)
                .SetLoops(-1, LoopType.Yoyo)
                .SetEase(Ease.InOutSine)
                .SetDelay(phase)
                .SetUpdate(true);

            // 图标：压扁 → 弹起 + 轻摆 → 回正反向摆 → 停顿，循环
            RectTransform icon = mIcon.rectTransform;
            icon.localScale = Vector3.one;
            icon.localRotation = Quaternion.identity;

            Sequence seq = DOTween.Sequence().SetUpdate(true).SetDelay(phase + 0.2f);

            seq.Append(icon.DOScale(new Vector3(mIconPunchScale * 0.92f, mIconPunchScale * 0.92f, 1f), 0.12f)
                .SetEase(Ease.OutQuad));
            seq.Append(icon.DOScale(new Vector3(mIconPunchScale, mIconPunchScale, 1f), 0.16f)
                .SetEase(Ease.OutBack));
            seq.Join(icon.DOLocalRotate(new Vector3(0f, 0f, mIconSwingAngle), 0.16f).SetEase(Ease.OutSine));

            seq.Append(icon.DOScale(Vector3.one, 0.26f).SetEase(Ease.InOutSine));
            seq.Join(icon.DOLocalRotate(new Vector3(0f, 0f, -mIconSwingAngle * 0.6f), 0.26f)
                .SetEase(Ease.InOutSine));

            seq.Append(icon.DOLocalRotate(Vector3.zero, 0.2f).SetEase(Ease.InOutSine));
            seq.AppendInterval(mIconIdleInterval);

            seq.SetLoops(-1, LoopType.Restart);
            _mIconTween = seq;
        }

        private void OnClick()
        {
            if (lockMask.activeSelf)
            {
                return;
            }

            // 点击只让图标缩一下，底座保持不动
            RectTransform icon = mIcon.rectTransform;
            _mIconTween?.Kill();
            icon.DOKill();
            icon.localScale = Vector3.one * 0.86f;
            icon.DOScale(Vector3.one, 0.22f).SetEase(Ease.OutBack).SetUpdate(true).OnComplete(PlayIdle);
            _mActivity.ClickActivityUI();
        }

        private void OnDestroy()
        {
            _mBadgeTween?.Kill();
            _mIconTween?.Kill();
            if (mIcon != null) mIcon.rectTransform.DOKill();
        }
    }
}