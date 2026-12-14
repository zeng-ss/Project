namespace CasualGame.CoffeeAway
{
    /// <summary>
    /// 星星杯（关卡 gameUnits[i].ID.SkinType = 1）：
    /// 专用模型（SpawnFactory.STAR_CUP_IDX），一套材质靠 StarCupTint 按颜色换色；
    /// 玩法没有 states，准入规则由 ExpandableHolder（2×6 长托盘）负责。
    /// </summary>
    [VehicleTrait(VehicleType.Star, PrefabIndex = SpawnFactory.STAR_CUP_IDX)]
    public class StarTrait : VehicleTrait
    {
        public override bool BlocksExit => false;

        public override void Init(Vehicle owner, GameUnitStateData config)
        {
            base.Init(owner, config);

            // 上色：同一份星星杯模型，按 ColorType 换色
            var tint = owner.GetComponentInChildren<StarCupTint>(true);
            if (tint != null) tint.Apply((int)owner.ColorType);
        }

        public override void TransferTo(Vehicle other)
        {
            base.TransferTo(other);
            
        }
    }
}