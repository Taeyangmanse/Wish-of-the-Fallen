using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using Project.Core.Common;

namespace Project.Core.HexGrid
{
    public sealed class HexGridModel
    {
        private readonly Dictionary<HexCoordinates, HexTileData> _tiles;
        private readonly IReadOnlyDictionary<HexCoordinates, HexTileData> _readOnlyTiles;

        // 더티 체킹용 사전 할당 컬렉션 (중복 방지 + 무할당 순회)
        private readonly HashSet<HexCoordinates> _dirtySet;
        private readonly List<HexCoordinates> _dirtyList;

        // 뷰 계층에서 구독할 일괄 갱신 이벤트 (IReadOnlyList로 노출)
        public event Action<IReadOnlyList<HexCoordinates>> OnTilesBatchUpdated;

        public HexGridModel(int initialCapacity = 1024, int dirtyBufferCapacity = 256)
        {
            _tiles = new Dictionary<HexCoordinates, HexTileData>(initialCapacity);
            _readOnlyTiles = _tiles;
            _dirtySet = new HashSet<HexCoordinates>(dirtyBufferCapacity);
            _dirtyList = new List<HexCoordinates>(dirtyBufferCapacity);
        }

        public IReadOnlyDictionary<HexCoordinates, HexTileData> Tiles => _readOnlyTiles;

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private void MarkDirty(HexCoordinates coords)
        {
            // 동일 틱 내에 소유권과 보급선이 동시에 바뀌어도 리스트에는 1회만 등록
            if (_dirtySet.Add(coords))
            {
                _dirtyList.Add(coords);
            }
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void AddTile(HexTileData tile)
        {
            _tiles[tile.Coordinates] = tile;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool TryGetTile(HexCoordinates coords, out HexTileData tile)
        {
            return _tiles.TryGetValue(coords, out tile);
        }

        public bool CaptureTile(HexCoordinates coords, Faction newFaction)
        {
            if (_tiles.TryGetValue(coords, out var currentTile) && currentTile.Owner != newFaction)
            {
                _tiles[coords] = currentTile.WithFaction(newFaction);
                MarkDirty(coords);
                return true;
            }
            return false;
        }

        /// <summary>
        /// 시야(Fog of War) 상태 갱신용 메서드 (추후 정찰 로직에서 사용)
        /// </summary>
        public bool SetExplored(HexCoordinates coords, bool isExplored)
        {
            if (_tiles.TryGetValue(coords, out var currentTile) && currentTile.IsExplored != isExplored)
            {
                var nextFlags = isExplored
                    ? (currentTile.Flags | TileFlags.IsExplored)
                    : (currentTile.Flags & ~TileFlags.IsExplored);

                _tiles[coords] = currentTile.WithFlags(nextFlags);
                MarkDirty(coords);
                return true;
            }
            return false;
        }

        public void UpdateSupplyLines(HashSet<HexCoordinates> suppliedCoords)
        {
            if (suppliedCoords == null) throw new ArgumentNullException(nameof(suppliedCoords));

            foreach (var kvp in _tiles)
            {
                var coord = kvp.Key;
                var tile = kvp.Value;
                bool isSupplied = suppliedCoords.Contains(coord);

                if (tile.HasSupply != isSupplied)
                {
                    _tiles[coord] = tile.WithSupplyState(isSupplied);
                    MarkDirty(coord); // 누락되었던 뷰 갱신 트리거 보완
                }
            }
        }

        /// <summary>
        /// 누적된 변경 타일들을 뷰 계층에 일괄 통지하고 버퍼를 비웁니다.
        /// </summary>
        public void FlushDirtyTiles()
        {
            if (_dirtyList.Count == 0) return;

            OnTilesBatchUpdated?.Invoke(_dirtyList);

            _dirtySet.Clear();
            _dirtyList.Clear();
        }
    }
}