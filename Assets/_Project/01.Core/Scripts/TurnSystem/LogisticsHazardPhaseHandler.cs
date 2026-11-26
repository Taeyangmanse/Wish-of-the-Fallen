using System;
using Project.Core.HexGrid;
using Project.Core.Common;

namespace Project.Core.TurnSystem
{
    /// <summary>
    /// 1단계: 보급로 안전 검사 & 환경 위험 판정 (기존 SupplyLineSystem 연동)
    /// </summary>
    public sealed class LogisticsHazardPhaseHandler : ITurnPhaseHandler
    {
        private readonly HexGridModel _gridModel;
        private readonly SupplyLineSystem _supplyLineSystem;

        public TurnPhase TargetPhase => TurnPhase.Step1_LogisticsHazard;

        public LogisticsHazardPhaseHandler(HexGridModel gridModel, SupplyLineSystem supplyLineSystem)
        {
            _gridModel = gridModel ?? throw new ArgumentNullException(nameof(gridModel));
            _supplyLineSystem = supplyLineSystem ?? throw new ArgumentNullException(nameof(supplyLineSystem));
        }

        public PhaseExecutionResult Execute(WorldTurnState state)
        {
            // 세계 변혁 소원("세상이 썩지 않게 하소서") 미적용 시에만 오물 잡식귀/부패 판정 수행
            if (!state.IsRotPurged)
            {
                // TODO: 추후 오물 잡식귀 발호 및 제국군 보급선 차단 주사위 판정 로직 삽입
            }

            // 마계 본성(HQ) 기준 전체 보급망 재계산 및 변경 타일 일괄 통지
            _supplyLineSystem.RecalculateSupplyLines(state.HqCoordinates, Faction.DemonKing);
            _gridModel.FlushDirtyTiles();

            return new PhaseExecutionResult(TargetPhase);
        }
    }
}