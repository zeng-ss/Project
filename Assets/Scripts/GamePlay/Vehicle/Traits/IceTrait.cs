using UnityEngine;

namespace CasualGame.CoffeeAway
{
    /// <summary>
    /// 冰冻玩法（关卡 states type = 7）：
    /// </summary>
    [VehicleTrait(VehicleType.Ice)]
    public class IceTrait : VehicleTrait
    {
        // 单个杯子的冰块尺寸
        private const float IceWidth = 2.7f;
        private const float IceHeight = 3.4f;
        private const float IceDepth = 2.7f;
        private const float IceCenterY = 1.55f;

        private IceBlockView _view;

        private bool IsFrozen => FrozenCount > 0;

        private int FrozenCount { get; set; }

        public override bool BlocksExit => IsFrozen;

        public override bool BlocksEnter => IsFrozen;

        // 同容器同一排的另一只杯子
        private IceTrait NeighborIce
        {
            get
            {
                Vehicle neighbor = Core?.HolderMgr?.GetRowNeighbor(Owner);
                return neighbor?.GetTrait<IceTrait>();
            }
        }

        public override void Init(Vehicle owner, GameUnitStateData config)
        {
            base.Init(owner, config);
            FrozenCount = Mathf.Max(1, config?.Durability ?? 1);
        }

        public override void OnPlaced()
        {
            if (FrozenCount <= 0) return;

            if (_view == null) AttachView();
            RefreshNumberPlacement();
            NeighborIce?.RefreshNumberPlacement();
        }

        public override void OnContainerCompleted()
        {
            if (FrozenCount <= 0) return;

            PlaySoundManager.Instance.PlaySound(Constant.Audio.IceBlock);
            FrozenCount--;
            if (FrozenCount > 0)
            {
                _view?.SetCount(FrozenCount);
                return;
            }

            Melt();
        }

        public override void OnDespawn() => DetachView();

        /// 同排两只都冰冻时把数字挪到两者中间，像合并成一个。
        public void RefreshNumberPlacement()
        {
            if (_view == null) return;

            IceTrait neighbor = NeighborIce;
            if (neighbor is { IsFrozen: true } && neighbor._view != null)
            {
                Vector3 half = (neighbor.Owner.transform.position - Owner.transform.position) * 0.5f;
                _view.SetNumberOffset(Owner.transform.InverseTransformVector(half));
            }
            else
            {
                _view.SetNumberOffset(null);
            }
        }

        private void AttachView()
        {
            _view = SpawnFactory.HolderPool.Spawn<IceBlockView>(SpawnFactory.ICE_BLOCK_IDX, Owner.transform);
            if (_view == null)
            {
                Log.Error("[IceTrait] 从 HolderPool 取 PF_IceBlock 失败，检查池索引 13。");
                return;
            }

            _view.name = "IceBlock";
            _view.Fit(new Vector3(0f, IceCenterY, 0f), new Vector3(IceWidth, IceHeight, IceDepth), FrozenCount);
        }

        private void Melt()
        {
            IceBlockView view = _view;
            _view = null;
            view?.PlayMelt();
        }

        private void DetachView()
        {
            if (_view == null) return;

            IceBlockView view = _view;
            _view = null;
            SpawnFactory.HolderPool.DeSpawn(view);
        }
    }
}