using Custom.Activity;
using Spine.Unity;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Spine;
using System.Threading;
using DG.Tweening;
using Cysharp.Threading.Tasks;
using UnityEngine.Serialization;

namespace CasualGame
{
    public class HomePanelEntrance : AttachPoolPrefabBase, IEffectTarget
    {
        [FormerlySerializedAs("_button")] [SerializeField]
        protected Button button;

        [FormerlySerializedAs("_activityName")] [SerializeField]
        protected TextMeshProUGUI activityName;

        [FormerlySerializedAs("_activityIcon")] [SerializeField]
        protected Image activityIcon;

        [FormerlySerializedAs("_activitySpine")] [SerializeField]
        private SkeletonGraphic activitySpine;

        [FormerlySerializedAs("_redPoint")] [SerializeField]
        private Image redPoint;

        [FormerlySerializedAs("_uiMaterials")] [SerializeField]
        private Material[] uiMaterials;

        [FormerlySerializedAs("_lockIcon")] [SerializeField]
        private Image lockIcon;

        protected IHomeActivity Activity;
        protected ActivityType ActivityType;
        protected float LastParticlePlayTime = -1f;
        public Image Icon => activityIcon;
        private SkeletonDataAsset _skeletonDataAsset;
        protected CancellationTokenSource CancellationTokenSource;
        protected virtual bool RealUnlcok => Activity.ShowEntry && (Activity as IActivity).IsActivated;
        private const string SpinePath = "Assets/Game/Spines/Screw_Icon";

        protected virtual void Awake()
        {
            EventManager.AddListener(Constant.Event.UpdateBtnRedPoint, OnUpdateBtnRedPoint);
            EventManager.AddListener(Constant.Event.UpdateBtnActive, OnUpdateBtnActive);
        }

        protected virtual void OnDestroy()
        {
            EventManager.RemoveListener(Constant.Event.UpdateBtnRedPoint, OnUpdateBtnRedPoint);
            EventManager.RemoveListener(Constant.Event.UpdateBtnActive, OnUpdateBtnActive);
        }

        public void SetActivity(IHomeActivity activity)
        {
            Activity = activity;
            Activity.OnSpawnEntrance(this);
            ActivityType = (activity as IActivity).ActivityType;
            gameObject.name = ActivityType.ToString();
            ControlGameObjectActive(true);
        }

        public override void Spawn()
        {
            button.onClick.AddListener(OnClick);
            CancellationTokenSource = new CancellationTokenSource();
        }

        public override void DeSpawn()
        {
            if (CancellationTokenSource != null)
            {
                CancellationTokenSource.Cancel();
                CancellationTokenSource.Dispose();
                CancellationTokenSource = null;
            }

            if (_skeletonDataAsset != null)
            {
                Framework.GameRoot.Res.UnloadAsset(_skeletonDataAsset);
                _skeletonDataAsset = null;
            }

            button.onClick.RemoveListener(OnClick);
            Activity.OnDespawnEntrance(this);
        }

        protected virtual void OnClick()
        {
            PlaySoundManager.Instance.PlaySound(Constant.Audio.ClickButton);

            if (RealUnlcok)
                Activity.ClickActivityUI();
            else
            {
                Framework.UIMgr.Instance.OpenUIForm(UIFormType.GlobalToast,
                    UGUIParams.Create().AddValue("Toast",
                        LocalizationMgr.Instance.GetString("655", Activity.ActivityInfo.UnlockLv)));
            }
        }

        public void RefreshTime()
        {
            if (Activity == null || !Activity.ShouldRefreshTime()) return;

            IActivity iActivity = Activity as IActivity;
            if (iActivity == null) return;

            RefreshActivityName();
        }

        protected virtual void RefreshActivityName()
        {
            if (!Activity.ShowEntry) return;

            if ((Activity as IActivity).IsActivated)
            {
                int key = Activity.GetTextKey();
                if (key > 0)
                {
                    activityName.text = LocalizationMgr.Instance.GetString(key.ToString()).Replace("\n", "").ToUpper();
                }
                else
                {
                    activityName.text = Activity.GetEntranceName();
                }
            }
            else if (Activity.ActivityInfo.ConditionType == (int)ActivityConditionType.ByTime &&
                     Activity.ActivityInfo.IsLevelCondition(ProxyManager.UserProxy.GameLevel))
            {
                activityName.text = Activity.GetEntranceName();
            }
            else
            {
                activityName.text = $"Lv.{Activity.ActivityInfo.UnlockLv}";
            }
        }

        public virtual async UniTaskVoid RefreshUI(AtlasLoader loader)
        {
            RefreshActivityName();

            DRActivityInfo info = Activity.ActivityInfo;
            string spinePath = !string.IsNullOrEmpty(info.SpinePath) && info.SpinePath != "-1"
                ? SpinePath + "_" + info.SpinePath
                : null;
            if (spinePath != null)
            {
                activitySpine.gameObject.SetActive(false);
                _skeletonDataAsset =
                    await Framework.GameRoot.Res.LoadAsset<SkeletonDataAsset>(spinePath + "/Icon.asset",
                        CancellationTokenSource.Token);
                activitySpine.skeletonDataAsset = _skeletonDataAsset;

                activitySpine.gameObject.SetActive(true);

                activitySpine.Initialize(true);

                SetGray(!RealUnlcok);

                activitySpine.AnimationState.ClearTracks();
                activitySpine.Skeleton.SetToSetupPose();
                TrackEntry entry = activitySpine.AnimationState.SetAnimation(0, "Idle", true);
                entry.TrackTime = Random.Range(0f, entry.Animation.Duration);
            }

            lockIcon.gameObject.SetActive(!RealUnlcok);
        }

        private void SetGray(bool isGray)
        {
            activitySpine.material = isGray ? uiMaterials[1] : uiMaterials[0];
        }

        private void OnUpdateBtnRedPoint(CustomEventArgs args)
        {
            if (Activity == null || redPoint == null)
                return;

            UpdateBtnRedPointEventArgs redArgs = args as UpdateBtnRedPointEventArgs;
            ActivityType mine = (Activity as IActivity).ActivityType;
            if (redArgs != null && redArgs.activityType != Custom.Activity.ActivityType.None &&
                redArgs.activityType != mine)
                return;

            redPoint.gameObject.SetActive(Activity.RedPointCount() > 0 && RealUnlcok);
        }

        private void OnUpdateBtnActive(CustomEventArgs args)
        {
            ControlGameObjectActive(Activity.ShowEntry);
        }

        private void ControlGameObjectActive(bool active)
        {
            gameObject.SetActive(active);
        }

        public virtual Transform GetTransform()
        {
            return transform;
        }


        public virtual void PlayParticle()
        {
            if (Time.time - LastParticlePlayTime < 0.1f)
            {
                return;
            }

            activitySpine.transform.localScale = Vector3.one;
            activitySpine.transform.DOKill();
            activitySpine.transform.DOScale(1.2f, 0.1f).OnComplete(() =>
            {
                activitySpine.transform.DOScale(1f, 0.1f);
            });
            LastParticlePlayTime = Time.time;
        }
    }
}