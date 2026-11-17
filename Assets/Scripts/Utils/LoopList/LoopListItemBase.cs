using UnityEngine;

public abstract class LoopListItemBase : MonoBehaviour
{
    public int BoundIndex { get; set; } = -1;
    public RectTransform Rect { get; private set; }
    protected virtual void Awake() => Rect = GetComponent<RectTransform>();
    public abstract void OnRecycleBase();
    public abstract void OnRefresh(LoopListItemDataBase data);
}