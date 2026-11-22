using UnityEngine;

namespace CasualGame
{
    public class ExplainUIForm : UGuiForm
    {
        private const float UpDistance = 50;
        private const float FadeDuration = 0.5f;
        private const float MoveDuration = 0.7f;
        private const float ShowInterval = 0.2f;

        private RectTransform _step1, _step2, _step3, _arrow1, _arrow2;

        protected override void OnOpen(object userData)
        {
            base.OnOpen(userData);
        }
    }
}