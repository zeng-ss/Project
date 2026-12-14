using System.Collections.Generic;
using TMPro;
using UnityEngine;

namespace CasualGame.CoffeeAway
{
    /// <summary>
    /// 隧道容器（关卡 "HolderType": 1）：
    /// 1. 从始至终只有最前排那两个位置显示杯子，后面的杯子一律不可见；
    /// 2. 点一下只放最前排这一排（两个）出去，前排空出来后后面几排整体往前补位
    ///    （杯子直接出现在前排位置，再从 0 放大）；
    /// 3. 只出不进；
    /// 4. 洞口外的地台是咖啡托盘（TrayLine，每段两个杯孔），按露出洞口的排数决定显示几段；
    /// 5. CountText 显示"还剩几行"。
    /// </summary>
    public class Tunnel : Holder
    {
        [SerializeField] private TextMeshPro countTxt;

        [Tooltip("洞口在本地 z 轴上的位置：比它更靠前的排才会露出来（需要托盘）")]
        [SerializeField] private float mouthLocalZ = 2.9f;

        private Transform _trayLine;

        protected override bool CanAcceptColorRule(ColorType colorType, int skinType = 0) => false;

        public override void Init(LevelBuilder.HolderInfo info, List<ISpecialMachine> specials = null)
        {
            base.Init(info, specials);

            if (countTxt == null)
            {
                Transform text = transform.Find("CountText");
                if (text != null) countTxt = text.GetComponent<TextMeshPro>();
            }

            // TMP 可读面是 -Z：复制相机旋转做 billboard，文字正面朝向相机
            if (countTxt != null && Camera.main != null)
            {
                countTxt.transform.rotation = Camera.main.transform.rotation;
            }

            SetupTrayLine();
            RefreshCountText();
        }

        /// <summary>洞口外的地台换成咖啡托盘：露出几排就开几段，并对到最前排。</summary>
        private void SetupTrayLine()
        {
            _trayLine ??= transform.Find("TrayLine");
            if (_trayLine == null || Grid == null || Grid.Height <= 0) return;

            int visibleRows = 0;
            for (int row = Grid.Height - 1; row >= 0; row--)
            {
                Vector3 cell = GetCellWorldPos(0, row);
                if (transform.InverseTransformPoint(cell).z <= mouthLocalZ) break;
                visibleRows++;
            }

            int count = Mathf.Clamp(visibleRows, 1, _trayLine.childCount);
            for (int i = 0; i < _trayLine.childCount; i++)
            {
                _trayLine.GetChild(i).gameObject.SetActive(i < count);
            }

            Vector3 frontCell = GetCellWorldPos(0, Grid.Height - 1);
            Vector3 local = transform.InverseTransformPoint(
                new Vector3(_trayLine.position.x, _trayLine.position.y, frontCell.z));
            _trayLine.localPosition = new Vector3(0f, _trayLine.localPosition.y, local.z);
        }

        /// <summary>剩余行数：有几排还有杯子。</summary>
        private void RefreshCountText()
        {
            if (countTxt == null || Grid == null) return;

            int rows = 0;
            for (int r = 0; r < Grid.Height; r++)
            {
                if (!IsRowEmpty(r)) rows++;
            }

            countTxt.text = rows.ToString();
            countTxt.gameObject.SetActive(rows > 0);
        }

        #region 只显示最前排

        /// <summary>最前面一排（还留着杯子的最大行号），全空返回 -1。</summary>
        private int FrontRow
        {
            get
            {
                if (Grid == null) return -1;
                for (int r = Grid.Height - 1; r >= 0; r--)
                {
                    for (int c = 0; c < Grid.Width; c++)
                    {
                        if (Grid.GetVehicleAt(c, r) != null) return r;
                    }
                }

                return -1;
            }
        }

        public override void PlaceVehicle(Vehicle v, int col, int row, bool isInit = false)
        {
            base.PlaceVehicle(v, col, row, isInit);
            v.SetVisible(row == FrontRow);
        }

        /// <summary>前排走了之后：后排整排往前补位，新杯子出现在前排位置再从 0 放大。</summary>
        public override void RefreshHiddenVehicleDisplay()
        {
            if (Grid == null) return;

            if (IsRowEmpty(Grid.Height - 1))
            {
                Grid.MoveRowsForward();
                _shiftEndTime = Time.time + ShiftDuration;
            }

            int front = FrontRow;
            for (int r = 0; r < Grid.Height; r++)
            {
                for (int c = 0; c < Grid.Width; c++)
                {
                    Vehicle v = Grid.GetVehicleAt(c, r);
                    if (v != null) v.SetVisible(r == front);
                }
            }

            Grid.SetFrontOutLine();
            RefreshCountText();
        }

        private bool IsRowEmpty(int row)
        {
            if (Grid == null) return true;
            for (int c = 0; c < Grid.Width; c++)
            {
                if (Grid.GetVehicleAt(c, row) != null) return false;
            }

            return true;
        }

        /// <summary>补位动画期间禁止再点，避免把还在弹的杯子放出去。用时间戳判定，回调丢了也不会卡死。</summary>
        private bool IsShifting => Time.time < _shiftEndTime;

        private const float ShiftDuration = 0.28f;

        private float _shiftEndTime = -1f;

        /// <summary>道具消除/回退也可能改变前排，统一在移除时刷新一次。</summary>
        public override void RemoveVehicleFromGrid(Vehicle v)
        {
            base.RemoveVehicleFromGrid(v);
            RefreshHiddenVehicleDisplay();
        }

        #endregion

        #region 一次只放一排

        /// <summary>门前有杯子就能点（不看后排同色连着几排）。</summary>
        public override int GetFrontSameColorVehicleCount()
        {
            if (IsShifting || !CanTap()) return 0;
            return FrontRow >= 0 ? 1 : 0;
        }

        /// <summary>只放最前排这一排出去：同色连排时也只取第一排。</summary>
        public override List<(Vehicle vehicle, int col, int row)> PeekExitVehicleCells()
        {
            if (IsShifting) return new List<(Vehicle, int, int)>();

            List<(Vehicle vehicle, int col, int row)> cells = base.PeekExitVehicleCells();
            int front = FrontRow;
            cells.RemoveAll(cell => cell.row != front);
            return cells;
        }

        #endregion
    }
}
