using System.Collections.Generic;

namespace CasualGame.CoffeeAway
{
    /// <summary>
    /// 问号杯（关卡 states type = 1）：用专用问号模型遮盖真实颜色（池 index 0），
    /// 到容器前排时揭开——换成对应颜色的杯子，并把身上其它玩法（钥匙等）交接过去。
    /// </summary>
    [VehicleTrait(VehicleType.Hidden, PrefabIndex = 0)]
    public class HiddenTrait : VehicleTrait
    {
        private bool _revealed;

        public override bool BlocksTap => !_revealed;

        public override void OnReveal()
        {
            if (_revealed) return;

            _revealed = true;
            if (!ReplaceWithColorCup()) _revealed = false;
        }

        public override void OnDespawn() => _revealed = false;

        private bool ReplaceWithColorCup()
        {
            CoffeeAwayCore core = Core;
            Holder holder = core?.HolderMgr?.FindHolderOf(Owner);
            if (holder == null) return false;

            Vehicle colorCup =
                SpawnFactory.SpawnColorVehicleReplacement(Owner, Owner.ColorType, Owner.transform.parent);
            if (colorCup == null) return false;

            PlaySoundManager.Instance.PlaySound(Constant.Audio.HiddenDisappear);

            holder.PlaceVehicle(colorCup, Owner.HolderColIndex, Owner.HolderRowIndex);

            // 除自己以外（钥匙等）交接给新杯子
            Owner.TransferTraitsTo(colorCup, this);

            List<Vehicle> vehicles = core.Vehicles;
            int index = vehicles.IndexOf(Owner);
            if (index >= 0) vehicles[index] = colorCup;

            colorCup.ShowUnlock();
            SpawnFactory.VehiclePool.DeSpawn(Owner);
            return true;
        }
    }
}