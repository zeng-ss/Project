using UnityEngine;

namespace CasualGame.CoffeeAway
{
    /// <summary>
    /// 钥匙玩法（关卡 states type = 5）：杯子头顶挂一把钥匙，出场时飞向同色的锁。
    /// </summary>
    [VehicleTrait(VehicleType.Key)]
    public class KeyTrait : VehicleTrait
    {
        public ColorType KeyColor { get; private set; } = ColorType.None;

        private PadlockKeyView _view;

        public bool HasIcon => _view != null;

        public override void Init(Vehicle owner, GameUnitStateData config)
        {
            base.Init(owner, config);
            KeyColor = (ColorType)(config?.ColorType ?? (int)ColorType.None);
            AttachIcon();
        }

        private void AttachIcon()
        {
            ClearIcon();

            _view = SpawnFactory.HolderPool.Spawn<PadlockKeyView>(SpawnFactory.PADLOCK_KEY_IDX, Owner.transform);
            _view?.Setup(SpawnFactory.GetColor(KeyColor));
        }

        private void ClearIcon()
        {
            if (_view == null) return;

            PadlockKeyView view = _view;
            _view = null;
            SpawnFactory.HolderPool.DeSpawn(view);
        }

        /// <summary>杯子离场：钥匙脱离杯子飞向锁，到达后回调（只回池一次）。</summary>
        public void Release(Vector3 targetPosition, System.Action onArrive)
        {
            if (_view == null) return;

            PadlockKeyView view = _view;
            _view = null;
            view.FlyTo(targetPosition, () =>
            {
                onArrive?.Invoke();
                if (view != null) SpawnFactory.HolderPool.DeSpawn(view);
            });
        }

        public override void TransferTo(Vehicle other)
        {
            base.TransferTo(other);
            var clone = new KeyTrait();
            clone.Init(other, new GameUnitStateData
            {
                Type = (int)VehicleType.Key,
                ColorType = (int)KeyColor,
            });
            other.AddTrait(clone);

            ClearIcon();
        }

        public override void OnDespawn() => ClearIcon();
    }
}