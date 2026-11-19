using System.Collections.Generic;
using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;


public class LoopListBase : MonoBehaviour
{
    private enum LoopDirection
    {
        Vertical,
        Horizontal
    }

    [SerializeField] private ScrollRect scrollRect;
    [SerializeField] protected RectTransform content, viewport;

    [SerializeField] private float itemSize = 100f;
    [SerializeField] private int bufferCount = 2;
    [SerializeField] private LoopDirection direction = LoopDirection.Vertical;

    protected int VisibleCount { get; private set; }
    protected int CreateCount { get; private set; }
    protected int StartIndex { get; set; }
    protected float ViewportSize { get; private set; }

    protected float ScrollPos =>
        direction == LoopDirection.Vertical ? content.anchoredPosition.y : -content.anchoredPosition.x;

    protected bool Inited { get; private set; }

    /// <summary>列表滑动过程中回调（位置只要变化就会触发）。</summary>
    public event System.Action Scrolled;

    private readonly List<LoopListItemBase> _items = new();
    private readonly List<LoopListItemDataBase> _data = new();

    protected virtual void Awake() => scrollRect.onValueChanged.AddListener(OnScroll);

    /// 传入数据与 item 预制体，完成初始化并刷新列表。
    public void Init<T>(List<T> data, LoopListItemBase itemPrefab) where T : LoopListItemDataBase
    {
        ApplyData(data);
        Canvas.ForceUpdateCanvases(); // 让 viewport.rect 有正确值
        LayoutRebuilder.ForceRebuildLayoutImmediate(viewport);
        Prepare();
        EnsureItems(itemPrefab);
        RebuildSize(_data.Count);
        StartIndex = 0;
        content.anchoredPosition = Vector2.zero;
        RefreshAll();
    }

    /// 仅替换数据并刷新，不重建 item。
    public void SetData<T>(List<T> data) where T : LoopListItemDataBase
    {
        ApplyData(data);
        Rebuild();
    }

    /// 按当前数据重建尺寸并刷新。
    public void Rebuild()
    {
        RebuildSize(_data.Count);
        StartIndex = 0;
        content.anchoredPosition = Vector2.zero;
        RefreshAll();
    }

    private void ApplyData<T>(List<T> data) where T : LoopListItemDataBase
    {
        _data.Clear();
        foreach (var d in data) _data.Add(d);
    }

    private void Prepare()
    {
        ViewportSize = direction == LoopDirection.Vertical ? viewport.rect.height : viewport.rect.width;
        VisibleCount = Mathf.CeilToInt(ViewportSize / itemSize) + 1;
        CreateCount = VisibleCount + bufferCount * 2;
        Inited = true;
    }

    private void EnsureItems(LoopListItemBase prefab)
    {
        while (_items.Count < CreateCount)
        {
            var item = Instantiate(prefab, content);
            item.gameObject.SetActive(true);
            _items.Add(item);
        }

        while (_items.Count > CreateCount)
        {
            var last = _items[^1];
            _items.RemoveAt(_items.Count - 1);
            Destroy(last.gameObject);
        }
    }

    /// <summary>数据没换、只是显示状态变了时，强制重刷所有已绑定的项。</summary>
    public void RefreshAllItems()
    {
        if (!Inited) return;

        foreach (var item in _items) item.BoundIndex = -1;
        RefreshAll();
    }

    /// <summary>某个数据项是否（哪怕露出一部分）出现在视口内。</summary>
    public bool IsIndexVisible(int index)
    {
        if (!Inited || index < 0 || index >= _data.Count) return false;

        float start = ScrollPos;
        return index * itemSize < start + ViewportSize && (index + 1) * itemSize > start;
    }

    private void OnScroll(Vector2 _)
    {
        if (!Inited) return;
        Scrolled?.Invoke();
        SyncVisible();
    }

    /// <summary>按当前滚动位置重排可见项（含 buffer）。</summary>
    private void SyncVisible()
    {
        int count = _data.Count;
        if (count == 0) return;

        int newStart = Mathf.FloorToInt(ScrollPos / itemSize) - bufferCount;
        int maxStart = Mathf.Max(0, count - CreateCount);
        newStart = Mathf.Clamp(newStart, 0, maxStart);
        if (newStart == StartIndex) return;
        StartIndex = newStart;
        RefreshAll();
    }

    private void RefreshAll()
    {
        int count = _data.Count;
        for (int i = 0; i < _items.Count; i++)
        {
            var item = _items[i];
            int dataIndex = StartIndex + i;
            if (dataIndex < 0 || dataIndex >= count)
            {
                item.gameObject.SetActive(false);
                item.OnRecycleBase();
                continue;
            }

            item.gameObject.SetActive(true);
            // 只有 dataIndex 变化才重刷数据
            if (item.BoundIndex != dataIndex)
            {
                item.Rect.anchoredPosition = direction == LoopDirection.Vertical
                    ? new Vector2(0, -dataIndex * itemSize)
                    : new Vector2(dataIndex * itemSize, 0);
                item.BoundIndex = dataIndex;
                item.OnRefresh(_data[dataIndex]);
            }
        }
    }

    private void RebuildSize(int count)
    {
        float total = count * itemSize;
        content.sizeDelta = direction == LoopDirection.Vertical
            ? new Vector2(content.sizeDelta.x, total)
            : new Vector2(total, content.sizeDelta.y);
    }

    public void ScrollTo(int index, float duration)
    {
        int count = _data.Count;
        if (count == 0) return;
        index = Mathf.Clamp(index, 0, count - 1);

        content.transform.DOKill(true);

        // 先按 ScrollRect 的边界夹一下，否则末尾几行会先跳过头再被拉回来
        float target = Mathf.Clamp(index * itemSize, 0f, Mathf.Max(0f, count * itemSize - ViewportSize));
        if (direction == LoopDirection.Vertical)
        {
            if (duration <= 0f)
            {
                content.anchoredPosition = new Vector2(content.anchoredPosition.x, target);
                SyncVisible();
                return;
            }

            content.DOAnchorPosY(target, duration).SetEase(Ease.OutCubic);
            return;
        }

        if (duration <= 0f)
        {
            content.anchoredPosition = new Vector2(-target, content.anchoredPosition.y);
            SyncVisible();
            return;
        }

        content.DOAnchorPosX(-target, duration).SetEase(Ease.OutCubic);
    }

    /// 滑入动画的起始横向偏移
    private const float SlideOffsetX = 800;

    /// 列表项从右侧依次滑入，顺序按屏幕从上到下
    public void PlaySlideIn(float duration = 0.4f, float stagger = 0.06f, float offsetX = SlideOffsetX)
    {
        if (!Inited) return;

        var cells = new List<LoopListItemBase>();
        foreach (var item in _items)
        {
            if (item.gameObject.activeSelf) cells.Add(item);
        }

        // 缓存项里也有视口外的，按位置排才能保证“从上到下”
        cells.Sort((a, b) => b.Rect.anchoredPosition.y.CompareTo(a.Rect.anchoredPosition.y));

        for (int i = 0; i < cells.Count; i++)
        {
            RectTransform rect = cells[i].Rect;
            rect.DOKill();
            rect.anchoredPosition = new Vector2(offsetX, rect.anchoredPosition.y);
            rect.DOAnchorPosX(0f, duration).SetDelay(i * stagger).SetEase(Ease.OutCubic);
        }
    }
}