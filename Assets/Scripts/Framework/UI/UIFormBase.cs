using CasualGame;
using UnityEngine;
using UnityEngine.UI;

namespace Framework
{
    public class UIFormBase : MonoBehaviour
    {
        protected virtual void Awake()
        {
            var closeBtn = transform.Find("CloseBtn")?.GetComponent<Button>();
            if (closeBtn != null) closeBtn.onClick.AddListener(Close);
        }

        public virtual void Open(object userData)
        {
            gameObject.SetActive(true);
            transform.localScale = Vector3.one;
            OnOpen(userData);
        }

        public virtual void Close()
        {
            if (!gameObject.activeSelf) return;

            PlaySoundManager.Instance.PlaySound(Constant.Audio.ClickButton);
            OnClose(false, null);
            gameObject.SetActive(false);

            // 场景卸载/退出时 UIMgr 可能已经没了
            if (UIMgr.Instance != null) UIMgr.Instance.NotifyFormClosed(this);
        }

        protected virtual void OnOpen(object userData)
        {
        }

        protected virtual void OnClose(bool isShutdown, object userData)
        {
        }
    }
}
