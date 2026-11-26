using System;
using System.Collections.Generic;

namespace Project.Core.HexGrid
{
    public sealed class ExpeditionMovementSystem
    {
        private readonly HexGridModel _gridModel;
        private readonly AmbushCalculator _ambushCalculator;
        private readonly HexPathfinder _pathfinder;

        public ExpeditionMovementSystem(HexGridModel gridModel, AmbushCalculator ambushCalculator)
        {
            _gridModel = gridModel ?? throw new ArgumentNullException(nameof(gridModel));
            _ambushCalculator = ambushCalculator ?? throw new ArgumentNullException(nameof(ambushCalculator));
            _pathfinder = new HexPathfinder(_gridModel);
        }

        public MovementExecutionResult TryMoveExpedition(
            HexCoordinates startCoords,
            HexCoordinates targetCoords,
            in ExpeditionMovementContext context,
            List<HexCoordinates> outPathBuffer)
        {
            var validationResult = MovementValidator.Validate(
                _gridModel, _pathfinder, startCoords, targetCoords, in context, outPathBuffer,
                out var startTile, out var targetTile);

            if (validationResult != MovementFailureReason.None)
            {
                return MovementExecutionResult.Fail(validationResult);
            }

            bool isSupplyRoute = startTile.HasSupply && targetTile.HasSupply;
            if (isSupplyRoute)
            {
                return MovementExecutionResult.Success(false, context.CostAP, 0, 0);
            }

            // 야지 이동 시 경로 중 미개척(안개) 타일 수만큼 기습 확률 누적
            int fogNodeCount = 0;
            for (int i = 0; i < outPathBuffer.Count; i++)
            {
                if (_gridModel.TryGetTile(outPathBuffer[i], out var stepTile) && !stepTile.IsExplored)
                {
                    fogNodeCount++;
                }
            }

            if (fogNodeCount > 0)
            {
                var (isAmbushed, chance, roll) = _ambushCalculator.CalculateAmbush(
                    fogNodeCount, context.AmbushChanceReduction);

                return MovementExecutionResult.Success(isAmbushed, context.CostAP, chance, roll);
            }

            return MovementExecutionResult.Success(false, context.CostAP, 0, 0);
        }
    }
}