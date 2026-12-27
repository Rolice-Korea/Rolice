using System;
using System.Collections.Generic;
using UnityEngine;
using Rolice;

/// <summary>
/// 색상별 주사위 면 머티리얼 / 타일 머티리얼 / 매칭 이펙트 고정 데이터 행.
/// </summary>
[Serializable]
public struct RcColorMaterialRow
{
    [RcColumn(105f)] public RcColorType ColorType;
    [RcColumn(168f)] public Material    FaceMaterial;
    [RcColumn(168f)] public Material    TileMaterial;
    [RcColumn(140f)] public GameObject  MatchEffect;
}

/// <summary>
/// 주사위와 타일이 공유하는 고정 색상 머티리얼 테이블.
/// </summary>
[CreateAssetMenu(fileName = "ColorMaterialTable", menuName = "Rolice/Color Material Table")]
public class RcColorMaterialTable : RcDataTableSO<RcColorMaterialRow>
{
    private Dictionary<RcColorType, RcColorMaterialRow> lookup;

    protected override void OnTableChanged() => lookup = BuildLookup(r => r.ColorType);

    /// <summary>ColorType 으로 행 조회. 없으면 경고 로그를 남기고 null.</summary>
    public RcColorMaterialRow? FindByColorType(RcColorType colorType)
    {
        if (lookup == null) OnTableChanged();
        if (lookup.TryGetValue(colorType, out var row)) return row;
        Debug.LogWarning($"[RcColorMaterialTable] Row not found for ColorType: {colorType}");
        return null;
    }
}
