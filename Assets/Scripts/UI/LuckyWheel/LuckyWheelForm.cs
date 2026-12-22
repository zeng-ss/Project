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
    public class LuckyWheelForm : ActivityUIFormBase<LuckyWheelActivity>
    {
        [Header("盘面")] [SerializeField] private RectTransform spinRoot;
        [SerializeField] private RectTransform iconRoot;
        [SerializeField] private SkeletonGraphic bgSpine;
        [SerializeField] private SkeletonGraphic wheelSpine;
        [SerializeField] private SkeletonGraphic nailSpine;
        [SerializeField] private SkeletonGraphic pointerSpine;
        [SerializeField] private AttachParentPrefabPool sectorPool;

        [Header("按钮与文本")] [SerializeField] private Button spinBtn;
        [SerializeField] private Button closeBtn;
        [SerializeField] private TextMeshProUGUI spinBtnTxt;
        [SerializeField] private TextMeshProUGUI tipTxt;
        [SerializeField] private TextMeshProUGUI resultTxt;

        [Header("参数")] [SerializeField] private float iconRadius = 212f;
        [SerializeField] private float spinTurns = 5f;
        [SerializeField] private float spinDuration = 4f;

        /// <summary>盘面美术的扇区起点偏移，用来让图标对准画好的色块。</summary>
        [SerializeField] private float sectorAngleOffset;

        private readonly List<DRLuckyWheel> _rewards = new();
        private readonly List<LuckyWheelSector> _sectors = new();
        private readonly List<RectTransform> _rewardLabels = new();

        private float _currentAngle;
        private bool _spinning;


        protected override void OnOpen(object userData)
        {
            base.OnOpen(userData);

            BindBtn(closeBtn);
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

        /// 按配置顺序把奖励图标摆到扇区上
        private void BuildSectors()
        {
            _rewards.Clear();
            _rewards.AddRange(GameRoot.Config.GetTable<DRLuckyWheel>().GetAllDataRows());

            int count = _rewards.Count;
            EnsureSectors(count);

            _rewardLabels.Clear();

            float step = 360f / count;
            for (int i = 0; i < count; i++)
            {
                float radians = (i * step + sectorAngleOffset) * Mathf.Deg2Rad;
                var direction = new Vector2(Mathf.Sin(radians), Mathf.Cos(radians));

                LuckyWheelSector sector = _sectors[i];
                sector.Setup(_rewards[i], direction, iconRadius, AtlasLoader);
                _rewardLabels.Add(sector.CountRect);
            }
        }

        /// <summary>扇区数量不够才向池子要，多的直接藏起来；重复打开面板不会重建。</summary>
        private void EnsureSectors(int count)
        {
            while (_sectors.Count < count)
            {
                LuckyWheelSector sector = sectorPool.Spawn<LuckyWheelSector>(0, iconRoot);
                if (sector == null)
                {
                    Debug.LogError("[LuckyWheelForm] 扇区生成失败，检查 Pool 的预制体列表");
                    return;
                }

                // 池子不负责激活（模板本身是关的），这里显式打开
                sector.gameObject.SetActive(true);
                _sectors.Add(sector);
            }

            for (int i = 0; i < _sectors.Count; i++) _sectors[i].gameObject.SetActive(i < count);
        }

        private void OnClickSpin()
        {
            if (_spinning || Activity == null) return;

            PlaySoundManager.Instance.PlaySound(Constant.Audio.ClickButton);
            if (!Activity.ConsumeSpin())
            {
                Refresh();
                return;
            }

            _spinning = true;
            resultTxt.gameObject.SetActive(false);
            // 转盘转动中按钮和"明天再来"提示都先藏起来，转完 Refresh 再决定显示哪个
            spinBtn.gameObject.SetActive(false);
            tipTxt.gameObject.SetActive(false);

            DRLuckyWheel reward = Activity.Roll();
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
            Activity.GrantReward(reward);

            foreach (var item in reward.RewardMap)
            {
                if (item.Key == (int)ItemType.Energy) continue;

                int itemId = item.Key;
                EffectManager.PlayFlyEffect(new ItemData(itemId, item.Value), spinRoot.position,
                    EffectManager.GetFlyEndPosition(itemId), () => ProxyManager.UserProxy.NotifyCurrency(itemId));
            }

            // 宝箱扇区是一堆奖励，逐个念数字太乱
            resultTxt.text = reward.RewardMap.Count > 1
                ? $"Chest! {reward.RewardMap.Count} rewards"
                : $"+{LuckyWheelActivity.DescribeReward(reward)}";
            resultTxt.gameObject.SetActive(true);

            _spinning = false;
            Refresh();
        }

        private void Refresh()
        {
            if (Activity == null) return;

            var hasSpinToday = Activity.Data.HasSpinToday;
            bool canSpin = !hasSpinToday && !_spinning;
            spinBtn.gameObject.SetActive(canSpin);
            tipTxt.gameObject.SetActive(!canSpin && !_spinning);
        }

        public override void Close()
        {
            if (_spinning) return;
            base.Close();
        }

        protected override void OnClose(bool isShutdown, object userData)
        {
            spinRoot.DOKill();
            base.OnClose(isShutdown, userData);
        }
    }
}