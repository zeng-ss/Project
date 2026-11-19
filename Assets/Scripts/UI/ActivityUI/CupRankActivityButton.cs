using CasualGame;
using UnityEngine;

public class CupRankActivityButton : ActivityButton
{
    protected override string SpineAniName => "Chest";
    protected override float Scale => 0.31f;

    protected override void OnIconSpineReady()
    {
        base.OnIconSpineReady();
        IconSpine.transform.localPosition = new Vector3(IconSpine.transform.localPosition.x, 94.6f);
    }
}