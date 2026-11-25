using System.Collections.Generic;
using UnityEngine;

namespace CasualGame.CoffeeAway
{
    public class PadlockHolderCtrl : HolderSpecialCtrl
    {
        [Tooltip("钥匙飞向的位置（挂锁中心）。留空则用本体上方一点")] [SerializeField]
        private Transform keyPoint;

        [Tooltip("锁头 Renderer：会被染成钥匙颜色")] [SerializeField]
        private Renderer lockBodyRenderer;

        [Tooltip("美术资源自带 (-0.44,0,-1.36) 的偏移，挂到容器原点时要补回来才对中；Y 可用来整体升降")] [SerializeField]
        private Vector3 visualOffset = new(0.44f, 0f, 1.36f);

        [Tooltip("整体缩放，方便在预制体上调锁链盖住容器的比例")] [SerializeField]
        private float visualScale = 1f;

        private const string CloseState = "PF_PadlocClose"; // 消失/解锁动画
        private const string IdleState = "PF_PadlocCloseIdle";

        private static readonly int ColorId = Shader.PropertyToID("_Color");
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

        private bool _locked = true;
        private bool _unlocking;
        private ColorType _color = ColorType.None;

        private MaterialPropertyBlock _mpb;

        public bool IsLocked => _locked || _unlocking;

        public Vector3 KeyPointPosition =>
            keyPoint != null ? keyPoint.position : transform.position + Vector3.up * 3.2f;

        #region 生命周期

        private struct NodePose
        {
            public Transform Node;
            public Vector3 LocalPos;
            public Quaternion LocalRot;
            public Vector3 LocalScale;
            public bool Active;
        }

        private NodePose[] _authoredPose;

        // 记录预制体初始姿势：解锁动画会把链条/柱子缩到 0 并设成隐藏，
        // 从池里复用同一份实例时必须先还原，否则第二次 Spawn 出来是残缺的。
        private void Awake() => CaptureAuthoredPose();

        private void CaptureAuthoredPose()
        {
            Transform[] nodes = GetComponentsInChildren<Transform>(true);
            _authoredPose = new NodePose[nodes.Length];
            for (int i = 0; i < nodes.Length; i++)
            {
                Transform node = nodes[i];
                _authoredPose[i] = new NodePose
                {
                    Node = node,
                    LocalPos = node.localPosition,
                    LocalRot = node.localRotation,
                    LocalScale = node.localScale,
                    Active = node.gameObject.activeSelf,
                };
            }
        }

        private void RestoreAuthoredPose()
        {
            if (_authoredPose == null) return;
            foreach (NodePose pose in _authoredPose)
            {
                if (pose.Node == null) continue;
                pose.Node.gameObject.SetActive(pose.Active);
                pose.Node.localPosition = pose.LocalPos;
                pose.Node.localRotation = pose.LocalRot;
                pose.Node.localScale = pose.LocalScale;
            }
        }

        public override void Init(Holder holder, GameUnitStateData state)
        {
            base.Init(holder, state);

            _locked = true;
            _unlocking = false;
            _color = (ColorType)(state?.ColorType ?? (int)ColorType.None);

            ResetVisual();
            TintLockBody();

            // 锁着的时候不让 Animator 每帧写 Transform，否则在运行场景里挪柱子会被瞬间弹回原位；
            // 解锁时再打开播消失动画。
            if (Animator != null)
            {
                Animator.speed = 1f;
                Animator.Play(IdleState, 0, 0f);
                Animator.Update(0f);
                Animator.enabled = false;
            }
        }

        public override void Spawn()
        {
            base.Spawn();
            _locked = true;
            _unlocking = false;
            ResetVisual();
            if (Animator != null) Animator.enabled = false;
        }

        public override void DeSpawn()
        {
            _locked = true;
            _unlocking = false;
            base.DeSpawn();
        }

