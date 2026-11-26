using System.Collections.Generic;

namespace Project.Core.HexGrid
{
    public static class MovementValidator
    {
        public static MovementFailureReason Validate(
            HexGridModel gridModel,
            HexPathfinder pathfinder,
            HexCoordinates startCoords,
            HexCoordinates targetCoords,
            in ExpeditionMovementContext context,
            List<HexCoordinates> outPathBuffer,
            out HexTileData startTile,
            out HexTileData targetTile)
        {
            startTile = default;
            targetTile = default;
            outPathBuffer.Clear();

            if (context.CurrentAP < context.CostAP)
                return MovementFailureReason.NotEnoughAP;

            if (startCoords == targetCoords)
                return MovementFailureReason.OutOfRange;

            if (!gridModel.TryGetTile(startCoords, out startTile) || !startTile.IsTraversable)
                return MovementFailureReason.InvalidStartTile;

            if (!gridModel.TryGetTile(targetCoords, out targetTile) || !targetTile.IsTraversable)
                return MovementFailureReason.TargetNotTraversable;

            bool isSupplyRoute = startTile.HasSupply && targetTile.HasSupply;
            int maxRange = isSupplyRoute ? context.MaxSupplyRange : context.MaxWildernessRange;

            bool hasPath = pathfinder.FindPath(
                startCoords,
                targetCoords,
                outPathBuffer,
                requireSupply: isSupplyRoute,
                targetFaction: context.Faction);

            if (!hasPath || outPathBuffer.Count == 0 || outPathBuffer.Count > maxRange)
            {
                outPathBuffer.Clear();
                return MovementFailureReason.OutOfRange;
            }

            return MovementFailureReason.None;
        }
    }
}