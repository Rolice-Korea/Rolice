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

    public bool TryGetFaceMaterial(RcColorType colorType, out Material material)
    {
        material = null;
        if (lookup == null) OnTableChanged();
        if (!lookup.TryGetValue(colorType, out var row)) return false;
        material = row.FaceMaterial;
        return material != null;
    }

    public Material GetFaceMaterial(RcColorType colorType)
    {
        if (TryGetFaceMaterial(colorType, out var mat)) return mat;
        Debug.LogWarning($"[RcColorMaterialTable] FaceMaterial not found for ColorType: {colorType}");
        return null;
    }

    public Material GetTileMaterial(RcColorType colorType)
    {
        if (lookup == null) OnTableChanged();
        if (lookup.TryGetValue(colorType, out var row) && row.TileMaterial != null)
            return row.TileMaterial;
        Debug.LogWarning($"[RcColorMaterialTable] TileMaterial not found for ColorType: {colorType}");
        return null;
    }

    public GameObject GetMatchEffect(RcColorType colorType)
    {
        if (lookup == null) OnTableChanged();
        if (lookup.TryGetValue(colorType, out var row) && row.MatchEffect != null)
            return row.MatchEffect;
        Debug.LogWarning($"[RcColorMaterialTable] MatchEffect not found for ColorType: {colorType}");
        return null;
    }
}
