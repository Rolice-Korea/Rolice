namespace Rolice
{
    public enum RcColorType
    {
        None = 0,
        White,
        Magenta,
        Yellow,
        Green,
        Cyan,
        Grey,
        Max
    }

    /// <summary>
    /// 주사위 면 방향. X → Y → Z 축 순서, 각 축은 + → - 순서.
    /// 값이 InitialDiceFaces / faceToSlot 등 6칸 배열의 인덱스로 직렬화되므로 순서 변경 금지.
    /// 반대면 = (int)dir ^ 1, 축 = (int)dir >> 1 (0=X, 1=Y, 2=Z).
    /// </summary>
    public enum RcDiceDirectionType
    {
        PlusX  = 0, // Right  (Vector3.right)
        MinusX = 1, // Left   (Vector3.left)
        PlusY  = 2, // Top    (Vector3.up)
        MinusY = 3, // Bottom (Vector3.down)
        PlusZ  = 4, // Front  (Vector3.forward)
        MinusZ = 5, // Back   (Vector3.back)
        Max
    }

    public enum RcScreenMode
    {
        Landscape = 0,
        Portrait  = 1,
    }

    public enum RcShopTabType
    {
        Sticker  = 0,
        Currency = 1,
    }

    public enum RcItemType
    {
        None     = 0,
        Currency = 1,
        Sticker  = 2,
    }

    /// <summary>
    /// 메인 상점 상품의 결제 방식.
    /// </summary>
    public enum RcShopCostType
    {
        None          = 0, // 무료
        Gold          = 1,
        Gem           = 2,
        Advertisement = 3,
    }
}
