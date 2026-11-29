using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using Project.Core.Common;

namespace Project.Core.HexGrid
{
    /// <summary>
    /// 헥스 그리드의 모든 타일 상태를 관리하고, 더티 체킹을 통해 변경 타일을 뷰 계층에 일괄 통지하는 도메인 모델입니다.
    /// </summary>
    public sealed class HexGridModel
    {
        #region Constants
        private const int DefaultInitialCapacity = 1024;
        private const int DefaultDirtyBufferCapacity = 256;
        #endregion

        #region Fields
        private readonly Dictionary<HexCoordinates, HexTileData> _tiles;
        private readonly IReadOnlyDictionary<HexCoordinates, HexTileData> _readOnlyTiles;

        // 더티 체킹 및 보급선 갱신용 사전 할당 컬렉션 (중복 방지 + 무할당 순회)
        private readonly HashSet<HexCoordinates> _dirtySet;
        private readonly List<HexCoordinates> _dirtyList;
        private readonly List<HexTileData> _supplyUpdateBuffer;
        #endregion

        #region Properties
        /// <summary>현재 그리드에 등록된 전체 타일 맵의 읽기 전용 뷰.</summary>
        public IReadOnlyDictionary<HexCoordinates, HexTileData> Tiles => _readOnlyTiles;
        #endregion

        #region Events
        /// <summary>변경된 타일 좌표 목록을 뷰 계층에 일괄 통지할 때 발행됩니다.</summary>
        public event Action<IReadOnlyList<HexCoordinates>> OnTilesBatchUpdated;
        #endregion

        #region Constructors
        /// <summary>
        /// 지정된 초기 용량으로 헥스 그리드 모델과 내부 버퍼를 초기화합니다.
        /// </summary>
        public HexGridModel(
            int initialCapacity = DefaultInitialCapacity,
            int dirtyBufferCapacity = DefaultDirtyBufferCapacity)
        {
            if (initialCapacity < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(initialCapacity));
            }

            if (dirtyBufferCapacity < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(dirtyBufferCapacity));
            }

            _tiles = new Dictionary<HexCoordinates, HexTileData>(initialCapacity);
            _readOnlyTiles = _tiles;
            _dirtySet = new HashSet<HexCoordinates>(dirtyBufferCapacity);
            _dirtyList = new List<HexCoordinates>(dirtyBufferCapacity);
            _supplyUpdateBuffer = new List<HexTileData>(dirtyBufferCapacity);
        }
        #endregion

        #region Public Methods
        /// <summary>
        /// 초기 맵 구성 시 타일 데이터를 그리드에 등록합니다. (더티 버퍼에 기록하지 않음)
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void AddTile(HexTileData tile)
        {
            _tiles[tile.Coordinates] = tile;
        }

        /// <summary>
        /// 지정 좌표의 타일 데이터를 조회합니다.
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool TryGetTile(HexCoordinates coords, out HexTileData tile)
        {
            return _tiles.TryGetValue(coords, out tile);
        }

        /// <summary>
        /// 지정 타일의 점령 진영을 변경하고 변경 시 더티 버퍼에 등록합니다.
        /// </summary>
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
        /// 지정 타일의 시야(Fog of War) 개방 상태를 갱신합니다.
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

        /// <summary>
        /// 지정 타일의 임시 베이스캠프 설치 상태를 갱신합니다.
        /// </summary>
        public bool SetBaseCamp(HexCoordinates coords, bool hasCamp)
        {
            if (_tiles.TryGetValue(coords, out var currentTile) && currentTile.HasBaseCamp != hasCamp)
            {
                _tiles[coords] = currentTile.WithBaseCampState(hasCamp);
                MarkDirty(coords);
                return true;
            }

            return false;
        }

        /// <summary>
        /// 보급이 연결된 좌표 집합을 기준으로 전체 타일의 보급선 상태를 동기화합니다.
        /// </summary>
        public void UpdateSupplyLines(HashSet<HexCoordinates> suppliedCoords)
        {
            if (suppliedCoords == null)
            {
                throw new ArgumentNullException(nameof(suppliedCoords));
            }

            _supplyUpdateBuffer.Clear();

            foreach (var kvp in _tiles)
            {
                var coord = kvp.Key;
                var tile = kvp.Value;
                bool isSupplied = suppliedCoords.Contains(coord);

                if (tile.HasSupply != isSupplied)
                {
                    _supplyUpdateBuffer.Add(tile.WithSupplyState(isSupplied));
                }
            }

            int updateCount = _supplyUpdateBuffer.Count;
            for (int i = 0; i < updateCount; i++)
            {
                var updatedTile = _supplyUpdateBuffer[i];
                _tiles[updatedTile.Coordinates] = updatedTile;
                MarkDirty(updatedTile.Coordinates);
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
        #endregion

        #region Private Methods
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private void MarkDirty(HexCoordinates coords)
        {
            // 동일 틱 내에 소유권과 보급선이 동시에 바뀌어도 리스트에는 1회만 등록
            if (_dirtySet.Add(coords))
            {
                _dirtyList.Add(coords);
            }
        }
        #endregion
    }
}