using System;
using UnityEngine;
using Project.Core.Common;
using Project.Core.HexGrid;
using Project.Core.TurnSystem;

namespace Project.WorldMap
{
    /// <summary>
    /// 01.Core 도메인 객체들을 생성·조립하고 03.WorldMap의 뷰 및 드라이버에 주입하는 진입점입니다.
    /// </summary>
    [DefaultExecutionOrder(-100)]
    public sealed class WorldMapBootstrap : MonoBehaviour
    {
        #region Inspector Settings
        [Header("Scene References")]
        [Tooltip("타일 렌더링 및 원정대 이동 연출을 담당하는 WorldMapView")]
        [SerializeField] private WorldMapView _worldMapView;

        [Tooltip("주차 종료 파이프라인을 구동하는 TurnResolutionDriver")]
        [SerializeField] private TurnResolutionDriver _turnDriver;

        [Tooltip("현재 주차, AP, [주차 종료] 및 [캠프 설치] 버튼을 제어하는 WorldMapHudView")]
        [SerializeField] private WorldMapHudView _hudView;

        [Header("Campaign Initial Settings")]
        [Tooltip("캠페인 최대 제한 주차 (보통 208, 어려움 104, 지옥 52, 쉬움 0=무제한)")]
        [Min(0)]
        [SerializeField] private int _maxWeeks = 208;

        [Tooltip("1주차 시작 시 마왕의 기본 행동력(AP)")]
        [Min(1)]
        [SerializeField] private int _initialBaseAP = 3;

        [Tooltip("테스트용 초기 헥스 그리드 반경 (0이면 본성 1칸만 생성)")]
        [Min(0)]
        [SerializeField] private int _testGridRadius = 3;

        [Tooltip("기습 및 확률 판정에 사용할 난수 시드 (0이면 시간 기반 시드 사용)")]
        [SerializeField] private int _randomSeed = 0;
        #endregion

        #region Runtime State
        private HexGridModel _gridModel;
        private SupplyLineSystem _supplyLineSystem;
        private ExpeditionMovementSystem _movementSystem;
        private TurnResolutionManager _turnManager;
        private BaseCampSystem _baseCampSystem;
        #endregion

        #region Constants
        private const int InitialHqSightRadius = 1;
        #endregion

        #region Unity Lifecycle
        private void Start()
        {
            InitializeCoreSystems();
            BuildInitialTestGrid();
            BindPresentationLayer();
        }
        #endregion

        #region Private Methods
        private void InitializeCoreSystems()
        {
            // UnityEngine.Random과의 모호성(CS0104) 방지를 위해 System.Random 명시
            int seed = _randomSeed != 0 ? _randomSeed : Environment.TickCount;
            var rng = new System.Random(seed);

            var hqCoords = new HexCoordinates(0, 0);

            _gridModel = new HexGridModel();
            _supplyLineSystem = new SupplyLineSystem(_gridModel);

            var ambushCalculator = new AmbushCalculator(rng);
            _movementSystem = new ExpeditionMovementSystem(_gridModel, ambushCalculator);

            var worldState = new WorldTurnState(hqCoords, _maxWeeks, _initialBaseAP);
            _turnManager = new TurnResolutionManager(worldState);

            _baseCampSystem = new BaseCampSystem(_gridModel, _supplyLineSystem);

            // 1단계 보급로 안전 검사 핸들러 등록 (2~6단계 핸들러 구현 시 동일하게 RegisterHandler로 추가)
            _turnManager.RegisterHandler(new LogisticsHazardPhaseHandler(_gridModel, _supplyLineSystem));
        }

        private void BuildInitialTestGrid()
        {
            var hqCoords = _turnManager.State.HqCoordinates;

            // 큐브 좌표계 반경 R 내 헥스 타일 생성 (총 3R^2 + 3R + 1 타일)
            for (int q = -_testGridRadius; q <= _testGridRadius; q++)
            {
                int rMin = Math.Max(-_testGridRadius, -q - _testGridRadius);
                int rMax = Math.Min(_testGridRadius, -q + _testGridRadius);

                for (int r = rMin; r <= rMax; r++)
                {
                    var coords = new HexCoordinates(q, r);
                    bool isHq = coords == hqCoords;
                    bool isInitialSight = coords.DistanceTo(hqCoords) <= InitialHqSightRadius;

                    Faction owner = isHq ? Faction.DemonKing : Faction.Neutral;
                    TileFlags flags = TileFlags.IsTraversable;

                    if (isHq)
                    {
                        flags |= TileFlags.HasSupplyLine;
                    }

                    if (isInitialSight)
                    {
                        flags |= TileFlags.IsExplored;
                    }

                    _gridModel.AddTile(new HexTileData(coords, owner, flags));

                    // [임시 진단 로그] 외곽 타일 (2, 0)의 초기 생성 상태 1회 출력
                    if (coords.Q == 2 && coords.R == 0)
                    {
                        int dist = coords.DistanceTo(hqCoords);
                        _gridModel.TryGetTile(coords, out var created);
                        Debug.Log($"[FogDebug] coords={coords}, dist={dist}, isInitialSight={isInitialSight}, flags={created.Flags}, IsExplored={created.IsExplored}");
                    }
                }
            }
        }

        private void BindPresentationLayer()
        {
            if (_worldMapView != null)
            {
                _worldMapView.BindModel(_gridModel, _movementSystem, _turnManager, _baseCampSystem);
                _worldMapView.GenerateVisualMap();
            }
            else
            {
                Debug.LogError($"[{nameof(WorldMapBootstrap)}] _worldMapView 참조가 연결되지 않았습니다.", this);
            }

            if (_turnDriver != null)
            {
                _turnDriver.Initialize(_turnManager);
            }
            else
            {
                Debug.LogError($"[{nameof(WorldMapBootstrap)}] _turnDriver 참조가 연결되지 않았습니다.", this);
            }

            if (_hudView != null)
            {
                _hudView.Initialize(_turnManager, _turnDriver, _worldMapView);
            }
            else
            {
                Debug.LogWarning($"[{nameof(WorldMapBootstrap)}] _hudView 참조가 연결되지 않았습니다.", this);
            }

            // 초기 보급망 1회 계산 및 뷰 일괄 동기화
            _supplyLineSystem.RecalculateSupplyLines(_turnManager.State.HqCoordinates, Faction.DemonKing);
            _gridModel.FlushDirtyTiles();
        }
        #endregion
    }
}