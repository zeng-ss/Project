using UnityEngine;
using CasualGame;
using DG.Tweening;
using UnityEngine.UI;

public abstract class ScaleDialog : UGuiForm
{
    protected bool HasClickedClose;
    private Sequence _sequence;

    protected override void OnInit(object userData)
    {
        base.OnInit(userData);
        var imgMask = gameObject.transform.Find("Mask");
        if (imgMask != null && imgMask.GetComponent<Image>() != null)
        {
            UGUIEventListener.Get(imgMask.gameObject).onClick = OnClickMask;
        }
    }

    public virtual void OnClickMask(GameObject obj)
    {
    }

    private const float Duration = 0.5f;

    protected override void OnOpen(object userData)
    {
        base.OnOpen(userData);
        UIAnimationFinish = false;

        if (Panel && MCanvasGroup)
        {
            if (_sequence != null && _sequence.IsActive()) _sequence.Kill();
            _sequence = DOTween.Sequence();
            MCanvasGroup.alpha = 0.6f;

            Panel.transform.localScale = Vector3.one * 0.3f;
            _sequence.Append(Panel.transform.DOScale(Vector3.one, Duration).SetEase(Ease.OutBack))
                .Join(MCanvasGroup.DOFade(1f, Duration).OnComplete(OnCompleteScale));
        }
        else
        {
            OnCompleteScale();
        }
    }

    protected override void OnClose(bool isShutdown, object userData)
    {
        base.OnClose(isShutdown, userData);

        HasClickedClose = false;
    }

    public override void Close()
    {
        if (HasClickedClose) return;
        HasClickedClose = true;
        if (Panel && MCanvasGroup)
        {
            if (_sequence != null && _sequence.IsActive()) _sequence.Kill();
            _sequence = DOTween.Sequence();

            _sequence.Append(Panel.transform.DOScale(Vector3.zero, Duration).SetEase(Ease.InBack))
                .Join(MCanvasGroup.DOFade(0f, Duration).SetEase(Ease.Linear)).OnComplete(base.Close);
        }
        else
        {
            base.Close();
        }
    }

    protected override void OnOpenCallback()
    {
    }

    protected virtual void OnCompleteScale()
    {
        UIAnimationFinish = true;
        MParams?.OnOpenCallback?.Invoke(this);
    }
}