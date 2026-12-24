namespace Rolice.Define
{
    public enum RcCurrencyType
    {
        None  = 0,
        Gold  = 1,
        Gem   = 2,
        Heart = 3,
    }

    public static class RcCurrencyTypeExtensions
    {
        /// <summary>
        /// 저장 키 변환. int 값이 아닌 이름 문자열로 저장해 세이브 안전성 확보.
        /// </summary>
        public static string ToKey(this RcCurrencyType id) => id.ToString();
    }
}
