using System;
using System.Collections.Generic;
using Rolice;
using UnityEngine;

/// <summary>
/// 스테이지 한 종의 맵 크기, 별 조건, 보상.
/// </summary>
[Serializable]
public struct RcStageDataRow
{
    [RcColumn(100f)] public string Comment;     // 설명용. 게임 코드에서 읽지 않는다.
    [RcColumn(100f)] public uint   Id;
    [RcColumn(100f)] public int    RowCount;    // 행 수 (z 방향 칸 수)
    [RcColumn(100f)] public int    ColumnCount; // 열 수 (x 방향 칸 수)
    [RcColumn(80f)]  public int    StarMove;    // 이 횟수 이하로 클리어하면 별 +1
    [RcColumn(80f)]  public int    StarTime;    // 이 시간(초) 이하로 클리어하면 별 +1
    [RcColumn(80f)]  public int    StarGold;    // 별 1개당 지급하는 골드
}

/// <summary>
/// 스테이지 데이터 테이블. Id → RcStageDataRow. 행 순서가 로비 표시 순서다.
/// </summary>
[CreateAssetMenu(fileName = "NewStageDataTable", menuName = "Rolice/Stage Data Table")]
public class RcStageDataTable : RcDataTableSO<RcStageDataRow>
{
    private Dictionary<uint, RcStageDataRow> lookup;

    protected override void OnTableChanged() => lookup = BuildLookup(r => r.Id);

    /// <summary>Id로 행 조회. 없으면 null.</summary>
    public RcStageDataRow? FindById(uint id)
    {
        if (lookup == null) OnTableChanged();
        return lookup.TryGetValue(id, out var row) ? row : null;
    }
}
