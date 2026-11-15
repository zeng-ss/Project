namespace CasualGame
{
    public class LuckyWheelActivityButton : ActivityButton
    {
        protected override string SpineAsset => "Spine_UI_RandomWheel_SkeletonData";

        protected override string SpineAniName => "animation";
        protected override float Scale => 0.6f;
    }
}