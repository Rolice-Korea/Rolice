using Engine;
using Engine.UI;

public class RcGameFlowManager : RcSingletonMono<RcGameFlowManager>
{
    private const string LobbySceneName = "LobbyScene";
    private const string MainSceneName = "MainScene";

    private void Awake()
    {
        InitializeSingleton();
    }

    public void StartStage(uint stageId)
    {
        if (RcSceneLoader.Instance.IsLoading) return;

        RcUIManager.Instance.CloseAll();
        RcGameContext.SelectStage(stageId);
        RcSceneLoader.Instance.LoadScene(MainSceneName, OnBeforeSceneActivate);
    }

    public void RetryStage()
    {
        if (RcSceneLoader.Instance.IsLoading) return;

        RcUIManager.Instance.CloseAll();
        RcSceneLoader.Instance.LoadScene(MainSceneName, OnBeforeSceneActivate);
    }

    public void GoToLobby()
    {
        if (RcSceneLoader.Instance.IsLoading) return;

        RcUIManager.Instance.CloseAll();
        RcSceneLoader.Instance.LoadScene(LobbySceneName, OnBeforeSceneActivate);
    }

    private void OnBeforeSceneActivate()
    {
        RcUIManager.Instance.DeactivateAll();
    }
}
