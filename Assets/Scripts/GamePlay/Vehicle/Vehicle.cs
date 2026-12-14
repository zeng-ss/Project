using System;
using System.Collections.Generic;

namespace CasualGame.CoffeeAway
{
    public enum VehicleState
    {
        InHolder,
        WaitingExit,
        Exiting,
        OnRoad,
        Entering,
    }

    /// <summary>
    /// 车辆门面：负责数据、生命周期与状态管理
    /// </summary>
    public partial class Vehicle : AttachPoolPrefabBase
    {
        #region public

        // ---- 数据 ----
        public ColorType ColorType { get; private set; }

        /// <summary>皮肤玩法（关卡 ID.SkinType）：0 = 普通杯，1 = 星星杯。</summary>
        public int SkinType { get; private set; }
        public int HolderRowIndex { get; set; }
        public int HolderColIndex { get; set; }
        public VehicleState State => CurrentState;

        // ---- 移动数据 ----
        public float RoadDistance { get; private set; }

        public float PrevRoadDistance { get; private set; }

        public float? OccupyDistance { get; private set; }

        public Holder ExitedFromHolder { get; set; }

        // 与 ExitedFromHolder 的区别：后者在车跨过任意容器入口即失效 此标记保留到真正进容器
        public Holder OriginHolder { get; set; }

        public int OriginEmptyAtPop { get; set; } = -1; // 弹出瞬间来源容器的空位数
        public int OriginPopCount { get; set; } // 弹出瞬间本次弹出组大小

        public bool IsOriginReentryNoOp(Holder holder)
        {
            // 回到来源容器：若容器当前唯一的变化就是本组车被移走 空位 = 弹出时空位 + 组大小
            // 则重进等于回到原状，是无意义循环，返回 true 拒收
            if (OriginHolder is null || holder != OriginHolder || OriginEmptyAtPop < 0) return false;
            return holder.EmptySlotCount() == OriginEmptyAtPop + OriginPopCount;
        }

        public bool IsBlocked { get; set; }

        // ---- 玩法：Trait 组合，一个玩法一个类，按关卡 states 装配 ----

        private List<VehicleTrait> _traits;

        public bool BlocksExit => AnyTrait(t => t.BlocksExit);

        public bool BlocksEnter => AnyTrait(t => t.BlocksEnter);

        /// 这一格点不出去（问号杯等）
        public bool BlocksTap => AnyTrait(t => t.BlocksTap);

        public void AddTrait(VehicleTrait trait)
        {
            if (trait == null) return;
            (_traits ??= new List<VehicleTrait>()).Add(trait);
        }

        public T GetTrait<T>() where T : VehicleTrait
        {
            if (_traits == null) return null;

            foreach (var trait in _traits)
            {
                if (trait is T match) return match;
            }

            return null;
        }

        private bool AnyTrait(Func<VehicleTrait, bool> predicate)
        {
            if (_traits == null) return false;
            foreach (VehicleTrait trait in _traits)
            {
                if (predicate(trait)) return true;
            }

            return false;
        }

        #endregion

        public void Init(LevelBuilder.CarInfo carInfo)
        {
            ColorType = (ColorType)(carInfo.UnitData?.Id?.Color ?? 0);
            SkinType = carInfo.UnitData?.Id?.SkinType ?? 0;
            InitInternal();
            VehicleTraitRegistry.AttachFromStates(this, carInfo.UnitData);
        }

        // 问号杯揭开时以真实颜色预制体重新初始化（星星杯这类皮肤要一起带过来）
        public void InitAsReplacement(ColorType color, int skinType = 0)
        {
            ColorType = color;
            SkinType = skinType;
            InitInternal();
        }

        private void InitInternal()
        {
            ChangeState(VehicleState.InHolder);
            m_HideUnlock?.gameObject.SetActive(false);
        }

        public void OnContainerCompleted()
        {
            if (_traits == null) return;
            foreach (var trait in _traits) trait.OnContainerCompleted();
        }

        public void OnPlacedInHolder()
        {
            if (_traits == null) return;
            foreach (var trait in _traits) trait.OnPlaced();
        }

        /// <summary>到了容器前排：通知所有玩法（问号杯在这里换模型）。</summary>
        public void Reveal()
        {
            if (_traits == null || _traits.Count == 0) return;

            // 揭开过程中可能整体回池（traits 被清空），先拍快照
            VehicleTrait[] snapshot = _traits.ToArray();
            foreach (VehicleTrait trait in snapshot) trait.OnReveal();
        }

        /// <summary>交接玩法（问号杯揭开时把钥匙等挂到新杯子上）。</summary>
        public void TransferTraitsTo(Vehicle other, VehicleTrait except = null)
        {
            if (other == null || _traits == null) return;

            foreach (VehicleTrait trait in _traits)
            {
                if (trait == except) continue;
                trait.TransferTo(other);
            }
        }

        public override void DeSpawn()
        {
            if (_traits != null)
            {
                foreach (var trait in _traits) trait.OnDespawn();
                _traits.Clear();
            }

            ResetView();
            Reset();
            RefreshRenderLayer();
        }
    }
}