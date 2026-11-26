using System;
using System.Collections.Generic;
using Project.Core.Common;

namespace Project.Core.HexGrid
{
    public sealed class HexPathfinder
    {
        private readonly HexGridModel _gridModel;
        private readonly PriorityQueue<HexCoordinates, int> _frontier;
        private readonly Dictionary<HexCoordinates, int> _costSoFar;
        private readonly Dictionary<HexCoordinates, HexCoordinates> _cameFrom;

        public HexPathfinder(HexGridModel gridModel, int initialCapacity = 256)
        {
            _gridModel = gridModel ?? throw new ArgumentNullException(nameof(gridModel));
            _frontier = new PriorityQueue<HexCoordinates, int>(initialCapacity);
            _costSoFar = new Dictionary<HexCoordinates, int>(initialCapacity);
            _cameFrom = new Dictionary<HexCoordinates, HexCoordinates>(initialCapacity);
        }

        /// <summary>
        /// A* 최단 경로를 계산하여 outPathBuffer에 채웁니다. (출발지 제외, 목적지 포함)
        /// 경로가 없으면 false를 반환합니다.
        /// </summary>
        public bool FindPath(
            HexCoordinates start,
            HexCoordinates target,
            List<HexCoordinates> outPathBuffer,
            bool requireSupply = false,
            Faction targetFaction = Faction.DemonKing)
        {
            if (outPathBuffer == null) throw new ArgumentNullException(nameof(outPathBuffer));
            outPathBuffer.Clear();

            if (start == target) return true;

            if (!_gridModel.TryGetTile(target, out var targetTile) || !targetTile.IsTraversable)
                return false;

            if (requireSupply && (!targetTile.HasSupply || targetTile.Owner != targetFaction))
                return false;

            _frontier.Clear();
            _costSoFar.Clear();
            _cameFrom.Clear();

            _frontier.Enqueue(start, 0);
            _costSoFar[start] = 0;

            while (_frontier.Count > 0)
            {
                var current = _frontier.Dequeue();

                if (current == target)
                {
                    ReconstructPath(start, target, outPathBuffer);
                    return true;
                }

                int newCost = _costSoFar[current] + 1;

                for (int i = 0; i < 6; i++)
                {
                    var next = current.GetNeighbor(i);

                    if (!_gridModel.TryGetTile(next, out var nextTile))
                        continue;

                    // 안개(Fog of War) 타일은 지형 정보 누수 방지를 위해 통과 가능으로 간주
                    bool isTraversableToPlayer = nextTile.IsExplored ? nextTile.IsTraversable : true;
                    if (!isTraversableToPlayer)
                        continue;

                    if (requireSupply && (!nextTile.HasSupply || nextTile.Owner != targetFaction))
                        continue;

                    if (!_costSoFar.TryGetValue(next, out int currentCost) || newCost < currentCost)
                    {
                        _costSoFar[next] = newCost;
                        _cameFrom[next] = current;

                        int priority = newCost + next.DistanceTo(target);
                        _frontier.Enqueue(next, priority);
                    }
                }
            }

            return false;
        }

        private void ReconstructPath(
            HexCoordinates start,
            HexCoordinates target,
            List<HexCoordinates> outPathBuffer)
        {
            var current = target;
            while (current != start)
            {
                outPathBuffer.Add(current);
                current = _cameFrom[current];
            }

            outPathBuffer.Reverse();
        }
    }
}