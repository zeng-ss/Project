using Custom.Activity;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CasualGame
{
    public class CupRankCell : LoopListItemBase
    {
        [SerializeField] private Image background, avatar, rankIcon;
        [SerializeField] private TMP_Text rankTxt, nameTxt, cupTxt;
        [SerializeField] private RewardCell rewardCell;
        private readonly AtlasLoader _loader = new();

        [SerializeField] private Color playerColor = new(1f, 0.94f, 0.62f, 1f);
        [SerializeField] private Color topRankColor = new(255 / 255f, 250 / 155f, 173 / 255f, 1f);
        [SerializeField] private Color normalRankColor = new(0.45f, 0.3f, 0.15f, 1f);

        protected override void Awake()
        {
            base.Awake();
            // 宝箱骨架是 700 多的像素尺寸，缩到单元格大小
            if (rewardCell != null) rewardCell.transform.localScale = Vector3.one * 0.25f;
        }

        public override void OnRefresh(LoopListItemDataBase data)
        {
            if (data is not CupRankItemData item) return;

            var rank = item.Rank;
            rankTxt.text = rank.ToString();
            rankTxt.color = rank <= 3 ? topRankColor : normalRankColor;
            nameTxt.text = item.Name;
            cupTxt.text = $"{item.CupNum} Cup";
            background.color = item.IsPlayer ? playerColor : Color.white;
            Sprite sprite = AvatarCatalog.Instance.GetAvatarSprite(item.AvatarId);
            avatar.sprite = sprite;
            if (item.Rank <= 3)
            {
                rankIcon.enabled = true;
                _loader.LoadSprite(rankIcon, $"Assets/Game/Sprites/Rank0{rank}");
            }
            else rankIcon.enabled = false;

            if (rank <= 10)
            {
                rewardCell.gameObject.SetActive(true);
                rewardCell.SetMultipleData(item.Rewards, rank).Forget();
            }
            else rewardCell.gameObject.SetActive(false);
        }

        public override void OnRecycleBase()
        {
        }
    }
}