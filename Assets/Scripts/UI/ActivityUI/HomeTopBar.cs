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
    public class HomeTopBar : MonoBehaviour
    {
        /// 倍率档位条的隐藏/展示位置。
        private const float StripHideY = -15f;

        private const float StripShowY = -92f;

        /// 剩余时间多久刷一次
        private const float TimeRefreshInterval = 60;

        /// 创建头盔时中间那个特效的尺寸
        private const float HelmetEffectSize = 180;

        /// 头盔特效弹出后的缩放
        private const float HelmetEffectScale = 1.1f;

        /// 创建头盔时全屏黑遮罩的透明度
        private const float DimAlpha = 0.95f;

        [Header("引用")] [SerializeField] private Button button;
        [SerializeField] private Image fill;
        [SerializeField] private TMP_Text countTxt, timeTxt, frameTxt;
        [SerializeField] private RectTransform helmetIcon, fxRoot, strip, frame;
        [SerializeField] private CanvasGroup stripGroup;
        [SerializeField] private RectTransform[] multiplierSlots;
        [SerializeField] private RewardCell rewardCell;

        [Tooltip("生成头盔时背后的爆炸光效（UI 精灵表预制体）")] [SerializeField]
        private GameObject helmetBurstPrefab;

        [Tooltip("进度条满进度时的宽度；0 = 按 Bar 宽度自动算")] [SerializeField]
        private float fillFullWidth;

        private readonly AtlasLoader _atlasLoader = new();

        private Sequence _sequence;
        public static bool Playing { get; private set; }
        private RawImage _burst;
        private UiSpriteSheet _burstSheet;

        private static TopActivity Activity => ActivityManager.GetActivity<TopActivity>();

        private void Awake()
        {
            button.onClick.AddListener(OnClick);

            // 档位条初始收在横条下面
            strip.anchoredPosition = new Vector2(strip.anchoredPosition.x, StripHideY);
            stripGroup.alpha = 0f;

            RectTransform fillRect = fill.rectTransform;

            // 满宽 = Bar 宽度减左右内边距；Inspector 里填大了也要夹回来，否则进度条会顶出横条
            var bar = fillRect.parent as RectTransform;
            float autoWidth = bar != null
                ? bar.rect.width - fillRect.anchoredPosition.x * 2f
                : fillRect.sizeDelta.x;
            fillFullWidth = fillFullWidth <= 0f ? autoWidth : Mathf.Min(fillFullWidth, autoWidth);
        }

        private void OnEnable()
        {
            CancelInvoke();
            InvokeRepeating(nameof(RefreshTimeText), 0f, TimeRefreshInterval);
            DebugTime.Changed += RefreshTimeText;
            Refresh();
        }

        private void OnDisable()
        {
            CancelInvoke();
            DebugTime.Changed -= RefreshTimeText;
            _sequence?.Kill();
            _sequence = null;
            ReleaseBurst();
            UiMask.Hide(0f);
            Playing = false;
            button.interactable = true;
        }

        // ---------------- 刷新 ----------------

        public void Refresh()
        {
            Activity?.RefreshTimeState();

            if (!Playing) UiMask.Hide(0f);

            RefreshContent();
            RefreshTimeText();

            // 已经满了但没有待播的加头盔（比如上次运行临满就退出），直接进领奖流程，
            // 否则 CanClaim 会一直挡着「开始游戏」按钮
            if (Activity != null && Activity.CanClaim && !TopActivity.HasPendingGain && !Playing) PlayClaimStep();
            else PlayPendingGain();
        }

        /// <summary>进度、数量、当前阶段的奖励。</summary>
        private void RefreshContent()
        {
            TopActivity activity = Activity;
            if (activity == null) return;

            if (Playing) return;

            int need = activity.NeedHelmet;
            // 队列里还没播的加头盔先扣掉：从关卡回主界面时 HelmetNum 已经加过了，
            // 直接显示会先跳到终点，再被动画倒回起点
            int helmet = Mathf.Max(0, activity.Helmet - TopActivity.PendingGainTotal);

            if (activity.AllDone)
            {
                SetProgress(1f);
                countTxt.text = "All Finished!";
            }
            else
            {
                SetProgress(need > 0 ? helmet / (float)need : 0f);
                countTxt.text = $"{helmet}/{need}";
            }

            RefreshReward();
        }

        /// <summary>右边那个奖励格：当前阶段有什么就显示什么，全领完就藏起来。</summary>
        private void RefreshReward()
        {
            TopActivity activity = Activity;
            DRTopActivity config = activity?.StageConfig;
            if (config == null)
            {
                rewardCell.gameObject.SetActive(false);
                return;
            }

            rewardCell.gameObject.SetActive(true);
            var rewards = config.ItemDatas;
            if (rewards.Count == 1) rewardCell.SetData(rewards[0], _atlasLoader);
            else rewardCell.SetMultipleData(rewards, 2).Forget();
        }

        private void RefreshTimeText()
        {
            TopActivity activity = Activity;
            if (activity == null) return;

            string text = activity.GetRemainTimeText();
            timeTxt.text = text;
        }

        private void SetProgress(float progress)
        {
            fill.rectTransform.sizeDelta = new Vector2(MaxFillWidth(fillFullWidth * Mathf.Clamp01(progress)),
                fill.rectTransform.sizeDelta.y);
        }

        /// <summary>再夹一次：即使 Bar 尺寸变了或 fillFullWidth 配大了，也顶不出横条。</summary>
        private float MaxFillWidth(float width)
        {
            var bar = fill.rectTransform.parent as RectTransform;
            return Mathf.Min(width, Mathf.Max(0f, bar.rect.width - fill.rectTransform.anchoredPosition.x));
        }

        /// <summary>进度条按宽度补间（from/to 都按 0~1 的进度，避免依赖当前状态）。</summary>
        private Tween ProgressTween(float from, float to, float duration)
        {
            float width = fillFullWidth;
            return DOTween
                .To(v => fill.rectTransform.sizeDelta = new Vector2(MaxFillWidth(v), fill.rectTransform.sizeDelta.y),
                    width * Mathf.Clamp01(from), width * Mathf.Clamp01(to), duration)
                .SetEase(Ease.OutCubic);
        }

        private void SetCountText(float helmet, int need)
        {
            countTxt.text = $"{Mathf.Clamp(Mathf.RoundToInt(helmet), 0, need)}/{need}";
        }

        private void OnClick()
        {
            PlaySoundManager.Instance.PlaySound(Constant.Audio.ClickButton);
            UIMgr.Instance.OpenUIForm(UIFormType.TopActivityForm);
        }

        /// 有还没播的加头盔就播一次
        public void PlayPendingGain()
        {
            if (Playing || Activity == null) return;

            int gain = TopActivity.TakePendingGain();
            if (gain <= 0) return;
            Playing = true;
            PlayGainAsync(gain).Forget();
        }

        private async UniTaskVoid PlayGainAsync(int gain)
        {
            await UniTask.WaitUntil(() => !TransitionForm.IsOpening);
            button.interactable = false;

            int need = Activity.NeedHelmet;
            // 队首就是这次要播的数量，同时也是这一把的倍率
            int multiplier = gain;

            // HelmetNum 已经包含队列里所有的加成了，这里要扣掉"这次之后还没播的"，才是这次播完的显示值
            int after = Mathf.Max(0, Activity.Helmet - TopActivity.PendingGainTotal);
            int before = Mathf.Max(0, after - gain);

            EffectPool effect = await EffectManager.SpawnEffect(new ItemData((int)ItemType.Helmet), true);

            await UniTask.NextFrame();

            RectTransform flying = (RectTransform)effect.transform;
            effect.ChangeSize(HelmetEffectSize);
            flying.anchoredPosition = Vector2.zero;
            flying.localScale = Vector3.one * 0.2f;
            frame.anchoredPosition = new Vector2(-41, -35.4f);

            int slot = TopActivity.MultiplierIndex(multiplier);
            // 档位框那里弹出来的 +N，会跳到头盔下面的数字上；两个位置都在这里一次算好
            Vector2 gainFrom = SlotShownPosition(slot);
            // 往下挪一点，别盖住档位条上"x5"那个字
            gainFrom.y -= 45f;
            Vector2 gainTo = flying.anchoredPosition + effect.TxtOffset * HelmetEffectScale;
            var gainText = SpawnGainText(gain, gainFrom);

            // 背景爆炸：起始状态要在建 tween 之前摆好（DOTween 创建时就取起始值）
            _burst = GetBurst();
            _burst.rectTransform.localScale = Vector3.zero;
            _burst.color = new Color(1f, 1f, 1f, 0f);

            _sequence = DOTween.Sequence();
            // 0. 回到"加之前"的进度和数字
            _sequence.AppendCallback(() =>
            {
                SetProgress(need > 0 ? before / (float)need : 0f);
                SetCountText(before, need);
                frameTxt.text = "x" + 0;
            });

            // 全局遮罩：盖住除横条外的所有东西，横条和头盔特效保持在它上面
            Image mask = UiMask.Show(0f, 0f);
            UiMask.KeepVisible(gameObject);
            UiMask.KeepVisible(effect.gameObject, UiMask.VisibleSortingOrder + 1);

            // 1. 全屏遮罩淡入，头盔在屏幕中间弹出来
            _sequence.Append(mask.DOFade(DimAlpha, 0.12f).SetEase(Ease.OutQuad));
            _sequence.Append(flying.DOScale(HelmetEffectScale, 0.7f).SetEase(Ease.OutBack));

            // 背后的爆炸光效跟着头盔一起炸开
            _sequence.InsertCallback(0.12f, PlayBurst);
            _sequence.Join(_burst.rectTransform.DOScale(Vector3.one * 0.8f, 0.7f).SetEase(Ease.OutCubic));
            _sequence.Join(_burst.DOFade(1f, 0.3f));

            if (multiplier != 1)
            {
                // 2. 倍率档位条滑出来
                _sequence.Append(strip.DOAnchorPosY(StripShowY, 0.5f).SetEase(Ease.OutCubic));
                _sequence.Join(stripGroup.DOFade(1f, 0.3f));

                _sequence.Append(frame.DOAnchorPosX(multiplierSlots[slot].anchoredPosition.x, 1f));
                _sequence.Join(frame.DOScale(Vector3.one * 1.15f, 0.2f));
                _sequence.Join(
                    DOTween.To(() => 0, x => frameTxt.text = "x" + x, multiplier, 1f)
                        .SetEase(Ease.Linear)
                );
                _sequence.AppendCallback(() =>
                {
                    frameTxt.text = "x" + multiplier;
                    gainText.gameObject.SetActive(true);
                });

                _sequence.Append(frame.DOScale(Vector3.one, 0.2f));
                // 3. 档位框到位后弹一个 +N，跳到头盔下面的数字上，让玩家看到"正在加"
                _sequence.Append(gainText.Rect.DOScale(1f, 0.3f).SetEase(Ease.OutBack));
                _sequence.Join(gainText.Txt.DOFade(1f, 0.2f));
                _sequence.Append(gainText.Rect.DOJumpAnchorPos(gainTo, 45f, 1, 0.5f).SetEase(Ease.InQuad));
                _sequence.AppendCallback(() => TopcoverForm.Instance.GainTextPool.DeSpawn(gainText));
                _sequence.Append(effect.DoPunchScaleTxt());

                // 4. 文字落进数字里之后，头盔下面的数字线性涨到这次加的数量
                int counter = 1;
                _sequence.Join(DOTween
                    .To(() => counter, v =>
                    {
                        counter = v;
                        effect.SetTxt(v);
                    }, gain, 0.6f).SetEase(Ease.Linear));

                // 5. 档位条收回去，头盔飞进左边图标
                _sequence.Append(strip.DOAnchorPosY(StripHideY, 0.3f).SetEase(Ease.InCubic));
                _sequence.Join(stripGroup.DOFade(0f, 0.2f));
            }

            _sequence.AppendCallback(FadeOutBurst);
            _sequence.Append(flying
                .DOJumpAnchorPos(ToTopcoverLocal(helmetIcon, helmetIcon.rect.center), 45f, 1, 0.4f)
                .SetEase(Ease.InCubic));

            // 6. 落地：回收头盔特效、图标弹一下，进度条按宽度推进
            _sequence.AppendCallback(() =>
            {
                UiMask.Hide();
                PrefabPool.Instance.DeSpawn(effect);
                helmetIcon.DOPunchScale(Vector3.one * 0.18f, 0.25f, 6, 0.6f);
            });

            _sequence.Append(ProgressTween(need > 0 ? before / (float)need : 0f, need > 0 ? after / (float)need : 0f,
                0.8f));
            _sequence.Join(DOTween
                .To(v => SetCountText(v, need), before, after, 0.8f).SetEase(Ease.OutCubic));
            _sequence.OnComplete(PlayClaimStep);
        }

        /// 进度满了就领奖并换下一阶段
        private void PlayClaimStep() => PlayClaimStepAsync().Forget();

        private async UniTaskVoid PlayClaimStepAsync()
        {
            // 同上：领奖是上一条 Sequence 的 OnComplete 里触发的，跳一帧再建新序列
            await UniTask.NextFrame();
            PlayClaimStepInternal();
        }

        private void PlayClaimStepInternal()
        {
            TopActivity activity = Activity;
            if (activity.CanClaim)
            {
                // 领奖要弹面板/飞奖励，先把遮罩收掉
                UiMask.Hide();
                List<ItemData> rewards = activity.TryClaim();
                PlayClaimReward(rewards);
                PlayClaimProgress();
                return;
            }

            Finish();
        }

        private void PlayClaimReward(List<ItemData> rewards)
        {
            if (rewards.Count == 1)
            {
                EffectManager.PlayFlyEffect(rewards[0], rewardCell.transform.position,
                    EffectManager.GetFlyEndPosition(rewards[0].id));
                return;
            }

            TreasureClaimForm.Show(2, rewards, UIMgr.Instance.GetGroupRoot()).Forget();
        }

        /// 领完一个阶段：清空 → 换下一阶段的奖励 → 再填上剩余头盔
        private void PlayClaimProgress()
        {
            bool allDone = Activity.AllDone;
            int need = Activity.NeedHelmet;
            int helmet = Activity.Helmet;
            float target = allDone ? 1f : Activity.Progress;

            Sequence step = DOTween.Sequence();
            step.AppendCallback(() =>
            {
                SetProgress(0f);
                SetCountText(0f, need);
                RefreshReward();
                RefreshTimeText();
            });

            step.AppendInterval(0.2f);
            step.Append(ProgressTween(0f, target, 0.8f));
            step.Join(DOTween.To(v => SetCountText(v, need), 0f, helmet, 0.8f).SetEase(Ease.OutCubic));
            step.AppendCallback(() =>
            {
                if (!allDone) return;
                SetProgress(1f);
                countTxt.text = "All Finished!";
                rewardCell.gameObject.SetActive(false);
            });

            step.AppendInterval(0.15f);
            step.OnComplete(PlayClaimStep);
        }

        private void Finish()
        {
            UiMask.Hide();
            _sequence = null;
            Playing = false;
            button.interactable = true;
            Refresh();

            // 整段顶部活动动画播完（没有下一条加头盔队列、也没有待领奖）→ 播 Cup 活动按钮旁的加 Cup 动画
            TopActivity activity = Activity;
            bool moreToPlay = Playing || (activity != null && activity.HasPendingReward);
            if (!moreToPlay) GetComponentInParent<HomeActivityBar>()?.PlayCupGainEffect();
        }

        // ---------------- +N 文字 ----------------

        /// <summary>档位条滑出后某个档位在 Topcover 上的位置（+N 从这里弹出来）。</summary>
        private Vector2 SlotShownPosition(int slot)
        {
            Vector2 hidden = strip.anchoredPosition;
            strip.anchoredPosition = new Vector2(hidden.x, StripShowY);

            Vector2 pos = ToTopcoverLocal(multiplierSlots[slot], Vector3.zero);

            strip.anchoredPosition = hidden;
            return pos;
        }

        // ---------------- 头盔背景光效 ----------------

        /// <summary>取（没有就建）背景光效，挂在 Topcover 上，返回时是隐藏状态。</summary>
        private RawImage GetBurst()
        {
            if (_burst != null) return _burst;
            if (helmetBurstPrefab == null || TopcoverForm.Instance == null) return null;

            GameObject go = Instantiate(helmetBurstPrefab, TopcoverForm.Instance.Rect, false);
            go.name = "HelmetBurst";

            _burst = go.GetComponent<RawImage>();
            _burstSheet = go.GetComponent<UiSpriteSheet>();

            go.SetActive(false);
            return _burst;
        }

        /// <summary>从头开始播一遍。</summary>
        private void PlayBurst()
        {
            if (_burst == null) return;
            _burst.gameObject.SetActive(true);
            _burstSheet.Play();
        }

        /// <summary>淡出并隐藏，下次再播会从头开始。</summary>
        private void FadeOutBurst()
        {
            if (_burst == null || !_burst.gameObject.activeSelf) return;
            _burst.DOKill();
            _burst.DOFade(0f, 0.25f).OnComplete(() => { _burst.gameObject.SetActive(false); });
        }

        private void ReleaseBurst()
        {
            if (_burst == null) return;

            Destroy(_burst.gameObject);
            _burst = null;
            _burstSheet = null;
        }

        /// 从对象池拿一个 +N 文字
        private GainTextCell SpawnGainText(int gain, Vector2 from)
        {
            TopcoverForm top = TopcoverForm.Instance;
            GainTextCell cell = top.GainTextPool.Spawn<GainTextCell>(0, top.Rect);
            cell.SetValue(gain, from);
            cell.gameObject.SetActive(false); // 等档位框到位再显示
            return cell;
        }

        // ---------------- 工具 ----------------

        /// 把某个 UI 节点的本地坐标换算到 TopcoverForm（飞行特效的父节点）的本地坐标
        private static Vector2 ToTopcoverLocal(RectTransform target, Vector3 localPoint)
        {
            RectTransform root = TopcoverForm.Instance.Rect;
            Vector3 world = target.TransformPoint(localPoint);
            Vector3 local = root.InverseTransformPoint(world);
            return new Vector2(local.x, local.y);
        }
    }
}