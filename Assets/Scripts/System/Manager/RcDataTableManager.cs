using UnityEngine;
using Engine;

public class RcDataTableManager : RcSingletonMono<RcDataTableManager>
{
    [SerializeField] private RcColorMaterialTable colorMaterialTableRef;
    [SerializeField] private RcItemDataTable      itemDataTableRef;
    [SerializeField] private RcShopDataTable      shopDataTableRef;
    [SerializeField] private RcStageDataTable     stageDataTableRef;
    [SerializeField] private RcStickerDataTable   stickerDataTableRef;

    public static RcColorMaterialTable ColorMaterialTable => Instance.colorMaterialTableRef;
    public static RcItemDataTable      ItemDataTable      => Instance.itemDataTableRef;
    public static RcShopDataTable      ShopDataTable      => Instance.shopDataTableRef;
    public static RcStageDataTable     StageDataTable     => Instance.stageDataTableRef;
    public static RcStickerDataTable   StickerDataTable   => Instance.stickerDataTableRef;
}
