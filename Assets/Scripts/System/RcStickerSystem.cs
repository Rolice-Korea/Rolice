using System;
using System.Collections.Generic;
using Cysharp.Threading.Tasks;
using UnityEngine;

namespace Rolice.System
{
    /// <summary>
    /// 주사위 엔티티(RcStickerComponent)의 스티커 장착·프리뷰·렌더 반영을 전담하는 정적 시스템.
    /// 색상 머티리얼 에셋을 복제하지 않고 MaterialPropertyBlock 으로 셰이더에 스티커만 주입해
    /// 인게임 색상 연출(FadeToGray / FlashEmission) 및 로비 sharedMaterials 와 충돌하지 않게 한다.
    /// </summary>
    public static class RcStickerSystem
    {
        public const float DefaultStickerScale = 0.6f;

        private static readonly int StickerTexId   = Shader.PropertyToID("_StickerTex");
        private static readonly int StickerScaleId = Shader.PropertyToID("_StickerScale");
        private static readonly int StickerOnId    = Shader.PropertyToID("_StickerOn");

        private static readonly HashSet<RcStickerComponent> activeComponents = new();

        /// <summary>현재 플레이어가 장착(저장) 중인 스티커 Id (0 = Default/스티커 없음).</summary>
        public static uint EquippedId
        {
            get
            {
                var state = RcPlayerState.Instance;
                return state != null ? state.Data.SelectedStickerId : RcStickerDataTable.NoneId;
            }
        }

        public static void Register(RcStickerComponent component)
        {
            if (component == null) return;
            activeComponents.Add(component);
            ApplyEquipped(component);
        }

        public static void Unregister(RcStickerComponent component)
        {
            if (component == null) return;
            activeComponents.Remove(component);
        }

        /// <summary>스티커를 장착해 로컬과 서버에 저장하고, 현재 활성화된 모든 주사위 컴포넌트에 즉시 반영한다.</summary>
        public static void Equip(uint stickerId)
        {
            var state = RcPlayerState.Instance;
            if (state != null)
            {
                state.Data.SelectedStickerId = stickerId;
                state.SaveLocal();
                SaveEquippedAsync(state).Forget();
            }

            foreach (var component in activeComponents)
                SetSticker(component, stickerId);
        }

        /// <summary>장착 정보를 서버에 저장한다. 실패하면 로컬 장착은 유지되지만 다음 접속 때 서버 값으로 돌아간다.</summary>
        private static async UniTaskVoid SaveEquippedAsync(RcPlayerState state)
        {
            try
            {
                await state.SaveToCloudAsync();
            }
            catch (Exception e)
            {
                Debug.LogError($"[RcStickerSystem] 장착 서버 저장 실패: {e.Message}");
            }
        }

        /// <summary>저장된 장착 스티커로 해당 컴포넌트를 복원한다.</summary>
        public static void ApplyEquipped(RcStickerComponent component)
        {
            SetSticker(component, EquippedId);
        }

        /// <summary>저장 없이 특정 컴포넌트에만 스티커를 적용한다(상점/가방 프리뷰용).</summary>
        public static void SetSticker(RcStickerComponent component, uint stickerId)
        {
            if (component == null) return;

            component.StickerId = stickerId;

            var renderer = component.TargetRenderer;
            if (renderer == null) return;

            var table = RcDataTableManager.Instance != null ? RcDataTableManager.StickerDataTable : null;
            if (stickerId == RcStickerDataTable.NoneId
                || table == null
                || table.FindById(stickerId) is not { } data
                || data.Texture == null)
            {
                // 스티커 없음일 때는 MPB 오버라이드를 완전히 제거해 SRP Batcher 배칭을 유지한다.
                component.PropertyBlock.Clear();
                renderer.SetPropertyBlock(null);
                return;
            }

            var mpb = component.PropertyBlock;
            renderer.GetPropertyBlock(mpb);

            float scale = data.Scale > 0f ? data.Scale : DefaultStickerScale;
            mpb.SetTexture(StickerTexId, data.Texture);
            mpb.SetFloat(StickerScaleId, scale);
            mpb.SetFloat(StickerOnId, 1f);

            renderer.SetPropertyBlock(mpb);
        }
    }
}
