using UnityEngine;
using Rolice;
using Rolice.System;

public class RcNormalTile : RcTileBase
{
    [SerializeField] private Renderer tileRenderer;
    [SerializeField] private Material clearedMaterial;

    private RcColorType color;

    public override void Construct(RcTileData tileData, Vector2Int pos)
    {
        base.Construct(tileData, pos);
        color = tileData.colorType;
        bClear = false;
        ApplyColorMaterial();
    }

    private void ApplyColorMaterial()
    {
        if (tileRenderer == null) return;
        if (RcDataTableManager.Instance == null) return;
        var mat = RcDataTableManager.ColorMaterialTable?.FindByColorType(color)?.TileMaterial;
        if (mat != null)
            tileRenderer.material = mat;
    }

    public override void OnCleared()
    {
        if (tileRenderer != null && clearedMaterial != null)
            tileRenderer.material = clearedMaterial;
    }

    public override void OnDiceEnter(RcDicePawn dice)
    {
        if (bClear) return;

        if (dice.GetBottomColor() == color)
        {
            Clear();

            if (RcDataTableManager.Instance != null)
            {
                var fxPrefab = RcDataTableManager.ColorMaterialTable?.FindByColorType(color)?.MatchEffect;
                if (fxPrefab != null)
                {
                    Instantiate(fxPrefab, transform.position, Quaternion.identity);
                }
            }
        }
    }
}
