using System.Collections;
using DG.Tweening;
using UnityEngine;
using System;

namespace CasualGame
{
    public class GlobalToast : UGuiForm
    {
        #region SerializeField

        [SerializeField] private TMPro.TextMeshProUGUI m_Toast;

        #endregion

        protected override void OnOpen(object userData)
        {
            base.OnOpen(userData);
            transform.localScale = Vector3.one * 0.5f;
            transform.DOScale(Vector3.one, 0.3f).SetEase(Ease.OutBack).OnComplete(() =>
            {
                if (MParams.HasKey("ToastCall"))
                {
                    Action callback = (Action)MParams.GetObjectParams("ToastCall");
                    callback?.Invoke();
                }
            });
            m_Toast.text = MParams.GetStringParams("Toast");
            StartCoroutine(DelayAction(2, Close));
        }

        private static IEnumerator DelayAction(float delay, Action action)
        {
            yield return YieldHepler.WaitForSeconds(delay);
            action();
        }
    }
}