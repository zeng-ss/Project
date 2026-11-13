using CasualGame;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System;
using CasualGame.CoffeeAway;
using Framework;
using UnityEngine.Serialization;

[RequireComponent(typeof(Button))]
public class PropBtn : AttachPoolPrefabBase
{
    [FormerlySerializedAs("m_AddIcon")] [SerializeField] private Image mAddIcon;

    [FormerlySerializedAs("m_CountText")] [SerializeField] private TextMeshProUGUI mCountText;
    [FormerlySerializedAs("m_RedParent")] [SerializeField] private RectTransform mRedParent;
    [FormerlySerializedAs("m_Icon")] [SerializeField] private Image mIcon;
    [FormerlySerializedAs("m_LockIcon")] [SerializeField] private Image mLockIcon;

    private ItemType _mItemType;
    private ItemData _mItemData;
    private Button _mButton;
    private bool _mIsLocked;
    private int _mUnlockLevel;

    public void Init(ItemType itemType, AtlasLoader atlasLoader)
    {
        _mItemType = itemType;
        _mItemData = new ItemData((int)itemType);
        atlasLoader.LoadSprite(mIcon, _mItemData.GetSpritePath());
        RefreshUI();
    }

    private void RefreshUI()
    {
        _mUnlockLevel = _mItemType switch
        {
            ItemType.Undo => GameRoot.Config.GetGlobalInt(Constant.Config.PropUnlock11, 9),
            ItemType.Shuffle => GameRoot.Config.GetGlobalInt(Constant.Config.PropUnlock12, 12),
            ItemType.ExpandRoad => GameRoot.Config.GetGlobalInt(Constant.Config.PropUnlock13, 15),
            ItemType.EliminateColor => GameRoot.Config.GetGlobalInt(Constant.Config.PropUnlock14, 18),
            _ => 0
        };
        bool hasItem = ProxyManager.UserProxy.ItemCount((int)_mItemType) > 0;
        _mIsLocked = ProxyManager.UserProxy.GameLevel + 1 < _mUnlockLevel;
        mLockIcon.GetComponentInChildren<TextMeshProUGUI>().text = "Lv." + _mUnlockLevel;
        mLockIcon.gameObject.SetActive(_mIsLocked);
        mAddIcon.gameObject.SetActive(!hasItem && !_mIsLocked);
        mRedParent.gameObject.SetActive(hasItem);
        mCountText.text = ProxyManager.UserProxy.ItemCount((int)_mItemType).ToString();
    }

    private void Awake()
    {
        _mButton = GetComponent<Button>();
        _mButton.onClick.RemoveAllListeners();
        _mButton.onClick.AddListener(() => { ItemBtnClick(_mItemData); });

        EventManager.AddListener(Constant.Event.RefreshItem, RefreshItemCount);
    }

    // 刷新道具的数量显示 外部事件触发调用 参数传对应道具 id
    private void RefreshItemCount(CustomEventArgs eventArgs)
    {
        if (eventArgs is not RefreshItemEventArgs) return;

        RefreshUI();
    }

    // 道具被点击时执行的方法
    private void ItemBtnClick(ItemData itemData)
    {
        if (_mIsLocked)
        {
            UIMgr.Instance.OpenUIForm(UIFormType.GlobalToast,
                UGUIParams.Create().AddValue("Toast",
                    String.Format(LocalizationMgr.Instance.GetString("66"), _mUnlockLevel)));
            return;
        }

        PropMgr propMgr = CoffeeAwayGame.Instance.PropMgr;
        if (propMgr == null) return;

        // 正在选择道具目标时不允许再次点击道具按钮
        if (propMgr.IsSelectingTarget) return;
        if (_mIsLocked) return;

        PlaySoundManager.Instance.PlaySound(Constant.Audio.ClickButton);

        if (ProxyManager.UserProxy.ItemCount(itemData.id) > 0)
        {
            if (propMgr.UsePropByType((ItemType)itemData.id))
            {
                CoffeeAwayGame.Instance.ShouldBackReduceEnergy();
                ProxyManager.UserProxy.CostItem(itemData.id, 1);
                RefreshUI();
            }
        }
        else
        {
            UGUIParams @params = UGUIParams.Create();
            @params.AddValue("ItemType", (ItemType)itemData.id);
            @params.AddValue("TitleText", itemData.id);
            @params.AddValue("Icon", transform);
            UIMgr.Instance.OpenUIForm(UIFormType.GetItemForm, @params);
        }
    }

    // public void OpenNewItem(Camera camera)
    // {
    //     Vector2 screenPoint = TransformUtility.WorldToScreenPoint(camera, transform.position);
    //     TransformUtility.ScreenPointToWorldPointInRectangle(
    //         Framework.UIMgr.Instance.MainCanvas.GetComponent<RectTransform>(), screenPoint, out Vector3 uiWorldPoint);
    //     UGUIParams uiParams = UGUIParams.Create().AddValue("unlockType", itemType).AddValue("Target", uiWorldPoint)
    //         .AddValue("Icon", transform);
    //     Framework.UIMgr.Instance.OpenUIForm(UIFormType.NewItemDialog, uiParams);
    // }


    void OnDestroy()
    {
        EventManager.RemoveListener(Constant.Event.RefreshItem, RefreshItemCount);
    }

    // public static int GetName(int id)
    // {
    //     switch ((ItemType)id)
    //     {
    //         case ItemType.RemoveUnit:
    //             return 2;
    //         case ItemType.ReverseDirection:
    //             return 3;
    //         case ItemType.ReverseSingleDirection:
    //             return 4;
    //     }

    //     return 611;
    // }


    // public static string GetPropDes(ItemType itemType)
    // {
    //     switch (itemType)
    //     {
    //         case ItemType.RemoveUnit:
    //             return "61";
    //         case ItemType.ReverseDirection:
    //             return "65";
    //         case ItemType.ReverseSingleDirection:
    //             return "62";
    //     }
    //     return "";
    // }
}