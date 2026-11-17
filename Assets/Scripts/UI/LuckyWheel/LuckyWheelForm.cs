using System.Collections.Generic;
using Custom.Activity;
using DG.Tweening;
using Framework;
using Spine.Unity;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CasualGame
{
    /// <summary>
    /// 幸运转盘界面。
    /// 盘面用同一个 Spine 骨架的四层：BG（底）→ Wheel（转）→ Nails（外圈）→ Pointer（指针），
    /// 每层播各自的 *_Idle_Special 动画，那个动画会把不属于自己的插槽隐藏掉。
    /// 奖励位来自 tbluckywheel.json（DRLuckyWheel），按 id 顺序顺时针排布。
    /// </summary>
    public class LuckyWheelForm : ScaleDialog
    {
        [Header("盘面")]
        [SerializeField] private RectTransform spinRoot;
        [SerializeField] private RectTransform iconRoot;
        [SerializeField] private SkeletonGraphic bgSpine;
        [SerializeField] private SkeletonGraphic wheelSpine;
        [SerializeField] private SkeletonGraphic nailSpine;
        [SerializeField] private SkeletonGraphic pointerSpine;

        [Header("按钮与文本")]
        [SerializeField] private Button spinBtn;
        [SerializeField] private Button closeBtn;
        [SerializeField] private TextMeshProUGUI spinBtnTxt;
        [SerializeField] private TextMeshProUGUI tipTxt;
        [SerializeField] private TextMeshProUGUI resultTxt;

        [Header("参数")]
        [SerializeField] private float iconRadius = 212f;
        [SerializeField] private float spinTurns = 5f;
        [SerializeField] private float spinDuration = 4f;

        /// <summary>盘面美术的扇区起点偏移，用来让图标对准画好的色块。</summary>
        [SerializeField] private float sectorAngleOffset;

        private readonly List<DRLuckyWheel> _rewards = new();
        private readonly List<RectTransform> _rewardLabels = new();

        private float _currentAngle;
        private bool _spinning;

        private static LuckyWheelActivity Wheel => ActivityManager.GetActivity<LuckyWheelActivity>();

        protected override void OnOpen(object userData)
        {
            base.OnOpen(userData);

            closeBtn.onClick.AddListener(Close);
            spinBtn.onClick.AddListener(OnClickSpin);

            SkeletonHelper.SetupSkeleton(bgSpine, "BG_Idle_Special");
            SkeletonHelper.SetupSkeleton(wheelSpine, "Wheel_Idle_Special");
            SkeletonHelper.SetupSkeleton(nailSpine, "Nails_Idle_Special");
            SkeletonHelper.SetupSkeleton(pointerSpine, "Pointer_Idle_Special");

            BuildSectors();
            Refresh();
        }

        /// <summary>活动面板只允许点右上角关闭按钮，点遮罩不关闭（保持和存钱罐一致）。</summary>
        public override void OnClickMask(GameObject obj)
        {
        }

        /// <summary>奖励数字反向抵消转盘角度，保证任何时候都是正的。</summary>
        private void LateUpdate()
        {
            float angle = -spinRoot.localEulerAngles.z;
            foreach (RectTransform label in _rewardLabels)
            {
                label.localRotation = Quaternion.Euler(0f, 0f, angle);
            }
        }

        /// <summary>按配置顺序把奖励图标摆到扇区上。</summary>
        private void BuildSectors()
        {
            _rewards.Clear();
            _rewards.AddRange(GameRoot.Config.GetTable<DRLuckyWheel>().GetAllDataRows());

            _rewardLabels.Clear();

            int count = _rewards.Count;
            float step = 360f / count;

            for (int i = 0; i < count; i++)
            {
                Transform item = iconRoot.GetChild(i);
                float radians = (i * step + sectorAngleOffset) * Mathf.Deg2Rad;
                var direction = new Vector2(Mathf.Sin(radians), Mathf.Cos(radians));

                var rect = (RectTransform)item;
                rect.anchoredPosition = direction * iconRadius;

                // 数字始终朝圆心摆，否则下半圈的标签会压到轮盘边缘；70 = 图标半径 + 文字半高
                var countRect = (RectTransform)item.Find("Count");
                countRect.anchoredPosition = -direction * 70f;
                _rewardLabels.Add(countRect);

                DRLuckyWheel reward = _rewards[i];
                LoadRewardSprite(item.Find("Icon").GetComponent<Image>(), reward);
                countRect.GetComponent<TextMeshProUGUI>().text = LuckyWheelActivity.DescribeReward(reward);
            }
        }

        /// <summary>扇区取第一个奖励做图标：体力用闪电，其它（金币/道具）走 Item 图集。</summary>
        private void LoadRewardSprite(Image image, DRLuckyWheel reward)
        {
            if (!RewardUtil.TryGetFirst(reward.RewardMap, out KeyValuePair<int, int> first)) return;

            if (first.Key == (int)ItemType.Energy)
            {
                image.sprite = Resources.Load<Sprite>("Activity/lucky_energy");
                return;
            }

            AtlasLoader.LoadSprite(image, new ItemData(first.Key, first.Value).GetSpritePath());
        }

        private void OnClickSpin()
        {
            if (_spinning || Wheel == null) return;

            if (!Wheel.ConsumeSpin())
            {
                UIManager.Toast("No spins left today");
                Refresh();
                return;
            }

            _spinning = true;
            resultTxt.gameObject.SetActive(false);
            SetSpinInteractable(false);

            DRLuckyWheel reward = Wheel.Roll();
            int index = Mathf.Max(0, _rewards.IndexOf(reward));
            float target = TargetAngle(index);

            spinRoot.DOKill();
            spinRoot
                .DORotate(new Vector3(0f, 0f, target), spinDuration, RotateMode.FastBeyond360)
                .SetEase(Ease.OutQuart)
                .OnComplete(() => OnSpinComplete(reward));

            _currentAngle = target;
        }

        /// <summary>把第 index 个扇区转到指针位置，并多转几圈。</summary>
        private float TargetAngle(int index)
        {
            float step = 360f / _rewards.Count;
            float sectorAngle = index * step + sectorAngleOffset;
            float baseAngle = _currentAngle + spinTurns * 360f;

            return baseAngle + Mathf.Repeat(sectorAngle - baseAngle, 360f);
        }

        private void OnSpinComplete(DRLuckyWheel reward)
        {
            Wheel.GrantReward(reward);

            foreach (var item in reward.RewardMap)
            {
                if (item.Key == (int)ItemType.Energy) continue;

                EffectManager.PlayFlyEffect(
                    new ItemData(item.Key, item.Value),
                    spinRoot.position,
                    EffectManager.GetFlyEndPosition(item.Key));
            }

            resultTxt.text = $"+{LuckyWheelActivity.DescribeReward(reward)}";
            resultTxt.gameObject.SetActive(true);

            _spinning = false;
            Refresh();
        }

        private void Refresh()
        {
            if (Wheel == null) return;

            int remain = Wheel.RemainSpins;
            tipTxt.text = $"Today {remain}/{Wheel.MaxSpins}";

            SetSpinInteractable(remain > 0 && !_spinning);
            spinBtnTxt.text = remain > 0 ? "SPIN" : "NO SPINS";
        }

        private void SetSpinInteractable(bool interactable)
        {
            spinBtn.interactable = interactable;
            spinBtn.image.color = interactable ? Color.white : new Color(0.72f, 0.72f, 0.72f, 1f);
        }

        protected override void OnClose(bool isShutdown, object userData)
        {
            spinRoot.DOKill();
            base.OnClose(isShutdown, userData);
        }
    }
}
