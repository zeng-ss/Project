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

    private const float OpenDuration = 0.05f;
    private const float CloseDuration = 0.12f;

    protected override void OnOpen(object userData)
    {
        base.OnOpen(userData);
        UIAnimationFinish = false;

        // 上一次关闭动画没播完就被重新打开时，这个标记会一直是 true，之后再也关不掉
        HasClickedClose = false;

        if (Panel && MCanvasGroup)
        {
            if (_sequence != null && _sequence.IsActive()) _sequence.Kill();
            _sequence = DOTween.Sequence();
            MCanvasGroup.alpha = 0f;
            // MCanvasGroup.alpha = 0f;
            //
            // Panel.transform.localScale = Vector3.one * 0.5f;
            // _sequence.Append(Panel.transform.DOScale(Vector3.one, OpenDuration).SetEase(Ease.OutBack))
            //     .Join(MCanvasGroup.DOFade(1f, OpenDuration).OnComplete(OnCompleteScale));
            Panel.transform.localScale = Vector3.one;
            _sequence.Append(Panel.transform.DOScale(Vector3.one * 0.96f, OpenDuration));
            _sequence.Join(MCanvasGroup.DOFade(1f, OpenDuration).SetEase(Ease.OutCirc));
            _sequence.Append(Panel.transform.DOScale(Vector3.one, OpenDuration));
            //.Join(MCanvasGroup.DOFade(1f, OpenDuration).OnComplete(OnCompleteScale));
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
        PlaySoundManager.Instance.PlaySound(Constant.Audio.ClickButton);
        HasClickedClose = true;
        if (Panel && MCanvasGroup)
        {
            if (_sequence != null && _sequence.IsActive()) _sequence.Kill();
            _sequence = DOTween.Sequence();

            _sequence.Append(Panel.transform.DOScale(Vector3.one * 0.8f, CloseDuration).SetEase(Ease.InBack))
                .Join(MCanvasGroup.DOFade(0f, CloseDuration).SetEase(Ease.OutCirc)).OnComplete(base.Close);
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