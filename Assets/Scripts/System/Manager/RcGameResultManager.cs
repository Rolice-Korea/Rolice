using System;
using System.Collections;
using Cysharp.Threading.Tasks;
using DG.Tweening;
using Engine;
using Engine.UI;
using Rolice.Define;
using Rolice.Particle;
using Rolice.System.Backend;
using Rolice.System.Economy;
using Rolice.UI;
using UnityEngine;

public class RcGameResultManager : RcSingletonMono<RcGameResultManager>
{
    [Header("Victory Effect")]
    [SerializeField] private RcParticleEffect victoryEffectPrefab;
    [SerializeField] private float effectYOffset = 0.5f;

    [Header("Camera Zoom")]
    [SerializeField] private float zoomOutAmount = 0.5f;
    [SerializeField] private float zoomDuration  = 0.8f;

    private float originalCameraSize;
    private Tween cameraZoomTween;

    private void Awake()
    {
        InitializeSingleton();
    }

    public void Initialize()
    {
        var cam = Camera.main;
        if (cam != null)
            originalCameraSize = cam.orthographicSize;

        UnsubscribeEvents();
        SubscribeEvents();
    }

    private void OnDestroy()
    {
        ResetCamera();
        UnsubscribeEvents();
    }

    private void SubscribeEvents()
    {
        RcGameEvents.Instance.Subscribe(RcGameEvent.GameWin, OnGameWin);
    }

    private void UnsubscribeEvents()
    {
        RcGameEvents.Instance.Unsubscribe(RcGameEvent.GameWin, OnGameWin);
    }

    private void OnGameWin()
    {
        // 연출 중에 나가도 보상을 잃지 않도록 승리 즉시 지급한다.
        GrantClearRewardAsync(RcGameRuleManager.Instance.CalculateStars()).Forget();
        StartCoroutine(VictorySequence());
    }

    /// <summary>별 1개당 스테이지의 StarGold만큼 골드를 지급한다. 결과창은 지급 완료를 기다리지 않는다.</summary>
    private static async UniTaskVoid GrantClearRewardAsync(int starCount)
    {
        try
        {
            await RcBackendServices.Economy.AddAsync(RcCurrencyType.Gold, CalculateRewardGold(starCount));
        }
        catch (Exception e)
        {
            Debug.LogError($"[RcGameResultManager] 클리어 보상 지급 실패: {e.Message}");
        }
    }

    private static int CalculateRewardGold(int starCount) => starCount * RcGameContext.SelectedStage.StarGold;

    private IEnumerator VictorySequence()
    {
        yield return new WaitForSeconds(0.3f);

        bool flashDone = false;
        var  dice      = FindAnyObjectByType<RcDicePawn>();

        if (dice != null)
            dice.FlashEmission(() => flashDone = true);
        else
            flashDone = true;

        bool effectDone = victoryEffectPrefab == null;

        if (victoryEffectPrefab != null && dice != null)
        {
            var pos    = dice.transform.position + Vector3.up * effectYOffset;
            var effect = Instantiate(victoryEffectPrefab, pos, Quaternion.identity);
            effect.OnCompleted += () =>
            {
                effectDone = true;
                Destroy(effect.gameObject);
            };
            effect.PlayAsync().Forget();
        }

        yield return new WaitUntil(() => flashDone && effectDone);

        ShowVictoryResult();
    }

    private void ShowVictoryResult()
    {
        int   moveCount   = RcGameRuleManager.Instance.CurrentTurn;
        float elapsedTime = RcGameRuleManager.Instance.ElapsedTime;
        int   starCount   = RcGameRuleManager.Instance.CalculateStars();

        ShowResultPanel(moveCount, elapsedTime, starCount);
    }

    private void PlayCameraZoomOut(System.Action onComplete = null)
    {
        var cam = Camera.main;
        if (cam == null || !cam.orthographic)
        {
            onComplete?.Invoke();
            return;
        }

        cameraZoomTween?.Kill();
        cameraZoomTween = DOTween.To(
            () => cam.orthographicSize,
            x => cam.orthographicSize = x,
            originalCameraSize + zoomOutAmount,
            zoomDuration
        ).SetEase(Ease.OutSine)
         .OnComplete(() => onComplete?.Invoke());
    }

    private void ResetCamera()
    {
        cameraZoomTween?.Kill();
        var cam = Camera.main;
        if (cam != null && cam.orthographic)
            cam.orthographicSize = originalCameraSize;
    }

    private void ShowResultPanel(int moveCount, float elapsedTime, int starCount)
    {
        var data = new RcGameResultData
        {
            IsVictory    = true,
            MoveCount    = moveCount,
            ElapsedTime  = elapsedTime,
            StarCount    = starCount,
            RewardGold   = CalculateRewardGold(starCount),
            HasNextStage = false
        };

        RcUIManager.Instance.Open<RcGameResultPanel, RcGameResultData>(data);
    }
}
