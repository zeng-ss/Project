//------------------------------------------------------------
// File : TopcoverForm.cs
// Desc : 
//------------------------------------------------------------

using UnityEngine;

namespace CasualGame
{
    public class TopcoverForm : UGuiForm
    {
        [SerializeField] private AttachParentPrefabPool gainTextPool;

        public static TopcoverForm Instance;

        public AttachParentPrefabPool GainTextPool => gainTextPool;

        public static void InitForm()
        {
            if (Instance == null)
            {
                Framework.UIMgr.Instance.OpenUIForm(UIFormType.TopcoverForm);
            }
        }

        protected override void OnOpen(object userData)
        {
            base.OnOpen(userData);
            Instance = this;
        }
    }
}