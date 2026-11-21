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

        private const float StripShowY = -76f;

        /// 剩余时间多久刷一次
        private const float TimeRefreshInterval = 60;

        /// 创建头盔时中间那个特效的尺寸
        private const float HelmetEffectSize = 120;

        /// 头盔特效弹出后的缩放
        private const float HelmetEffectScale = 1.1f;

        /// 创建头盔时全屏黑遮罩的透明度
        private const float DimAlpha = 0.95f;

        [Header("引用")] [SerializeField] private Button button;
        [SerializeField] private Image fill;
        [SerializeField] private TMP_Text countTxt, timeTxt;
        [SerializeField] private RectTransform helmetIcon, fxRoot, strip, frame;
        [SerializeField] private CanvasGroup stripGroup;
        [SerializeField] private RectTransform[] multiplierSlots;
        [SerializeField] private RewardCell rewardCell;

        [Header("动画")] [SerializeField] private float fillDuration = 0.5f;

        [Tooltip("进度条满进度时的宽度；0 = 按 Bar 宽度自动算")] [SerializeField]
        private float fillFullWidth;

        private readonly AtlasLoader _atlasLoader = new();
        private readonly List<TMP_Text> _slotTexts = new();
        private readonly List<Color> _slotColors = new();

        private Sequence _sequence;
        private EffectPool _flying;
        private GainTextCell _gainText;
        private float _fillHeight;
        private string _timeText;
        private bool _playing;

        private static TopActivity Activity => ActivityManager.GetActivity<TopActivity>();

        private void Awake()
        {
            button.onClick.AddListener(OnClick);

            // 档位条初始收在横条下面
            strip.anchoredPosition = new Vector2(strip.anchoredPosition.x, StripHideY);
            stripGroup.alpha = 0f;

            RectTransform fillRect = fill.rectTransform;
            _fillHeight = fillRect.sizeDelta.y;

            // 满宽 = Bar 宽度减左右内边距；Inspector 里填大了也要夹回来，否则进度条会顶出横条
            var bar = fillRect.parent as RectTransform;
            float autoWidth = bar != null
                ? bar.rect.width - fillRect.anchoredPosition.x * 2f
                : fillRect.sizeDelta.x;
            fillFullWidth = fillFullWidth <= 0f ? autoWidth : Mathf.Min(fillFullWidth, autoWidth);

            foreach (RectTransform slot in multiplierSlots)
            {
                TMP_Text text = slot.GetComponentInChildren<TMP_Text>(true);
                _slotTexts.Add(text);
                _slotColors.Add(text.color);
            }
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

            if (_flying != null)
            {
                PrefabPool.Instance.DeSpawn(_flying);
                _flying = null;
            }

            ReleaseGainText();
            UiMask.Hide(0f);

            _playing = false;
            button.interactable = true;
        }

        // ---------------- 刷新 ----------------

        public void Refresh()
        {
            Activity?.RefreshTimeState();

            if (!_playing) UiMask.Hide(0f);

            RefreshContent();
            RefreshTimeText();

            // 已经满了但没有待播的加头盔（比如上次运行临满就退出），直接进领奖流程，
            // 否则 CanClaim 会一直挡着「开始游戏」按钮
            if (Activity != null && Activity.CanClaim && !TopActivity.HasPendingGain && !_playing) PlayClaimStep();
            else PlayPendingGain();
        }

        /// <summary>进度、数量、当前阶段的奖励。</summary>
        private void RefreshContent()
        {
            TopActivity activity = Activity;
            if (activity == null) return;

            // 动画进行中，进度和数字由动画自己驱动；这里再刷一次会把刚播到的值直接顶到终点
            if (_playing) return;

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

            var rewards = new List<ItemData>(config.RewardMap.Count);
            foreach (KeyValuePair<int, int> pair in config.RewardMap)
            {
                rewards.Add(new ItemData(pair.Key, pair.Value));
            }

            // coinIdx 0 = 普通尺寸；横条里的奖励格只有 100x100，不能用大金币（270x150）
            if (rewards.Count == 1) rewardCell.SetData(rewards[0], _atlasLoader);
            else rewardCell.SetMultipleData(rewards, 2).Forget();
        }

        /// <summary>活动剩余时间（结束/未开始两种文案），文案变了才写 TMP。</summary>
        private void RefreshTimeText()
        {
            TopActivity activity = Activity;
            if (activity == null) return;

            string text = activity.GetRemainTimeText();
            if (text == _timeText) return;
            _timeText = text;
            timeTxt.text = text;
        }

        private void SetProgress(float progress)
        {
            fill.rectTransform.sizeDelta = new Vector2(MaxFillWidth(fillFullWidth * Mathf.Clamp01(progress)),
                _fillHeight);
        }

        /// <summary>再夹一次：即使 Bar 尺寸变了或 fillFullWidth 配大了，也顶不出横条。</summary>
        private float MaxFillWidth(float width)
        {
            var bar = fill.rectTransform.parent as RectTransform;
            if (bar == null) return width;

            return Mathf.Min(width, Mathf.Max(0f, bar.rect.width - fill.rectTransform.anchoredPosition.x));
        }

        /// <summary>进度条按宽度补间（from/to 都按 0~1 的进度，避免依赖当前状态）。</summary>
        private Tween ProgressTween(float from, float to, float duration)
        {
            float width = fillFullWidth;
            return DOTween
                .To(v => fill.rectTransform.sizeDelta = new Vector2(MaxFillWidth(v), _fillHeight),
                    width * Mathf.Clamp01(from), width * Mathf.Clamp01(to), duration)
                .SetEase(Ease.OutCubic);
        }

        private void SetCountText(float helmet, int need)
        {
            countTxt.text = $"{Mathf.Clamp(Mathf.RoundToInt(helmet), 0, need)}/{need}";
        }

        private void OnClick() => UIMgr.Instance.OpenUIForm(UIFormType.TopActivityForm);

        /// <summary>有还没播的加头盔就播一次（通关时 AddWin 会累加）。</summary>
        public void PlayPendingGain()
        {
            if (_playing || Activity == null) return;

            int gain = TopActivity.TakePendingGain();
            if (gain <= 0) return;

            // 先占位再进异步：PlayGainAsync 开头有 await，同一帧被 Refresh 连调两次时会跑出两条动画
            _playing = true;
            PlayGainAsync(gain).Forget();
        }

        private async UniTaskVoid PlayGainAsync(int gain)
        {
            await UniTask.WaitUntil(() => !TransitionForm.IsOpening);
            button.interactable = false;

            int need = Activity.NeedHelmet;
            // 队首就是这次要播的数量，同时也是这一把的倍率（所以不会出现 +150 超过 x100）
            int multiplier = gain;

            // HelmetNum 已经包含队列里所有的加成了，这里要扣掉"这次之后还没播的"，才是这次播完的显示值
            int after = Mathf.Max(0, Activity.Helmet - TopActivity.PendingGainTotal);
            int before = Mathf.Max(0, after - gain);

            // 只有这里需要等池子生成，剩下的全部挂在 Sequence 上
            EffectPool effect;
            try
            {
                effect = await EffectManager.SpawnEffect(new ItemData((int)ItemType.Helmet), true);
            }
            catch (System.Exception e)
            {
                Debug.LogException(e);
                Finish();
                return;
            }

            if (effect == null)
            {
                Finish();
                return;
            }

            await UniTask.NextFrame();

            RectTransform flying = (RectTransform)effect.transform;
            // 屏幕正中创建，尺寸调大，配合黑色遮罩才看得清
            effect.ChangeSize(HelmetEffectSize);
            flying.anchoredPosition = Vector2.zero;
            flying.localScale = Vector3.one * 0.2f;
            _flying = effect;

            bool hasStrip = multiplier > 1;
            int slot = MultiplierIndex(multiplier);

            // 档位框那里弹出来的 +N，会跳到头盔下面的数字上；两个位置都在这里一次算好
            Vector2 gainFrom = hasStrip ? SlotShownPosition(slot) : ToTopcoverLocal(frame, Vector3.zero);
            // 往下挪一点，别盖住档位条上"x5"那个字
            gainFrom.y -= 45f;
            Vector2 gainTo = flying.anchoredPosition + effect.TxtOffset * HelmetEffectScale;
            ReleaseGainText();
            _gainText = SpawnGainText(gain, gainFrom);

            _sequence = DOTween.Sequence();
            // 0. 回到"加之前"的进度和数字
            _sequence.AppendCallback(() =>
            {
                SetProgress(need > 0 ? before / (float)need : 0f);
                SetCountText(before, need);
            });

            // 全局遮罩：盖住除横条外的所有东西，横条和头盔特效保持在它上面
            Image mask = UiMask.Show(0f, 0f);
            UiMask.KeepVisible(gameObject);
            UiMask.KeepVisible(effect.gameObject, UiMask.VisibleSortingOrder + 1);

            // 1. 全屏遮罩淡入，头盔在屏幕中间弹出来
            _sequence.Append(mask.DOFade(DimAlpha, 0.12f).SetEase(Ease.OutQuad));
            _sequence.Append(flying.DOScale(HelmetEffectScale, 0.24f).SetEase(Ease.OutBack));

            // 2. 倍率档位条滑出来，高亮当前档位（x1 没有倍率，不播这一段）
            if (hasStrip)
            {
                _sequence.Append(strip.DOAnchorPosY(StripShowY, 0.2f).SetEase(Ease.OutCubic));
                _sequence.Join(stripGroup.DOFade(1f, 0.2f));

                _sequence.Append(frame.DOAnchorPosX(multiplierSlots[slot].anchoredPosition.x, 0.5f));
                _sequence.Insert(0.4f, multiplierSlots[slot].DOPunchScale(Vector3.one * 0.15f, 0.35f, 5, 0.5f));
                _sequence.InsertCallback(0.4f, () => HighlightSlot(slot));
            }

            // 3. 档位框到位后弹一个 +N，跳到头盔下面的数字上，让玩家看到"正在加"
            _sequence.AppendCallback(() => _gainText.gameObject.SetActive(true));
            _sequence.Append(_gainText.Rect.DOScale(1f, 0.25f).SetEase(Ease.OutBack));
            _sequence.Join(_gainText.Txt.DOFade(1f, 0.2f));
            _sequence.Append(_gainText.Rect.DOJumpAnchorPos(gainTo, 45f, 1, 0.4f).SetEase(Ease.InQuad));
            _sequence.AppendCallback(ReleaseGainText);
            _sequence.Append(effect.DoPunchScaleTxt());

            // 4. 文字落进数字里之后，头盔下面的数字线性涨到这次加的数量
            int counter = 1;
            _sequence.Join(DOTween
                .To(() => counter, v =>
                {
                    counter = v;
                    effect.SetTxt(v);
                }, gain, 0.45f).SetEase(Ease.Linear));

            // 5. 档位条收回去，头盔飞进左边图标
            if (hasStrip)
            {
                _sequence.Append(strip.DOAnchorPosY(StripHideY, 0.2f).SetEase(Ease.InCubic));
                _sequence.Join(stripGroup.DOFade(0f, 0.2f));
                _sequence.AppendCallback(() =>
                {
                    HighlightSlot(-1);
                    frame.anchoredPosition = new Vector2(-44, frame.anchoredPosition.y);
                });
            }

            _sequence.Append(flying
                .DOJumpAnchorPos(ToTopcoverLocal(helmetIcon, helmetIcon.rect.center), 45f, 1, 0.3f)
                .SetEase(Ease.InCubic));

            // 6. 落地：回收头盔特效、图标弹一下，进度条按宽度推进
            _sequence.AppendCallback(() =>
            {
                // 跳跃动画播完就收遮罩，后面的进度推进不再压暗
                UiMask.Hide();

                PrefabPool.Instance.DeSpawn(effect);
                _flying = null;
                helmetIcon.DOPunchScale(Vector3.one * 0.18f, 0.25f, 6, 0.6f);
            });

            _sequence.Append(ProgressTween(need > 0 ? before / (float)need : 0f, need > 0 ? after / (float)need : 0f,
                fillDuration));

            _sequence.Join(DOTween
                .To(v => SetCountText(v, need), before, after, fillDuration)
                .SetEase(Ease.OutCubic));

            _sequence.OnComplete(PlayClaimStep);
        }

        /// <summary>进度满了就领奖并换下一阶段（可能一次填满多个小阶段）。</summary>
        private void PlayClaimStep() => PlayClaimStepAsync().Forget();

        private async UniTaskVoid PlayClaimStepAsync()
        {
            // 同上：领奖是上一条 Sequence 的 OnComplete 里触发的，跳一帧再建新序列
            await UniTask.NextFrame();
            if (this == null) return;

            PlayClaimStepInternal();
        }

        private void PlayClaimStepInternal()
        {
            TopActivity activity = Activity;
            if (activity.CanClaim)
            {
                // 领奖要弹面板/飞奖励，先把遮罩收掉
                UiMask.Hide();
            }

            if (activity.CanClaim)
            {
                List<ItemData> rewards = activity.TryClaim();
                if (rewards != null)
                {
                    PlayClaimReward(rewards);
                    PlayClaimProgress();
                    return;
                }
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

            var canvas = GetComponentInParent<Canvas>();
            if (canvas != null) TreasureClaimForm.Show(2, rewards, canvas.GetComponent<RectTransform>()).Forget();
        }

        /// <summary>领完一个阶段：清空 → 换下一阶段的奖励 → 再填上剩余头盔。</summary>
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

            step.Append(ProgressTween(0f, target, fillDuration));
            step.Join(DOTween.To(v => SetCountText(v, need), 0f, (float)helmet, fillDuration).SetEase(Ease.OutCubic));

            step.AppendCallback(() =>
            {
                if (!allDone) return;
                SetProgress(1f);
                countTxt.text = "MAX";
                rewardCell.gameObject.SetActive(false);
            });

            step.AppendInterval(0.15f);

            step.OnComplete(PlayClaimStep);
        }

        private void Finish()
        {
            UiMask.Hide();
            ReleaseGainText();

            _sequence = null;
            _playing = false;
            button.interactable = true;
            Refresh();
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

        /// <summary>从对象池拿一个 +N 文字（预制体在 TopcoverForm 的池子里）。</summary>
        private GainTextCell SpawnGainText(int gain, Vector2 from)
        {
            TopcoverForm top = TopcoverForm.Instance;
            GainTextCell cell = top.GainTextPool.Spawn<GainTextCell>(0, top.Rect);
            cell.SetValue(gain, from);
            cell.gameObject.SetActive(false);   // 等档位框到位再显示
            return cell;
        }

        /// <summary>把 +N 文字还给对象池。</summary>
        private void ReleaseGainText()
        {
            if (_gainText == null) return;

            TopcoverForm top = TopcoverForm.Instance;
            if (top != null && top.GainTextPool != null) top.GainTextPool.DeSpawn(_gainText);
            else Destroy(_gainText.gameObject);

            _gainText = null;
        }

        // ---------------- 工具 ----------------

        /// <summary>把某个 UI 节点的本地坐标换算到 TopcoverForm（飞行特效的父节点）的本地坐标。</summary>
        private static Vector2 ToTopcoverLocal(RectTransform target, Vector3 localPoint)
        {
            RectTransform root = TopcoverForm.Instance.Rect;
            Vector3 world = target.TransformPoint(localPoint);
            Vector3 local = root.InverseTransformPoint(world);
            return new Vector2(local.x, local.y);
        }

        /// <summary>高亮某一档倍率，其余压暗；传 -1 全部复原。</summary>
        private void HighlightSlot(int index)
        {
            for (int i = 0; i < _slotTexts.Count; i++)
            {
                TMP_Text text = _slotTexts[i];
                if (text == null) continue;

                Color color = _slotColors[i];
                text.color = i == index ? color : new Color(color.r, color.g, color.b, color.a * 0.35f);
            }
        }

        private static int MultiplierIndex(int multiplier) => multiplier switch
        {
            5 => 0,
            10 => 1,
            50 => 2,
            _ => 3,
        };
    }
}