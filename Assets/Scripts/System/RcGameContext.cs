/// <summary>
/// 씬 사이에 전달하는 게임 시작 정보. 로비에서 고른 스테이지를 게임 씬이 읽는다.
/// </summary>
public static class RcGameContext
{
    private static uint selectedStageId;

    /// <summary>선택한 스테이지. 선택 없이 게임 씬을 바로 실행하면 테이블의 첫 스테이지.</summary>
    public static RcStageDataRow SelectedStage
    {
        get
        {
            var table = RcDataTableManager.StageDataTable;
            return table.FindById(selectedStageId) ?? table.Rows[0];
        }
    }

    public static void SelectStage(uint stageId) => selectedStageId = stageId;
}
