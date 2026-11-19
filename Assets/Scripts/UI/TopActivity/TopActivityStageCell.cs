using System.Collections.Generic;
using CasualGame;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>头盔活动面板列表的一行数据。</summary>
public class TopActivityStageItemData : LoopListItemDataBase
{
    public DRTopActivity Row;
    public bool Done;
    public bool Current;
}

namespace CasualGame
{
    /// <summary>
    /// 头盔活动面板的一行：左边是阶段圆（上面连一条竖线），右边是奖励卡片。
    /// 已领取显示绿勾，未解锁显示锁。
    /// </summary>
    public class TopActivityStageCell : LoopListItemBase
    {
        [Header("选择")] [SerializeField] private TMP_Text stageTxt;
        [SerializeField] private Image circle;
        [SerializeField] private Image card;
        [SerializeField] private RewardCell rewardCell;
        [SerializeField] private Button clickBtn;
        [SerializeField] private RectTransform spine;

        [Header("提示")] [SerializeField] private GameObject lockGo;
        [SerializeField] private GameObject checkGo;

        [Header("阶段圆")] [SerializeField] private Sprite circleLocked;
        [SerializeField] private Sprite circleCurrent;
        [SerializeField] private Sprite circleDone;

        private AtlasLoader _atlas;
        private bool _inited;
        private List<ItemData> _items;

        protected override void Awake()
        {
            base.Awake();
            clickBtn.onClick.AddListener(() =>
            {
                if (_items == null || _items.Count <= 1) return;
                RewardPreviewPanel.Show(spine, _items);
            });
        }

        public override void OnRefresh(LoopListItemDataBase data)
        {
            if (data is not TopActivityStageItemData item || item.Row == null) return;

            if (!_inited)
            {
                _inited = true;
                _atlas = new AtlasLoader();
            }

            stageTxt.text = item.Row.Stage.ToString();
            circle.sprite = item.Done ? circleDone : item.Current ? circleCurrent : circleLocked;

            card.color = item.Current ? new Color(1f, 0.95f, 0.8f) : Color.white;
            checkGo.SetActive(item.Done);
            lockGo.SetActive(!item.Done && !item.Current);
            rewardCell.gameObject.SetActive(!item.Done);

            if (item.Done) return;

            _items = new List<ItemData>(item.Row.RewardMap.Count);
            foreach (KeyValuePair<int, int> pair in item.Row.RewardMap) _items.Add(new ItemData(pair.Key, pair.Value));
            if (_items.Count > 1) rewardCell.SetMultipleData(_items, item.Row.Stage >= 8 ? 4 : 3).Forget();
            else if (_items.Count == 1) rewardCell.SetData(_items[0], _atlas, 0);
        }

        public override void OnRecycleBase()
        {
        }

        private void OnDestroy()
        {
            _atlas?.Dispose();
            clickBtn.onClick.RemoveAllListeners();
        }
    }
}