using System;
using System.Collections.Generic;
using Cysharp.Threading.Tasks;
using Custom.Activity;
using DG.Tweening;
using Framework;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CasualGame
{
    /// <summary>
    /// 主页顶部的活动横条：左边头盔图标、中间"头盔数/需求"进度、点一下打开活动面板。
    /// 通关回主页时会播加头盔动画：头盔在横条中间生成 → 滑到对应倍率 → 数字线性变化 →
    /// 飞进左侧图标 → 进度条推进 → 满了领奖并进入下一阶段。
    /// </summary>
    public class HomeTopBar : MonoBehaviour
    {
        [Header("引用")]
        [SerializeField] private Button button;
        [SerializeField] private Image fill;
        [SerializeField] private TMP_Text countTxt;
        [SerializeField] private RectTransform helmetIcon;
        [SerializeField] private RectTransform fxRoot;
        [SerializeField] private RectTransform strip;
        [SerializeField] private CanvasGroup stripGroup;
        [SerializeField] private RectTransform[] multiplierSlots;

        [Header("动画")]
        [SerializeField] private float fillDuration = 0.5f;

        private Sprite _helmetSprite;
        private bool _playing;

        private static TopActivity Activity => ActivityManager.GetActivity<TopActivity>();

        private void Awake()
        {
            button.onClick.AddListener(OnClick);

            var helmet = helmetIcon.Find("Helmet")?.GetComponent<Image>();
            if (helmet != null) _helmetSprite = helmet.sprite;

            strip.gameObject.SetActive(false);
        }

        private void OnEnable() => PlayPendingGain();

        // ---------------- 刷新 ----------------

        public void Refresh()
        {
            TopActivity activity = Activity;
            if (activity == null) return;

            if (activity.AllDone)
            {
                Apply(1f, "MAX");
            }
            else
            {
                Apply(activity.Progress, $"{activity.Helmet}/{activity.NeedHelmet}");
            }

            PlayPendingGain();
        }

        private void Apply(float progress, string text)
        {
            fill.fillAmount = progress;
            countTxt.text = text;
        }

        private void OnClick()
        {
            UIMgr.Instance.OpenUIForm(UIFormType.TopActivityForm);
        }

        // ---------------- 加头盔动画 ----------------

        /// <summary>有还没播的加头盔就播一次（通关时 AddWin 会累加）。</summary>
        public void PlayPendingGain()
        {
            if (_playing) return;

            TopActivity activity = Activity;
            if (activity == null) return;

            int gain = TopActivity.TakePendingGain();
            if (gain <= 0) return;

            PlayGainAsync(activity, gain).Forget();
        }

        private async UniTaskVoid PlayGainAsync(TopActivity activity, int gain)
        {
            _playing = true;
            button.interactable = false;

            int need = activity.NeedHelmet;
            int helmet = activity.Helmet;
            int before = Mathf.Max(0, helmet - gain);
            int multiplier = TopActivity.GetMultiplier(activity.Streak);

            // 先回到"加之前"的状态
            Apply(need > 0 ? Mathf.Clamp01(before / (float)need) : 0f, $"{before}/{need}");

            // 1. 横条中间生成一个头盔
            RectTransform barRect = (RectTransform)countTxt.transform.parent;
            RectTransform flying = CreateFlyingHelmet(out TMP_Text numTxt);
            flying.position = barRect.position;
            flying.localScale = Vector3.one * 0.3f;
            numTxt.text = "1";
            flying.DOScale(1f, 0.2f).SetEase(Ease.OutBack);
            await UniTask.Delay(TimeSpan.FromSeconds(0.2f), DelayType.UnscaledDeltaTime);

            // 2. 倍率滑条（x1 没有可滑的，跳过）
            bool hasStrip = multiplier > 1;
            if (hasStrip)
            {
                strip.gameObject.SetActive(true);
                strip.SetAsLastSibling();
                stripGroup.alpha = 0f;
                stripGroup.DOFade(1f, 0.15f);

                RectTransform slot = multiplierSlots[MultiplierIndex(multiplier)];
                flying.DOMove(slot.position, 0.35f).SetEase(Ease.OutCubic);
            }

            // 3. 头盔下的数字线性变化到倍率值
            float delay = hasStrip ? 0.35f : 0.05f;
            float countVal = 1f;
            DOTween.To(() => countVal, v =>
                {
                    countVal = v;
                    numTxt.text = Mathf.RoundToInt(v).ToString();
                }, gain, 0.45f)
                .SetDelay(delay)
                .SetEase(Ease.Linear);
            await UniTask.Delay(TimeSpan.FromSeconds(delay + 0.45f), DelayType.UnscaledDeltaTime);

            // 4. 飞进左侧图标
            if (hasStrip)
            {
                stripGroup.DOFade(0f, 0.12f).OnComplete(() => strip.gameObject.SetActive(false));
            }

            numTxt.gameObject.SetActive(false);
            flying.DOMove(helmetIcon.position, 0.3f).SetEase(Ease.InCubic);
            flying.DOScale(0.45f, 0.3f);
            await UniTask.Delay(TimeSpan.FromSeconds(0.3f), DelayType.UnscaledDeltaTime);

            Destroy(flying.gameObject);
            helmetIcon.DOPunchScale(Vector3.one * 0.18f, 0.25f, 6, 0.6f);

            // 5. 进度条推进
            float target = need > 0 ? Mathf.Clamp01(helmet / (float)need) : 0f;
            fill.DOFillAmount(target, fillDuration).SetEase(Ease.OutCubic);

            float fromCount = before;
            DOTween.To(() => fromCount, v => SetCountText(Mathf.RoundToInt(v), need), helmet, fillDuration)
                .SetEase(Ease.OutCubic);
            await UniTask.Delay(TimeSpan.FromSeconds(fillDuration), DelayType.UnscaledDeltaTime);

            // 6. 进度满了就领奖，再进下一阶段（可能一次填满多个小阶段）
            int guard = 0;
            while (activity.CanClaim && guard++ < 10)
            {
                List<ItemData> rewards = activity.TryClaim();
                if (rewards == null) break;

                Vector3 start = barRect.position;
                foreach (ItemData item in rewards)
                {
                    EffectManager.PlayFlyEffect(item, start, EffectManager.GetFlyEndPosition(item.id));
                }

                fill.fillAmount = 0f;
                await UniTask.Delay(TimeSpan.FromSeconds(0.25f), DelayType.UnscaledDeltaTime);

                if (activity.AllDone)
                {
                    Apply(1f, "MAX");
                    break;
                }

                fill.fillAmount = activity.Progress;
                SetCountText(activity.Helmet, activity.NeedHelmet);
                await UniTask.Delay(TimeSpan.FromSeconds(0.35f), DelayType.UnscaledDeltaTime);
            }

            _playing = false;
            button.interactable = true;
            Refresh();
        }

        private void SetCountText(int helmet, int need)
        {
            countTxt.text = $"{Mathf.Clamp(helmet, 0, need)}/{need}";
        }

        private static int MultiplierIndex(int multiplier) => multiplier switch
        {
            5 => 0,
            10 => 1,
            50 => 2,
            _ => 3,
        };

        private RectTransform CreateFlyingHelmet(out TMP_Text numTxt)
        {
            var go = new GameObject("GainHelmet", typeof(RectTransform), typeof(CanvasGroup));
            var rect = (RectTransform)go.transform;
            rect.SetParent(fxRoot, false);
            rect.sizeDelta = new Vector2(96f, 96f);

            var image = go.AddComponent<Image>();
            image.sprite = _helmetSprite;
            image.preserveAspect = true;
            image.raycastTarget = false;

            var numGo = new GameObject("Num", typeof(RectTransform));
            var numRect = (RectTransform)numGo.transform;
            numRect.SetParent(rect, false);
            numRect.sizeDelta = new Vector2(180f, 60f);
            numRect.anchoredPosition = new Vector2(0f, -64f);

            numTxt = numGo.AddComponent<TextMeshProUGUI>();
            numTxt.font = countTxt.font;
            numTxt.fontSharedMaterial = countTxt.fontSharedMaterial;
            numTxt.fontSize = 42;
            numTxt.color = new Color(1f, 0.93f, 0.68f, 1f);
            numTxt.alignment = TextAlignmentOptions.Center;
            numTxt.raycastTarget = false;

            var outline = numGo.AddComponent<Outline>();
            outline.effectColor = new Color(0.06f, 0.1f, 0.22f, 1f);
            outline.effectDistance = new Vector2(2f, -2f);

            rect.SetAsLastSibling();
            return rect;
        }
    }
}
