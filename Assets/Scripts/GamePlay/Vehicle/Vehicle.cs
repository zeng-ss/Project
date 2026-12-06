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
        private VehicleType _vehicleType;

        #region public

        // ---- 数据 ----
        public VehicleType VehicleType => _vehicleType;
        public ColorType ColorType { get; private set; }
        public int HolderRowIndex { get; set; }
        public int HolderColIndex { get; set; }
        public VehicleState State => CurrentState;

        // ---- 移动数据 ----
        public float RoadDistance => _roadDistance;
        public float PrevRoadDistance => _prevRoadDistance;
        public float? OccupyDistance => _occupyDistance;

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

        /// 杯子上是否带钥匙
        public bool CarriesKey { get; private set; }

        /// 钥匙颜色
        public ColorType KeyColor { get; private set; }

        /// <summary>是否被冰冻：冰冻杯覆盖，冰冻期间不能点出、不能被进入。</summary>
        public virtual bool IsFrozen => false;

        /// <summary>是否来自 VehiclePool：运行时搭建的玩法车（冰冻杯）不是池对象，回收时直接销毁。</summary>
        public virtual bool IsPooled => true;

        #endregion

        public virtual void Init(LevelBuilder.CarInfo carInfo)
        {
            ColorType = (ColorType)(carInfo.UnitData?.Id?.Color ?? 0);
            CarriesKey = false;
            KeyColor = ColorType.None;
            if (carInfo.UnitData != null && carInfo.UnitData.TryGetKey(out ColorType keyColor))
            {
                CarriesKey = true;
                KeyColor = keyColor;
            }

            InitInternal(carInfo.UnitData?.GetVehicleType() ?? VehicleType.Normal);
        }

        // 问号杯揭开时以真实颜色预制体重新初始化
        public void InitAsReplacement(ColorType color)
        {
            ColorType = color;
            InitInternal(VehicleType.Normal);
        }

        private void InitInternal(VehicleType vehicleType)
        {
            _vehicleType = vehicleType;
            ChangeState(VehicleState.InHolder);
            m_HideUnlock?.gameObject.SetActive(false);
            if (CarriesKey) AttachKeyIcon();
        }

        /// <summary>任意容器完成一次（填满同色）时广播，特殊玩法车自行响应。</summary>
        public virtual void OnContainerCompleted()
        {
        }

        /// <summary>被放进容器格子后回调（Level 构建 / 问号杯替换 / 从道路进入都会走这里）。</summary>
        public virtual void OnPlacedInHolder(Holder holder, int col, int row)
        {
        }

        // 换类型入口
        public virtual void SetVehicleType(VehicleType type)
        {
            _vehicleType = type;
        }

        public override void DeSpawn()
        {
            _vehicleType = VehicleType.Normal;
            ResetView();
            Reset();
            RefreshRenderLayer();
        }
    }
}