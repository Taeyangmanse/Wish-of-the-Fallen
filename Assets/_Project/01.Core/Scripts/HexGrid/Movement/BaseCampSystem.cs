using System;
using System.Collections.Generic;
using Project.Core.Common;
using Project.Core.TurnSystem;

namespace Project.Core.HexGrid
{
    /// <summary>
    /// 임시 베이스캠프 설치 시도 시 발생할 수 있는 실패 사유입니다.
    /// </summary>
    public enum CampBuildFailureReason : byte
    {
        /// <summary>설치 성공.</summary>
        None = 0,

        /// <summary>잔여 행동력(AP)이 부족함.</summary>
        NotEnoughAP,

        /// <summary>존재하지 않거나 이동 불가 타일, 혹은 마계 본성 타일임.</summary>
        InvalidTile,

        /// <summary>이미 임시 베이스캠프가 설치된 타일임.</summary>
        AlreadyHasCamp,

        /// <summary>독기·오염 상태로 인해 캠프를 설치할 수 없는 타일임.</summary>
        TileCorrupted,

        /// <summary>마계 본성에서 해당 타일까지 연결 가능한 경로가 없음.</summary>
        NoSupplyPathFromHQ
    }

    /// <summary>
    /// 임시 베이스캠프 설치 및 마계 본성–캠프 간 보급로 연결을 처리하는 도메인 시스템입니다.
    /// </summary>
    public sealed class BaseCampSystem
    {
        #region Constants
        /// <summary>임시 베이스캠프 설치 시 소모되는 기본 행동력(AP).</summary>
        public const int DefaultCampCostAP = 2;

        private const int HexNeighborCount = 6;
        private const int DefaultPathBufferCapacity = 64;
        #endregion

        #region Fields
        private readonly HexGridModel _gridModel;
        private readonly SupplyLineSystem _supplyLineSystem;
        private readonly HexPathfinder _pathfinder;
        private readonly List<HexCoordinates> _supplyPathBuffer;
        #endregion

        #region Constructors
        /// <summary>
        /// 그리드 모델과 보급망 시스템을 주입받아 베이스캠프 시스템을 초기화합니다.
        /// </summary>
        /// <param name="gridModel">타일 상태를 관리하는 헥스 그리드 모델.</param>
        /// <param name="supplyLineSystem">캠프 설치 후 보급망을 재계산할 시스템.</param>
        /// <param name="pathBufferCapacity">경로 탐색 결과를 재사용할 내부 버퍼 초기 용량.</param>
        public BaseCampSystem(
            HexGridModel gridModel,
            SupplyLineSystem supplyLineSystem,
            int pathBufferCapacity = DefaultPathBufferCapacity)
        {
            if (pathBufferCapacity < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(pathBufferCapacity));
            }

            _gridModel = gridModel ?? throw new ArgumentNullException(nameof(gridModel));
            _supplyLineSystem = supplyLineSystem ?? throw new ArgumentNullException(nameof(supplyLineSystem));
            _pathfinder = new HexPathfinder(_gridModel);
            _supplyPathBuffer = new List<HexCoordinates>(pathBufferCapacity);
        }
        #endregion

        #region Public Methods
        /// <summary>
        /// 지정 좌표에 임시 베이스캠프를 설치하고 본성까지의 보급로를 즉시 연결합니다.
        /// </summary>
        /// <param name="campCoords">캠프를 설치할 대상 타일 좌표.</param>
        /// <param name="state">AP 검증 및 차감, 본성 좌표 조회에 사용할 월드 턴 상태.</param>
        /// <param name="costAP">캠프 설치에 소모할 AP (기본값: <see cref="DefaultCampCostAP"/>).</param>
        /// <param name="ownerFaction">보급로와 캠프를 소유할 진영.</param>
        /// <returns>성공 시 <see cref="CampBuildFailureReason.None"/>, 실패 시 구체적 사유.</returns>
        public CampBuildFailureReason TryBuildBaseCamp(
            HexCoordinates campCoords,
            WorldTurnState state,
            int costAP = DefaultCampCostAP,
            Faction ownerFaction = Faction.DemonKing)
        {
            if (state == null)
            {
                throw new ArgumentNullException(nameof(state));
            }

            if (state.CurrentAP < costAP)
            {
                return CampBuildFailureReason.NotEnoughAP;
            }

            if (campCoords == state.HqCoordinates)
            {
                return CampBuildFailureReason.InvalidTile;
            }

            if (!_gridModel.TryGetTile(campCoords, out var targetTile) || !targetTile.IsTraversable)
            {
                return CampBuildFailureReason.InvalidTile;
            }

            if (targetTile.IsCorrupted)
            {
                return CampBuildFailureReason.TileCorrupted;
            }

            if (targetTile.HasBaseCamp)
            {
                return CampBuildFailureReason.AlreadyHasCamp;
            }

            // 본성에서 캠프 위치까지의 연결 경로 탐색 (캐시 버퍼 재사용)
            bool hasPath = _pathfinder.FindPath(
                state.HqCoordinates,
                campCoords,
                _supplyPathBuffer,
                requireSupply: false,
                targetFaction: ownerFaction);

            if (!hasPath || _supplyPathBuffer.Count == 0)
            {
                return CampBuildFailureReason.NoSupplyPathFromHQ;
            }

            // 1. 본성 -> 캠프 경로상 모든 타일을 아군 점령 및 시야 개방 처리
            int pathCount = _supplyPathBuffer.Count;
            for (int i = 0; i < pathCount; i++)
            {
                var stepCoords = _supplyPathBuffer[i];
                _gridModel.CaptureTile(stepCoords, ownerFaction);
                _gridModel.SetExplored(stepCoords, true);
            }

            // 2. 캠프 설치 플래그 및 주변 1칸 영구 시야 확보
            _gridModel.SetBaseCamp(campCoords, true);
            _gridModel.SetExplored(campCoords, true);
            for (int i = 0; i < HexNeighborCount; i++)
            {
                _gridModel.SetExplored(campCoords.GetNeighbor(i), true);
            }

            // 3. AP 차감, 보급망 재계산, 변경 타일 일괄 통지
            state.ConsumeAP(costAP);
            _supplyLineSystem.RecalculateSupplyLines(state.HqCoordinates, ownerFaction);
            _gridModel.FlushDirtyTiles();

            return CampBuildFailureReason.None;
        }
        #endregion
    }
}