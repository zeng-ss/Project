using UnityEngine;

namespace CasualGame.CoffeeAway
{
    /// <summary>
    /// 冰冻杯（关卡 gameUnits[].States type = 7）：
    /// 1. 由普通杯子 + AddComponent&lt;IceCoffee&gt;() 得到，杯子本身仍是 VehiclePool 里的池对象；
    /// 2. 冰不是挂在杯子上的，而是"一排一块"：由 IceCoffee 从 HolderPool 取 PF_IceBlock，
    ///    盖住这只杯子所在的一整排，只显示一个剩余次数；
    /// 3. 每完成一个容器所有冰冻杯 -1，减到 0 冰块碎掉、杯子变回普通杯；
    /// 4. 冰冻期间，如果它在容器里处于队伍最前面，它和它后面的杯子都不能被点出去、也不能被进入。
    /// </summary>
    public class IceCoffee : Vehicle
    {
        // 冰块尺寸（按一排两个杯位算）
        private const float IceHeight = 3.4f;
        private const float IceDepth = 2.9f;
        private const float IceWidthPadding = 2.9f;

        private int _freezeCount;
        private Holder _holder;
        private int _row = -1;

        public override bool IsFrozen => _freezeCount > 0;

        public override void Init(LevelBuilder.CarInfo carInfo)
        {
            base.Init(carInfo);
            _freezeCount = Mathf.Max(1, carInfo.UnitData?.GetFreezeCount() ?? 1);
        }

        #region 摆放 / 回收

        public override void OnPlacedInHolder(Holder holder, int col, int row)
        {
            base.OnPlacedInHolder(holder, col, row);
            _holder = holder;
            _row = row;
            RefreshRowView(false);
        }

        public override void DeSpawn()
        {
            ReleaseRowViewIfEmpty();
            _holder = null;
            _row = -1;
            base.DeSpawn();
        }

        /// <summary>本排已经全部化完就把冰块还池（还池前由 SpawnFactory 调用）。</summary>
        public void ReleaseRowViewIfEmpty()
        {
            if (_holder == null || _row < 0) return;
            if (RowHasFrozen(_holder, _row)) return;

            ReleaseRowView(_holder, _row);
        }

        #endregion

        #region 计数

        public override void OnContainerCompleted()
        {
            if (_freezeCount <= 0) return;

            _freezeCount--;
            RefreshRowView(true);
        }

        /// <summary>本排还冰着的最小次数（0 表示全都化完了）。</summary>
        private int RowFreezeCount(Holder holder, int row)
        {
            int min = int.MaxValue;
            for (int c = 0; c < holder.Info.Width; c++)
            {
                if (holder.GetVehicleAt(c, row) is IceCoffee ice && ice.IsFrozen)
                    min = Mathf.Min(min, ice._freezeCount);
            }

            return min == int.MaxValue ? 0 : min;
        }

        private static bool RowHasFrozen(Holder holder, int row)
        {
            for (int c = 0; c < holder.Info.Width; c++)
            {
                if (holder.GetVehicleAt(c, row) is IceCoffee ice && ice.IsFrozen) return true;
            }

            return false;
        }

        #endregion

        #region 冰块预制体的取用 / 归还（HolderPool）

        private const string RowNodeFormat = "IceRow_{0}";

        private static IceBlockRowView FindRowView(Holder holder, int row)
        {
            Transform node = holder.transform.Find(string.Format(RowNodeFormat, row));
            return node != null ? node.GetComponent<IceBlockRowView>() : null;
        }

        private static IceBlockRowView SpawnRowView(Holder holder, int row)
        {
            var view = SpawnFactory.HolderPool.Spawn<IceBlockRowView>(SpawnFactory.ICE_BLOCK_IDX,
                holder.transform);
            if (view == null)
            {
                Log.Error("[IceCoffee] 从 HolderPool 取 PF_IceBlock 失败，检查池索引。");
                return null;
            }

            view.name = string.Format(RowNodeFormat, row);
            return view;
        }

        private static void ReleaseRowView(Holder holder, int row)
        {
            IceBlockRowView view = FindRowView(holder, row);
            if (view == null) return;

            view.name = "IceBlock";
            SpawnFactory.HolderPool.DeSpawn(view);
        }

        // 融化：等动画播完再还池（不用 Destroy）
        private static void MeltRowView(Holder holder, int row, IceBlockRowView view)
        {
            if (view == null || view.IsMelting) return;

            view.PlayMelt(() =>
            {
                if (view == null) return;
                view.name = "IceBlock";
                SpawnFactory.HolderPool.DeSpawn(view);
            });
        }

        #endregion

        #region 一排一块冰

        /// <summary>刷新本排的冰块：没人冰着就回收，有就贴合、更新数字。</summary>
        private void RefreshRowView(bool animate)
        {
            if (_holder == null || _row < 0) return;

            IceBlockRowView view = FindRowView(_holder, _row);

            if (!RowHasFrozen(_holder, _row))
            {
                if (view == null) return;

                if (animate) MeltRowView(_holder, _row, view);
                else ReleaseRowView(_holder, _row);
                return;
            }

            view ??= SpawnRowView(_holder, _row);
            if (view == null) return;

            GetRowFit(_holder, _row, out Vector3 center, out Vector3 size);
            view.Fit(center, size, RowFreezeCount(_holder, _row));
        }

        // 一排的冰块要盖住这一排所有杯位：取这一排首尾格子的中点与跨度
        private static void GetRowFit(Holder holder, int row, out Vector3 center, out Vector3 size)
        {
            Vector3 first = holder.transform.InverseTransformPoint(holder.GetCellWorldPos(0, row));
            Vector3 last = holder.transform.InverseTransformPoint(
                holder.GetCellWorldPos(holder.Info.Width - 1, row));

            float span = Mathf.Abs(last.x - first.x);
            size = new Vector3(span + IceWidthPadding, IceHeight, IceDepth);
            center = new Vector3((first.x + last.x) * 0.5f, first.y + IceHeight * 0.5f - 0.15f,
                (first.z + last.z) * 0.5f);
        }

        #endregion
    }
}
