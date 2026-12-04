using UnityEngine;

namespace Rolice.System
{
    /// <summary>
    /// 주사위 엔티티(인게임 주사위, 로비 큐브)의 스티커 상태와 렌더러 참조만 보유하는 데이터 컴포넌트.
    /// 실제 스티커 조회 및 MaterialPropertyBlock 반영 로직은 RcStickerSystem 이 전담한다.
    /// </summary>
    public sealed class RcStickerComponent : MonoBehaviour
    {
        [Tooltip("스티커를 적용할 주사위 면 렌더러(6슬롯). 비어 있으면 자식에서 자동 탐색한다.")]
        [SerializeField] private Renderer targetRenderer;

        private uint stickerId;
        private MaterialPropertyBlock propertyBlock;

        public uint StickerId
        {
            get => stickerId;
            internal set => stickerId = value;
        }

        public Renderer TargetRenderer => targetRenderer != null ? targetRenderer : ResolveRenderer();

        internal MaterialPropertyBlock PropertyBlock => propertyBlock ??= new MaterialPropertyBlock();

        private void OnEnable()
        {
            RcStickerSystem.Register(this);
        }

        private void OnDisable()
        {
            RcStickerSystem.Unregister(this);
        }

        /// <summary>
        /// 인스펙터 미할당 대비 폴백. 테두리(1슬롯)와 구분하기 위해 6슬롯 이상인 면 렌더러만 선택한다.
        /// </summary>
        private Renderer ResolveRenderer()
        {
            const int faceSlotCount = RcDiceDirectionTypeExt.Count;
            foreach (var r in GetComponentsInChildren<MeshRenderer>(true))
            {
                if (r.sharedMaterials != null && r.sharedMaterials.Length >= faceSlotCount)
                {
                    targetRenderer = r;
                    return targetRenderer;
                }
            }
            return null;
        }
    }
}
