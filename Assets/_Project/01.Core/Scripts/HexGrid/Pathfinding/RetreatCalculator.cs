using System;
using System.Collections.Generic;
using Project.Core.Common;

namespace Project.Core.HexGrid
{
    public enum RetreatFailureReason
    {
        None,
        InvalidStartNode,
        CompletelySurrounded,
        NoReachableNode
    }

    public sealed class RetreatCalculator
    {
        private readonly Queue<(HexCoordinates Coords, int Distance)> _bfsQueue;
        private readonly HashSet<HexCoordinates> _visited;

        private readonly List<HexCoordinates> _optimalCandidates;
        private readonly List<HexCoordinates> _dangerCandidates;
        private readonly List<HexCoordinates> _fallbackCandidates;

        public RetreatCalculator(int initialCapacity = 64)
        {
            _bfsQueue = new Queue<(HexCoordinates, int)>(initialCapacity);
            _visited = new HashSet<HexCoordinates>(initialCapacity);
            _optimalCandidates = new List<HexCoordinates>(initialCapacity);
            _dangerCandidates = new List<HexCoordinates>(initialCapacity);
            _fallbackCandidates = new List<HexCoordinates>(initialCapacity);
        }

        public bool TryCalculateRetreat(
            HexCoordinates startCoords,
            Faction retreatingFaction,
            IReadOnlyDictionary<HexCoordinates, HexTileData> grid, // HexNode -> HexTileData 변경
            Random rng,
            out HexCoordinates destination,
            out RetreatFailureReason failureReason,
            int minDistance = 3,
            int maxDistance = 4)
        {
            destination = startCoords;
            failureReason = RetreatFailureReason.None;

            if (grid == null) throw new ArgumentNullException(nameof(grid));
            if (rng == null) throw new ArgumentNullException(nameof(rng));
            if (minDistance < 1 || maxDistance < minDistance)
                throw new ArgumentException($"유효하지 않은 거리: min={minDistance}, max={maxDistance}");

            // 1. 출발 노드 유효성 검사
            if (!grid.TryGetValue(startCoords, out var startTile))
            {
                failureReason = RetreatFailureReason.InvalidStartNode;
                return false;
            }

            // 2. 인접 6방향 퇴각로 1차 검사 (IsTraversable 플래그 사용)
            bool hasImmediateExit = false;
            for (int i = 0; i < 6; i++)
            {
                if (grid.TryGetValue(startCoords.GetNeighbor(i), out var neighborTile) && neighborTile.IsTraversable)
                {
                    hasImmediateExit = true;
                    break;
                }
            }

            if (!hasImmediateExit)
            {
                failureReason = RetreatFailureReason.CompletelySurrounded;
                return false;
            }

            // 3. 컬렉션 초기화
            _bfsQueue.Clear();
            _visited.Clear();
            _optimalCandidates.Clear();
            _dangerCandidates.Clear();
            _fallbackCandidates.Clear();

            _bfsQueue.Enqueue((startCoords, 0));
            _visited.Add(startCoords);

            // 4. BFS 경로 탐색
            while (_bfsQueue.Count > 0)
            {
                var (currentCoords, currentDist) = _bfsQueue.Dequeue();

                if (currentDist > 0 && grid.TryGetValue(currentCoords, out var currentTile))
                {
                    if (currentDist >= minDistance)
                    {
                        // 기존 CurrentFaction, IsSupplyConnected -> Owner, HasSupply 사용
                        if (currentTile.Owner == retreatingFaction && currentTile.HasSupply)
                            _optimalCandidates.Add(currentCoords);
                        else
                            _dangerCandidates.Add(currentCoords);
                    }
                    else if (currentDist > 0)
                    {
                        _fallbackCandidates.Add(currentCoords);
                    }
                }

                if (currentDist >= maxDistance) continue;

                for (int i = 0; i < 6; i++)
                {
                    var neighborCoords = currentCoords.GetNeighbor(i);

                    // 클래스 메서드 호출 없이 구조체의 IsTraversable 즉시 검사
                    if (grid.TryGetValue(neighborCoords, out var neighborTile) &&
                        neighborTile.IsTraversable &&
                        _visited.Add(neighborCoords))
                    {
                        _bfsQueue.Enqueue((neighborCoords, currentDist + 1));
                    }
                }
            }

            // 5. 결과 선택
            if (_optimalCandidates.Count > 0)
            {
                destination = _optimalCandidates[rng.Next(_optimalCandidates.Count)];
                return true;
            }
            if (_dangerCandidates.Count > 0)
            {
                destination = _dangerCandidates[rng.Next(_dangerCandidates.Count)];
                return true;
            }
            if (_fallbackCandidates.Count > 0)
            {
                destination = _fallbackCandidates[rng.Next(_fallbackCandidates.Count)];
                return true;
            }

            failureReason = RetreatFailureReason.NoReachableNode;
            return false;
        }
    }
}