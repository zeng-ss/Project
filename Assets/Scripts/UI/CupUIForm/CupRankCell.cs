using Custom.Activity;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CasualGame
{
    public class CupRankCell : LoopListItemBase
    {
        [SerializeField] private Image background, avatar, frame;
        [SerializeField] private TMP_Text rankTxt, nameTxt, cupTxt;
        [SerializeField] private RewardCell rewardCell;

        [SerializeField] private Color playerColor = new(1f, 0.94f, 0.62f, 1f);
        [SerializeField] private Color topRankColor = new(0.86f, 0.55f, 0.08f, 1f);
        [SerializeField] private Color normalRankColor = new(0.45f, 0.3f, 0.15f, 1f);

        private AtlasLoader _atlas;
        private int _lastAvatarId, _lastFrameId;
        private float _rowWidth;

        protected override void Awake()
        {
            base.Awake();
            _atlas = new AtlasLoader();
            _rowWidth = Rect.sizeDelta.x;

            // 宝箱骨架是 700 多的像素尺寸，缩到单元格大小
            if (rewardCell != null) rewardCell.transform.localScale = Vector3.one * 0.2f;
        }

        private void OnDestroy() => _atlas?.Dispose();

        public override void OnRefresh(LoopListItemDataBase data)
        {
            if (data is not CupRankItemData item) return;

            rankTxt.text = item.Rank.ToString();
            rankTxt.color = item.Rank <= 3 ? topRankColor : normalRankColor;
            nameTxt.text = item.Name;
            cupTxt.text = $"{item.CupNum} Cup";
            background.color = item.IsPlayer ? playerColor : Color.white;
            // 玩家行窄一点做高亮区分；复用时要还原，否则整列都会变窄
            Rect.sizeDelta = new Vector2(item.IsPlayer ? 750 : _rowWidth, Rect.sizeDelta.y);

            if (_lastAvatarId != item.AvatarId)
            {
                _lastAvatarId = item.AvatarId;
                _atlas.LoadSprite(avatar, $"Assets/Game/Sprites/Avatar/Avatar_{item.AvatarId:00}.png");
            }

            if (_lastFrameId != item.FrameId)
            {
                _lastFrameId = item.FrameId;
                _atlas.LoadSprite(frame, $"Assets/Game/Sprites/Avatar/Frame{item.FrameId}.png");
            }

            if (item.Rank <= 10)
            {
                rewardCell.gameObject.SetActive(true);
                rewardCell.SetMultipleData(item.Rewards, item.Rank).Forget();
            }
            else
            {
                rewardCell.gameObject.SetActive(false);
            }
        }

        public override void OnRecycleBase()
        {
        }
    }
}