using System.Collections.Generic;
using CasualGame;
using Cysharp.Threading.Tasks;
using DG.Tweening;
using Framework;
using Spine.Unity;
using UnityEngine;
using UnityEngine.UI;

public class TreasureClaimForm : MonoBehaviour
{
    #region SerializeField

    [SerializeField] private SkeletonGraphic treasureSpine;
    [SerializeField] private AttachParentPrefabPool pool;
    [SerializeField] private RectTransform content;
    [SerializeField] private Button claimBtn;
    [SerializeField] private GameObject fireworkSpine;
    [SerializeField] private CanvasGroup bgGlowCanvasGroup;

    [Header("奖励排列")] [SerializeField] private int columnCount = 3;
    [SerializeField] private Vector2 cellSpacing = new(24f, 24f);
    [SerializeField] private float topPadding = 40f;

    [Header("飞出动画")] [SerializeField] private float moveDuration = 0.32f;
    [SerializeField] private float moveInterval = 0.08f;

    #endregion

    #region private

    private static string PrefabAddress => "TreasureClaimForm";
    private static string TreasureAddress => "Treasure";

    private readonly List<RewardCell> _items = new(6);

    private List<ItemData> _itemDatas = new(6);

    private readonly AtlasLoader _atlasLoader = new();

    private static TreasureClaimForm _instance;

    private bool _hiding;

    #endregion

    private void Awake() => claimBtn.onClick.AddListener(Hide);
    private void OnDestroy() => claimBtn.onClick.RemoveAllListeners();

    #region Show

    public static async UniTaskVoid Show(int treasureId, List<ItemData> rewards, RectTransform canvas)
    {
        if (_instance == null)
        {
            GameObject prefab = await GameRoot.Res.LoadAsset<GameObject>(PrefabAddress);
            if (prefab == null)
            {
                Debug.LogError($"[TreasureClaim] 预制体加载失败: {PrefabAddress}");
                return;
            }

            _instance = Instantiate(prefab, canvas.transform).GetComponent<TreasureClaimForm>();
        }
        else if (_instance.transform.parent != canvas.transform)
        {
            _instance.transform.SetParent(canvas.transform, false);
        }

        // TopcoverForm 是飞行特效的父节点（sortingOrder 999），面板和它同组会被面板盖住
        TopcoverForm topcover = TopcoverForm.Instance;
        if (topcover != null && canvas == (RectTransform)topcover.transform.parent)
        {
            Debug.LogWarning("[TreasureClaim] 面板和 TopcoverForm 在同一个组下，金币飞行会被面板挡住，请改用 Dialog/Default 组");
        }

        _instance.Setup(treasureId, rewards).Forget();
    }

    private async UniTaskVoid Setup(int treasureId, List<ItemData> rewards)
    {
        Clear();
        _itemDatas = new List<ItemData>(rewards);
        _hiding = false;
        fireworkSpine.SetActive(false);
        bgGlowCanvasGroup.alpha = 0;
        claimBtn.transform.localScale = Vector3.zero;
        gameObject.SetActive(true);
        var spineAsset = await GameRoot.Res.LoadAsset<SkeletonDataAsset>($"{TreasureAddress}{treasureId}");
        treasureSpine.skeletonDataAsset = spineAsset;
        SkeletonHelper.SetupSkeleton(treasureSpine, treasureId == 1 ? "Close_Idle" : "CloseIdle");
        treasureSpine.rectTransform.anchoredPosition = new Vector3(0, 1250, 0);
        treasureSpine.rectTransform.DOAnchorPosY(0, 0.5f).SetEase(Ease.OutBack).OnComplete(() =>
        {
            bgGlowCanvasGroup.DOFade(1, 1f);
            SkeletonHelper.PlaySequence(treasureSpine, "Open", treasureId == 1 ? "Open_Idle" : "OpenIdle",
                () => PlayRewards(rewards));
        });
    }

    private void PlayRewards(IList<ItemData> rewards)
    {
        if (rewards == null || rewards.Count == 0)
        {
            claimBtn.interactable = true;
            return;
        }

        Vector3 origin = ChestLocalPosition();
        Vector2 cellSize = default;

        for (int i = 0; i < rewards.Count; i++)
        {
            RewardCell item = pool.Spawn<RewardCell>(0, content);
            item.SetData(rewards[i], _atlasLoader);
            _items.Add(item);
            // 取第一个的尺寸算间距
            if (i == 0) cellSize = ((RectTransform)item.transform).rect.size;

            bool isLast = i == rewards.Count - 1;
            item.MoveToTarget(origin, GridPosition(i, rewards.Count, cellSize), i * moveInterval, moveDuration,
                isLast
                    ? () =>
                    {
                        claimBtn.transform.DOScale(Vector3.one, 0.3f).SetEase(Ease.OutBack);
                        fireworkSpine.SetActive(true);
                    }
                    : null);
        }
    }

    /// 第 index 个奖励的位置：从 content 顶边往下排，一行 columnCount 个并居中；这一行不满也居中。
    private Vector3 GridPosition(int index, int total, Vector2 cellSize)
    {
        int perRow = Mathf.Max(1, columnCount);
        int row = index / perRow;
        int rowCount = Mathf.Min(perRow, total - row * perRow);

        float pitchX = cellSize.x + cellSpacing.x;
        float pitchY = cellSize.y + cellSpacing.y;

        Rect area = content.rect;
        float x = area.center.x + (index % perRow - (rowCount - 1) * 0.5f) * pitchX;
        float y = area.yMax - topPadding - cellSize.y * 0.5f - row * pitchY;
        return new Vector3(x, y, 0f);
    }

    private Vector3 ChestLocalPosition()
    {
        RectTransform chest = treasureSpine.rectTransform;
        return content.InverseTransformPoint(chest.TransformPoint(chest.rect.center));
    }

    #endregion

    #region Hide

    private void Hide()
    {
        if (_hiding) return;

        int count = Mathf.Min(_items.Count, _itemDatas.Count);
        if (count == 0)
        {
            Close();
            return;
        }

        // 先把起点和数据取出来：PlayFlyEffect 可能同步回调 Close，免得循环中途 _items 被清空
        var datas = new List<ItemData>(_itemDatas);
        var starts = new List<Vector3>(count);
        for (int i = 0; i < count; i++)
        {
            starts.Add(_items[i].transform.position);
        }

        _hiding = true;
        int pending = count;
        for (int i = 0; i < count; i++)
        {
            EffectManager.PlayFlyEffect(datas[i], starts[i], EffectManager.GetFlyEndPosition(datas[i].id), null,
                () =>
                {
                    // 全部飞完才关面板
                    if (--pending > 0) return;
                    Close();
                });
        }
    }

    private void Close()
    {
        Clear();
        _hiding = false;
        gameObject.SetActive(false);
    }

    #endregion

    private void Clear()
    {
        foreach (RewardCell item in _items)
        {
            item.transform.DOKill();
            pool.DeSpawn(item);
        }

        _items.Clear();
    }
}