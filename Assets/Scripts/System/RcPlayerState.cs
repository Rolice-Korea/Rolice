using System;
using Cysharp.Threading.Tasks;
using Engine;
using Rolice.Data;
using Rolice.Define;
using Rolice.System.Backend;
using UnityEngine;

namespace Rolice.System
{
    public class RcPlayerState : RcSingleton<RcPlayerState>, IPlayerDataCache
    {
        private const string CloudKey = "player_data";

        private readonly RcJsonSaveSystem _localSave = new RcJsonSaveSystem();
        private RcPlayerData              _data;

        public RcPlayerData Data => _data ??= _localSave.Load();

        public bool IsSynced { get; private set; }

        /// <summary>재화 잔액이 바뀌면 바뀐 재화 종류를 알린다.</summary>
        public event Action<RcCurrencyType> OnCurrencyChanged;

        // 클라우드 → 로컬 동기화. 실패 시 예외.
        public async UniTask SyncFromCloudAsync()
        {
            await RcBackendServices.Auth.EnsureAuthAsync();

            string json = await RcBackendServices.CloudSync.LoadAsync(CloudKey);

            if (json != null)
            {
                _data = JsonUtility.FromJson<RcPlayerData>(json);
                _data?.RebuildCache();
            }
            else
            {
                // 최초 가입: 새 데이터로 초기화 후 서버에 업로드
                _data = RcPlayerData.CreateNew();
                await RcBackendServices.CloudSync.SaveAsync(CloudKey, JsonUtility.ToJson(_data));
            }

            // player_data에 든 재화·아이템 사본은 옛 값일 수 있어 비우고 서버 값으로 채운다.
            _data.ClearItems();
            await RcBackendServices.Economy.SyncFromCloudAsync();
            _data.UnequipUnownedSticker();

            _localSave.Save(_data);
            IsSynced = true;

            // 서버에 없어 0이 된 재화도 화면에 반영되도록 모두 알린다.
            OnCurrencyChanged?.Invoke(RcCurrencyType.Gold);
            OnCurrencyChanged?.Invoke(RcCurrencyType.Gem);
            OnCurrencyChanged?.Invoke(RcCurrencyType.Heart);
        }

        // 로컬 캐시에만 저장 (읽기 캐시 갱신용)
        public void SaveLocal() => _localSave.Save(Data);

        // 장착 스티커 등 player_data를 클라우드에 저장. 실패 시 예외.
        public async UniTask SaveToCloudAsync()
        {
            await RcBackendServices.Auth.EnsureAuthAsync();
            await RcBackendServices.CloudSync.SaveAsync(CloudKey, JsonUtility.ToJson(Data));
        }

        // ─── IPlayerDataCache ────────────────────────────────────────────────

        public int GetCurrency(string key) => Data.GetCurrency(key);

        public void SetCurrency(string key, int value)
        {
            Data.SetCurrency(key, value);
            SaveLocal();

            if (RcCurrencyTypeExtensions.TryParseKey(key, out var type))
                OnCurrencyChanged?.Invoke(type);
        }

        public bool HasOwnedItem(string itemId) => Data.HasOwnedItem(itemId);

        public void AddOwnedItem(string itemId)
        {
            Data.AddOwnedItem(itemId);
            SaveLocal();
        }
    }
}
