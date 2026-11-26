using Project.Core.HexGrid;

namespace Project.Core.TurnSystem
{
    public readonly struct PhaseExecutionResult
    {
        public readonly TurnPhase ExecutedPhase;
        public readonly bool RequiresCombatInterrupt;
        public readonly HexCoordinates CombatCoords;
        public readonly bool IsAmbush; // true: 야지 기습당함, false: 캠프 방어 요격

        public PhaseExecutionResult(
            TurnPhase executedPhase,
            bool requiresCombatInterrupt = false,
            HexCoordinates combatCoords = default,
            bool isAmbush = false)
        {
            ExecutedPhase = executedPhase;
            RequiresCombatInterrupt = requiresCombatInterrupt;
            CombatCoords = combatCoords;
            IsAmbush = isAmbush;
        }
    }

    public interface ITurnPhaseHandler
    {
        TurnPhase TargetPhase { get; }
        PhaseExecutionResult Execute(WorldTurnState state);
    }
}