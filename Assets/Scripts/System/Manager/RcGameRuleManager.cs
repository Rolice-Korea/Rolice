using Engine;
using UnityEngine;

public class RcGameRuleManager : RcSingletonMono<RcGameRuleManager>
{
    private RcLevelRules currentRules;

    private int currentTurn;
    private float elapsedTime;
    private bool isTimerRunning;
    private bool isGameOver;
    private bool isInitialized;

    public bool IsGameOver    => isGameOver;
    public int  CurrentTurn   => currentTurn;
    public float ElapsedTime  => elapsedTime;
    public bool IsInitialized => isInitialized;

    public void Initialize(RcLevelRules rules)
    {
        if (rules == null)
        {
            Debug.LogError("[GameRuleManager] RcLevelRules가 null입니다!");
            return;
        }

        UnsubscribeEvents();

        currentRules    = rules;
        currentTurn     = 0;
        elapsedTime     = 0f;
        isTimerRunning  = false;
        isGameOver      = false;
        isInitialized   = true;

        SubscribeEvents();
    }

    public void Reset()
    {
        currentTurn    = 0;
        elapsedTime    = 0f;
        isTimerRunning = false;
        isGameOver     = false;
    }

    private void Update()
    {
        if (isTimerRunning)
            elapsedTime += Time.deltaTime;
    }

    public void IncrementTurn()
    {
        if (!isInitialized)
        {
            Debug.LogWarning("[GameRuleManager] 초기화되지 않았습니다!");
            return;
        }

        if (isGameOver) return;

        currentTurn++;
        RcGameEvents.Instance.Publish(RcGameEvent.TurnChanged, currentTurn);
    }

    /// <summary>현재 판의 별 개수. 클리어 1개, 이동 횟수 조건 +1개, 시간 조건 +1개. 조건 값은 RcStageDataTable이 가진다.</summary>
    public int CalculateStars()
    {
        var stage = RcGameContext.SelectedStage;
        int stars = 1;

        // 화면에 초 단위로 버려서 표시하므로 판정도 같은 값으로 한다.
        if (currentTurn <= stage.StarMove)      stars++;
        if ((int)elapsedTime <= stage.StarTime) stars++;

        return stars;
    }

    public void CheckWinCondition()
    {
        if (!isInitialized || isGameOver) return;

        if (RcLevelManager.Instance.CheckLevelComplete())
            HandleGameWin();
    }

    private void HandleGameWin()
    {
        isGameOver     = true;
        isTimerRunning = false;
        RcGameEvents.Instance.Publish(RcGameEvent.GameWin);
    }

    private void SubscribeEvents()
    {
        RcGameEvents.Instance.Subscribe(RcGameEvent.MoveStarted,   OnMoveStarted);
        RcGameEvents.Instance.Subscribe(RcGameEvent.MoveCompleted, OnMoveCompleted);
        RcGameEvents.Instance.Subscribe(RcGameEvent.LevelCompleted, OnLevelCompleted);
    }

    private void UnsubscribeEvents()
    {
        RcGameEvents.Instance.Unsubscribe(RcGameEvent.MoveStarted,   OnMoveStarted);
        RcGameEvents.Instance.Unsubscribe(RcGameEvent.MoveCompleted, OnMoveCompleted);
        RcGameEvents.Instance.Unsubscribe(RcGameEvent.LevelCompleted, OnLevelCompleted);
    }

    private void OnDestroy()
    {
        UnsubscribeEvents();
    }

    private void OnMoveStarted(Vector2Int pos)
    {
        if (!isInitialized || isGameOver) return;

        // 첫 이동 시 타이머 시작
        if (!isTimerRunning)
            isTimerRunning = true;

        IncrementTurn();
    }

    private void OnMoveCompleted(Vector2Int pos)
    {
        if (!isInitialized || isGameOver) return;
        CheckWinCondition();
    }

    private void OnLevelCompleted()
    {
        CheckWinCondition();
    }
}
