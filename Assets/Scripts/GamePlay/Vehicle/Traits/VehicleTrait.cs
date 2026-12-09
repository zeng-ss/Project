using System;

namespace CasualGame.CoffeeAway
{
    /// 标记一个 VehicleTrait 对应哪种 state.type，注册表据此自动装配
    [AttributeUsage(AttributeTargets.Class, Inherited = false)]
    public sealed class VehicleTraitAttribute : Attribute
    {
        public int StateType { get; }

        /// 需要用专用模型时给的池索引（-1 = 同色杯）；问号杯 = 0
        public int PrefabIndex { get; set; } = -1;

        public VehicleTraitAttribute(VehicleType stateType) => StateType = (int)stateType;
    }

    /// <summary>
    /// 杯子玩法契约：Trait 只管"这个杯子的这个玩法"，移动 / 状态机 / 对象池由 Vehicle 负责。
    /// </summary>
    public abstract class VehicleTrait
    {
        protected Vehicle Owner { get; private set; }

        protected GameUnitStateData Config { get; private set; }

        protected static CoffeeAwayCore Core => CoffeeAwayGame.Instance?.Core;

        public virtual void Init(Vehicle owner, GameUnitStateData config)
        {
            Owner = owner;
            Config = config;
        }

        public virtual bool BlocksExit => false;

        public virtual bool BlocksEnter => false;

        /// 这一格点不出去（问号杯之类，只挡自己所在位置和同排右侧）
        public virtual bool BlocksTap => false;

        /// 被放进容器格子后回调
        public virtual void OnPlaced()
        {
        }

        /// 杯子到了容器前排、要被揭开时回调（问号杯在这里换模型）
        public virtual void OnReveal()
        {
        }

        public virtual void OnContainerCompleted()
        {
        }

        public virtual void OnDespawn()
        {
        }

        /// 问号杯揭开换新杯子时，把玩法状态交接过去
        public virtual void TransferTo(Vehicle other)
        {
        }
    }
}