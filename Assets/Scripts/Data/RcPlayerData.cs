using System;
using System.Collections.Generic;

namespace Rolice.Data
{
    [Serializable]
    public class RcPlayerData
    {
        public int  Version           = 1;
        public uint SelectedStickerId = 0;

        // --- 재화 ---
        // JsonUtility는 Dictionary 직렬화 불가 → parallel list 패턴 사용
        public List<string> CurrencyKeys   = new();
        public List<int>    CurrencyValues = new();

        // --- 보유 아이템 ---
        // JsonUtility는 HashSet 직렬화 불가 → List로 저장 후 캐시에서 HashSet 복원
        public List<string> OwnedItemsList = new();

        [NonSerialized]
        private Dictionary<string, int> currencyCache;

        [NonSerialized]
        private HashSet<string> ownedItemsCache;

        // ─── 재화 접근 ─────────────────────────────────────────────────────

        public int GetCurrency(string key)
        {
            EnsureCurrencyCache();
            return currencyCache.TryGetValue(key, out int value) ? value : 0;
        }

        public void SetCurrency(string key, int value)
        {
            EnsureCurrencyCache();

            currencyCache[key] = value;

            // parallel list 동기화
            int idx = CurrencyKeys.IndexOf(key);
            if (idx >= 0)
            {
                CurrencyValues[idx] = value;
            }
            else
            {
                CurrencyKeys.Add(key);
                CurrencyValues.Add(value);
            }
        }

        // ─── 아이템 접근 ────────────────────────────────────────────────────

        public bool HasOwnedItem(string itemId)
        {
            EnsureOwnedItemsCache();
            return ownedItemsCache.Contains(itemId);
        }

        public void AddOwnedItem(string itemId)
        {
            EnsureOwnedItemsCache();

            if (ownedItemsCache.Add(itemId))
                OwnedItemsList.Add(itemId);
        }

        /// <summary>재화와 보유 아이템 사본을 비운다. 서버 값을 반영하기 전에 옛 값을 없앨 때 쓴다.</summary>
        public void ClearItems()
        {
            CurrencyKeys.Clear();
            CurrencyValues.Clear();
            OwnedItemsList.Clear();
            RebuildCache();
        }

        /// <summary>장착한 스티커를 보유하고 있지 않으면 장착을 해제한다.</summary>
        public void UnequipUnownedSticker()
        {
            if (!HasOwnedItem(SelectedStickerId.ToString()))
                SelectedStickerId = 0;
        }

        // ─── 캐시 관리 ──────────────────────────────────────────────────────

        public void RebuildCache()
        {
            currencyCache = new Dictionary<string, int>(CurrencyKeys.Count);
            for (int i = 0; i < CurrencyKeys.Count && i < CurrencyValues.Count; i++)
                currencyCache[CurrencyKeys[i]] = CurrencyValues[i];

            ownedItemsCache = new HashSet<string>(OwnedItemsList);
        }

        private void EnsureCurrencyCache()
        {
            if (currencyCache == null)
                RebuildCache();
        }

        private void EnsureOwnedItemsCache()
        {
            if (ownedItemsCache == null)
                RebuildCache();
        }

        public static RcPlayerData CreateNew()
        {
            return new RcPlayerData
            {
                Version        = 1,
                CurrencyKeys   = new List<string>(),
                CurrencyValues = new List<int>(),
                OwnedItemsList = new List<string>(),
            };
        }
    }
}
