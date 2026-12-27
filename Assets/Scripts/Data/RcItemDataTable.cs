using System;
using System.Collections.Generic;
using Rolice;
using UnityEngine;

/// <summary>
/// 아이템 한 종의 기본 정보. 판매 정보는 RcShopDataTable, 스티커 외형은 RcStickerDataTable 이 가진다.
/// </summary>
[Serializable]
public struct RcItemDataRow
{
    [RcColumn(100f)] public uint       Id;
    [RcColumn(100f)] public RcItemType ItemType;
    [RcColumn(150f)] public Sprite     Icon; // 상점/가방 슬롯용
}

/// <summary>
/// 아이템 데이터 테이블. Id → RcItemDataRow.
/// </summary>
[CreateAssetMenu(fileName = "NewItemDataTable", menuName = "Rolice/Item Data Table")]
public class RcItemDataTable : RcDataTableSO<RcItemDataRow>
{
    private Dictionary<uint, RcItemDataRow> lookup;

    protected override void OnTableChanged() => lookup = BuildLookup(r => r.Id);

    /// <summary>Id로 행 조회. 없으면 null.</summary>
    public RcItemDataRow? FindById(uint id)
    {
        if (lookup == null) OnTableChanged();
        return lookup.TryGetValue(id, out var row) ? row : null;
    }
}
