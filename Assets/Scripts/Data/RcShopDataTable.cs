using System;
using System.Collections.Generic;
using Rolice;
using UnityEngine;

/// <summary>
/// 상점 카탈로그 한 행. 얼마에 팔고(CostType/CostValue) 무엇을 주는지(Effect)를 가진다.
/// 아이템 타입과 아이콘은 ItemId 가 가리키는 RcItemDataTable 행이 가진다.
/// Effect는 [SerializeReference]로 다형성 직렬화됨 — 행마다 다른 구체 타입 가능.
/// </summary>
[Serializable]
public struct RcShopDataRow
{
    [RcColumn(100f)] public uint           ItemId;
    [RcColumn(100f)] public RcShopCostType CostType;
    [RcColumn(80f)]  public int            CostValue; // CostType 이 Gold, Gem 일 때 수량
    [RcColumn(220f), SerializeReference] public IItemEffect Effect;
}

/// <summary>
/// 상점 카탈로그 테이블. ItemId → RcShopDataRow. 행 순서가 상점 진열 순서다.
/// </summary>
[CreateAssetMenu(fileName = "NewShopDataTable", menuName = "Rolice/Shop Data Table")]
public class RcShopDataTable : RcDataTableSO<RcShopDataRow>
{
    private Dictionary<uint, RcShopDataRow> lookup;

    protected override void OnTableChanged() => lookup = BuildLookup(r => r.ItemId);

    /// <summary>ItemId로 행 조회. 없으면 null.</summary>
    public RcShopDataRow? FindById(uint itemId)
    {
        if (lookup == null) OnTableChanged();
        return lookup.TryGetValue(itemId, out var row) ? row : null;
    }
}
