using UnityEngine;
using Engine;

public class RcDataTableManager : RcSingletonMono<RcDataTableManager>
{
    [SerializeField] private RcColorMaterialTable colorMaterialTableRef;
    [SerializeField] private RcShopDataTable      shopDataTableRef;
    [SerializeField] private RcStickerTable       stickerTableRef;

    public static RcColorMaterialTable ColorMaterialTable => Instance.colorMaterialTableRef;
    public static RcShopDataTable      ShopDataTable      => Instance.shopDataTableRef;
    public static RcStickerTable       StickerTable       => Instance.stickerTableRef;
}
