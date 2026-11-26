//------------------------------------------------------------
// File : SceneHelper.cs
// Desc : 主界面 / 对局界面的切换
//------------------------------------------------------------

using System;
using CasualGame.CoffeeAway;
using Cysharp.Threading.Tasks;
using Framework;
using UnityEngine;

namespace CasualGame
{
    public static class SceneHelper
    {
        public static void LoadHomeScene(Action onCompleteAction = null)
        {
            if (IsHomeScene())
            {
                onCompleteAction?.Invoke();
                return;
            }

            TransitionForm.StartOpen(async () =>
            {
                UIMgr.Instance.CloseUIForm(UIFormType.UIGameForm);
                // 对局场景是 Additive 加载的，回主界面必须卸掉，否则下次进来还是上一局的残局（杯子还卡在路上）
                GameFlow.Instance.UnloadScene(Constant.Scene.MyGame);
                UIMgr.Instance.OpenUIForm(UIFormType.UIMainForm);

                await UniTask.WaitUntil(() => UIMgr.Instance.GetUIForm<UIMainForm>(UIFormType.UIMainForm) != null);

                onCompleteAction?.Invoke();
            });
        }

        public static void LoadGameScene(Action onCompleteAction = null)
        {
            if (IsGamePlayScene())
            {
                onCompleteAction?.Invoke();
                return;
            }

            TransitionForm.StartOpen(async () =>
            {
                UIMgr.Instance.CloseUIForm(UIFormType.UIMainForm);
                GameFlow.Instance.SwitchScene(Constant.Scene.MyGame,
                    () => { UIMgr.Instance.OpenUIForm(UIFormType.UIGameForm); });

                await UniTask.WaitUntil(() => CoffeeAwayGame.Instance != null);

                onCompleteAction?.Invoke();
            });
        }

        public static bool IsHomeScene()
        {
            return UIMgr.Instance.HasUIForm(UIFormType.UIMainForm);
        }

        public static bool IsGamePlayScene()
        {
            return UIMgr.Instance.HasUIForm(UIFormType.UIGameForm);
        }
    }
}