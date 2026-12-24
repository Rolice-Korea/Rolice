#if UNITY_EDITOR || DEVELOPMENT_BUILD
using Cysharp.Threading.Tasks;
using IngameDebugConsole;
using Rolice.Define;
using Rolice.System;
using Rolice.System.Backend;
using Rolice.System.Economy;
using UnityEngine;
using Exception = System.Exception;

namespace Rolice.DebugTools
{
    /// <summary>
    /// 에디터 및 개발 빌드 전용 치트 명령어 모음.
    /// In-game Debug Console 에서 함수 이름으로 바로 호출하거나 코드에서 직접 호출할 수 있다.
    /// </summary>
    public static class RcCheatManager
    {
        private const string PackageConsolePrefabPath =
            "Packages/com.yasirkula.ingamedebugconsole/Plugins/IngameDebugConsole/IngameDebugConsole.prefab";

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void EnsureDebugConsole()
        {
            if (DebugLogManager.Instance != null) return;

            GameObject prefab = null;
            var devSettings = Resources.Load<RcDeveloperSettingsSO>("DeveloperSettings");
            if (devSettings != null)
                prefab = devSettings.debugConsolePrefab;

#if UNITY_EDITOR
            if (prefab == null)
                prefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>(PackageConsolePrefabPath);
#endif

            if (prefab == null)
            {
                Debug.LogWarning("[RcCheatManager] IngameDebugConsole 프리팹을 찾지 못해 콘솔을 생성하지 못했습니다.");
                return;
            }

            Object.Instantiate(prefab);
        }

        [ConsoleMethod("AddGold", "골드 지급 (기본 10000)")]
        public static void AddGold(int amount = 10000)
        {
            if (RcBackendServices.Economy == null)
            {
                Debug.LogWarning("[RcCheatManager] Economy 서비스가 아직 초기화되지 않았습니다.");
                return;
            }

            RcBackendServices.Economy.AddAsync(RcCurrencyType.Gold, amount).Forget();
        }

        // 콘솔은 C# 기본값 인자를 지원하지 않아, 생략용 오버로드를 따로 등록한다.

        [ConsoleMethod("AddGem", "보석 100개 지급")]
        public static void AddGem() => AddGem(100);

        [ConsoleMethod("AddGem", "보석 지급")]
        public static void AddGem(int amount) => AddGemAsync(amount).Forget();

        [ConsoleMethod("AddHeart", "하트 1개 추가 (최대치까지)")]
        public static void AddHeart() => AddHeart(1);

        [ConsoleMethod("AddHeart", "하트 추가 (최대치까지)")]
        public static void AddHeart(int amount) => AddHeartAsync(amount).Forget();

        [ConsoleMethod("RemoveHeart", "하트 1개 제거")]
        public static void RemoveHeart() => RemoveHeart(1);

        [ConsoleMethod("RemoveHeart", "하트 제거 (0개까지)")]
        public static void RemoveHeart(int amount) => RemoveHeartAsync(amount).Forget();

        [ConsoleMethod("ResetAdvertisement", "광고 초기화")]
        public static void ResetAdvertisement() => ResetAdvertisementAsync().Forget();

        private static async UniTaskVoid AddGemAsync(int amount)
        {
            if (!IsValidAmount(amount)) return;

            try
            {
                await RcBackendServices.Economy.AddAsync(RcCurrencyType.Gem, amount);
            }
            catch (Exception e)
            {
                Debug.LogError($"[RcCheatManager] 보석 지급 실패: {e.Message}");
            }
        }

        private static async UniTaskVoid AddHeartAsync(int amount)
        {
            if (!IsValidAmount(amount)) return;

            try
            {
                int added = await RcHeartManager.Instance.RefillAsync(amount);
                Debug.Log($"[RcCheatManager] 하트 +{added} → {RcHeartManager.Instance.Count}");
            }
            catch (Exception e)
            {
                Debug.LogError($"[RcCheatManager] 하트 추가 실패: {e.Message}");
            }
        }

        private static async UniTaskVoid RemoveHeartAsync(int amount)
        {
            if (!IsValidAmount(amount)) return;

            try
            {
                // 회복 타이머가 실제 소모와 똑같이 시작되도록 스테이지 진입과 같은 경로로 1개씩 뺀다.
                int removed = 0;
                while (removed < amount && await RcHeartManager.Instance.TrySpendAsync())
                    removed++;

                Debug.Log($"[RcCheatManager] 하트 -{removed} → {RcHeartManager.Instance.Count}");
            }
            catch (Exception e)
            {
                Debug.LogError($"[RcCheatManager] 하트 제거 실패: {e.Message}");
            }
        }

        private static async UniTaskVoid ResetAdvertisementAsync()
        {
            // ClearAsync는 비로그인 상태에서 조용히 끝나므로 여기서 먼저 알린다.
            if (!RcBackendServices.Auth.IsAuthenticated)
            {
                Debug.LogWarning("[RcCheatManager] 광고 이력 초기화 불가: 로그인되지 않음");
                return;
            }

            try
            {
                await RcBackendServices.AdReward.ClearAsync();
                RcPlayerState.Instance.NotifyChanged(); // HUD 광고 하이라이트 갱신
            }
            catch (Exception e)
            {
                Debug.LogError($"[RcCheatManager] 광고 이력 초기화 실패: {e.Message}");
            }
        }

        private static bool IsValidAmount(int amount)
        {
            if (amount > 0) return true;

            Debug.LogWarning("[RcCheatManager] 수량은 1 이상이어야 합니다.");
            return false;
        }
    }
}
#endif
