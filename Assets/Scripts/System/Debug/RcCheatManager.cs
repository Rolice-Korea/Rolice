#if UNITY_EDITOR || DEVELOPMENT_BUILD
using Cysharp.Threading.Tasks;
using IngameDebugConsole;
using Rolice.Define;
using Rolice.System;
using Rolice.System.Backend;
using Rolice.System.Economy;
using UnityEngine;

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

            RcBackendServices.Economy.AddAsync(RcCurrencyId.Gold, amount).Forget();
        }
    }
}
#endif
