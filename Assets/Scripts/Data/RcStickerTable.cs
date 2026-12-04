using System;
using System.Collections.Generic;
using UnityEngine;
using Rolice;

/// <summary>
/// 스티커 한 종의 데이터. 주사위의 모든 면 위에 원본 색 그대로 덮어 그려진다.
/// Id 0 은 "스티커 없음(Default)" 예약값이므로 행에 사용하지 않는다.
/// </summary>
[Serializable]
public struct RcStickerData
{
    [RcColumn(100f)] public uint      Id;
    [RcColumn(120f)] public string    Name;
    [RcColumn(150f)] public Texture2D Texture; // 셰이더 샘플링용 (Wrap: Clamp, 알파 포함)
    [RcColumn(150f)] public Sprite    Icon;    // 상점/가방 슬롯용
    [RcColumn(80f)]  public float     Scale;   // 면 대비 크기(0~1). 0 이하이면 기본값 사용
}

/// <summary>
/// 스티커 데이터 테이블. 데이터는 에디터에서 세팅하며, 런타임 API 는 조회만 제공한다.
/// </summary>
[CreateAssetMenu(fileName = "NewStickerTable", menuName = "Rolice/Sticker Table")]
public class RcStickerTable : RcDataTableSO<RcStickerData>
{
    /// <summary>"스티커 없음" 예약 Id.</summary>
    public const uint NoneId = 0;

    private Dictionary<uint, RcStickerData> lookup;

    protected override void OnTableChanged() => lookup = BuildLookup(r => r.Id);

    /// <summary>Id 로 스티커 조회. NoneId 이거나 없으면 false.</summary>
    public bool TryFind(uint id, out RcStickerData data)
    {
        data = default;
        if (id == NoneId) return false;
        if (lookup == null) OnTableChanged();
        return lookup.TryGetValue(id, out data);
    }
}