        /// <summary>还原初始姿势 + 应用偏移/缩放。</summary>
        private void ResetVisual()
        {
            RestoreAuthoredPose();
            transform.localPosition = visualOffset;
            transform.localScale = Vector3.one * visualScale;
        }

        /// <summary>锁头染成钥匙颜色，一眼能看出要哪把钥匙。</summary>
        private void TintLockBody()
        {
            if (lockBodyRenderer == null)
            {
                Transform body = transform.Find("FBX_Feature_Padlock");
                if (body != null) lockBodyRenderer = body.GetComponent<Renderer>();
            }

            if (lockBodyRenderer == null) return;

            Color color = SpawnFactory.GetColor(_color);
            _mpb ??= new MaterialPropertyBlock();
            lockBodyRenderer.GetPropertyBlock(_mpb);
            _mpb.SetColor(ColorId, color);
            _mpb.SetColor(BaseColorId, color);
            lockBodyRenderer.SetPropertyBlock(_mpb);
        }

        #endregion

        #region 门禁

        public override bool CanAcceptVehicle(ColorType colorType = ColorType.None) => !IsLocked;

        public override bool CanPopExit() => !IsLocked;

        public override bool CanTap() => !IsLocked;

        #endregion

        #region 钥匙 & 解锁

        /// <summary>钥匙到达：颜色一致才开锁（一把钥匙就够）。</summary>
        public bool ReceiveKey(ColorType keyColor)
        {
            if (!_locked) return false;
            // 锁没配颜色就不校验；配了就要求一致
            if (_color != ColorType.None && keyColor != ColorType.None && keyColor != _color)
            {
                Log.Warning($"[Padlock] 钥匙颜色 {keyColor} 与锁颜色 {_color} 不匹配，忽略");
                return false;
            }

            StartUnlock();
            return true;
        }

        private void StartUnlock()
        {
            _unlocking = true;
            Log.Info("[Padlock] 钥匙到达，开始解锁");

            if (Animator != null)
            {
                Animator.enabled = true;
                Animator.speed = 1f;
                Animator.Play(CloseState, 0, 0f);
            }
            else
            {
                FinishUnlock();
            }
        }

        private void Update()
        {
            if (!_unlocking) return;

            AnimatorStateInfo info = AnimatorStateInfo;
            if (info.IsName(CloseState) && info.normalizedTime >= 0.98f)
            {
                FinishUnlock();
            }
        }

        private void FinishUnlock()
        {
            _unlocking = false;
            _locked = false;
            Log.Info("[Padlock] 解锁完成，容器恢复点击");

            selfHolder?.RemoveSpecial(this);
            // 锁是从 HolderPool 里取的，解锁后要还回池，不能 Destroy（否则下一次没模板可用）
            SpawnFactory.HolderPool.DeSpawn(this);
        }

        #endregion

        #region 关卡开局挂钥匙 / 按颜色找锁

        /// <summary>关卡里所有锁。</summary>
        private static List<PadlockHolderCtrl> Collect(CoffeeAwayCore core, List<Holder> lockedHolders = null)
        {
            List<PadlockHolderCtrl> padlocks = new();
            if (core?.Holders == null) return padlocks;

            foreach (Holder holder in core.Holders)
            {
                if (holder.SpecialHolders == null) continue;
                foreach (ISpecialMachine special in holder.SpecialHolders)
                {
                    if (special is not PadlockHolderCtrl padlock) continue;
                    padlocks.Add(padlock);
                    lockedHolders?.Add(holder);
                }
            }

            return padlocks;
        }

        /// <summary>按颜色找还锁着的锁（钥匙颜色要能对上）。</summary>
        public static PadlockHolderCtrl FindByColor(CoffeeAwayCore core, ColorType color)
        {
            foreach (PadlockHolderCtrl padlock in Collect(core))
            {
                if (!padlock._locked) continue;
                if (color != ColorType.None && padlock._color != ColorType.None && padlock._color != color) continue;
                return padlock;
            }

            return null;
        }

        #endregion
    }
}