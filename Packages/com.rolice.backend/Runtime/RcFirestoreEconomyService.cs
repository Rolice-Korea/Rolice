using System;
using System.Collections.Generic;
using Cysharp.Threading.Tasks;
using Firebase.Auth;
using Firebase.Firestore;
using UnityEngine;

namespace Rolice.System.Backend
{
    /// <summary>
    /// Firestore 기반 서버 권위 이코노미.
    ///
    /// Firestore 경로 (RcItemType 하나 = 문서 하나):
    ///   users/{uid}/item/Currency → { "Gold": N, "Gem": N, "Heart": N }
    ///   users/{uid}/item/Sticker  → { "Owned": [itemId, ...] }
    ///
    /// 쓰기는 서버에 먼저 반영, 성공 후 로컬 캐시(IPlayerDataCache) 갱신.
    /// 읽기는 로컬 캐시에서 즉시 반환.
    /// </summary>
    public sealed class RcFirestoreEconomyService : IEconomyService
    {
        // Currency 문서는 하트 회복 서비스와 함께 쓴다.
        internal const string ItemSubcol     = "item";
        internal const string CurrencyDocKey = "Currency";

        private const string CollectionName = "users";
        private const string StickerDocKey  = "Sticker";
        private const string OwnedField     = "Owned";

        private readonly IPlayerDataCache _cache;

        private FirebaseFirestore Db  => FirebaseFirestore.DefaultInstance;
        private string            Uid => FirebaseAuth.DefaultInstance.CurrentUser?.UserId;

        public RcFirestoreEconomyService(IPlayerDataCache cache)
        {
            _cache = cache;
        }

        // ─── 재화 ────────────────────────────────────────────────────────────

        public int GetBalance(string currencyKey)
            => _cache.GetCurrency(currencyKey);

        public async UniTask AddAsync(string currencyKey, int amount)
        {
            if (amount <= 0) throw new ArgumentOutOfRangeException(nameof(amount), "amount는 양수여야 합니다.");

            await ItemDocRef(CurrencyDocKey).SetAsync(
                new Dictionary<string, object> { { currencyKey, FieldValue.Increment(amount) } },
                SetOptions.MergeAll
            );

            _cache.SetCurrency(currencyKey, _cache.GetCurrency(currencyKey) + amount);

            Debug.Log($"[Economy] 추가 완료: {currencyKey} +{amount}");
        }

        public async UniTask<bool> SpendAsync(string currencyKey, int amount)
        {
            if (amount <= 0) throw new ArgumentOutOfRangeException(nameof(amount), "amount는 양수여야 합니다.");

            var  docRef       = ItemDocRef(CurrencyDocKey);
            bool insufficient = false;
            int  newBalance   = 0;

            await Db.RunTransactionAsync(async transaction =>
            {
                // 충돌로 재시도될 때 이전 시도의 결과가 남지 않게 한다.
                insufficient = false;

                var  snapshot = await transaction.GetSnapshotAsync(docRef);
                long balance  = snapshot.TryGetValue(currencyKey, out long b) ? b : 0;

                if (balance < amount) { insufficient = true; return; }

                newBalance = (int)(balance - amount);
                transaction.Update(docRef, new Dictionary<string, object>
                {
                    { currencyKey, FieldValue.Increment(-amount) }
                });
            });

            if (insufficient) return false;

            _cache.SetCurrency(currencyKey, newBalance);

            Debug.Log($"[Economy] 차감 완료: {currencyKey} -{amount} → {newBalance}");
            return true;
        }

        // ─── 아이템 ──────────────────────────────────────────────────────────

        public bool HasItem(string itemId)
            => _cache.HasOwnedItem(itemId);

        public async UniTask AddItemAsync(string itemId)
        {
            // 재화가 아닌 아이템은 현재 스티커뿐이다.
            await ItemDocRef(StickerDocKey).SetAsync(
                new Dictionary<string, object> { { OwnedField, FieldValue.ArrayUnion(long.Parse(itemId)) } },
                SetOptions.MergeAll
            );

            _cache.AddOwnedItem(itemId);

            Debug.Log($"[Economy] 아이템 추가 완료: {itemId}");
        }

        // ─── 스타트업 동기화 ─────────────────────────────────────────────────

        public async UniTask SyncFromCloudAsync()
        {
            var (currencySnap, stickerSnap) = await UniTask.WhenAll(
                ItemDocRef(CurrencyDocKey).GetSnapshotAsync().AsUniTask(),
                ItemDocRef(StickerDocKey).GetSnapshotAsync().AsUniTask()
            );

            if (currencySnap.Exists)
            {
                foreach (var field in currencySnap.ToDictionary())
                    if (field.Value is long balance)
                        _cache.SetCurrency(field.Key, (int)balance);
            }

            if (stickerSnap.TryGetValue(OwnedField, out List<long> ownedIds))
            {
                foreach (long itemId in ownedIds)
                    _cache.AddOwnedItem(itemId.ToString());
            }

            Debug.Log("[Economy] 클라우드 동기화 완료");
        }

        // ─── 헬퍼 ────────────────────────────────────────────────────────────

        private DocumentReference ItemDocRef(string docKey)
            => Db.Collection(CollectionName).Document(Uid)
                 .Collection(ItemSubcol).Document(docKey);
    }
}
