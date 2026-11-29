using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Project.Core.Common;
using Project.Core.HexGrid;
using Project.Core.TurnSystem;
using Project.WorldMap.Data;

namespace Project.WorldMap
{
    /// <summary>
    /// 월드맵 타일 렌더링과 원정대 이동 연출 및 입력을 담당하는 프레젠테이션 뷰입니다.
    /// </summary>
    public class WorldMapView : MonoBehaviour
    {
        #region Constants
        private const int DefaultPathBufferCapacity = 32;
        private const int HexNeighborCount = 6;
        private const float StepDelaySeconds = 0.15f;

        private static readonly WaitForSeconds StepDelay = new(StepDelaySeconds);
        #endregion

        #region Inspector Settings
        [Header("Map References")]
        [Tooltip("월드맵에 인스턴스화할 개별 헥스 타일 렌더러 프리팹")]
        [SerializeField] private HexTileRenderer _tilePrefab;

        [Tooltip("생성된 타일 오브젝트들이 배치될 부모 Transform")]
        [SerializeField] private Transform _mapContainer;

        [Header("Balance Data")]
        [Tooltip("원정대 이동 AP 비용, 사거리, 기습 보정치를 정의하는 ScriptableObject")]
        [SerializeField] private ExpeditionSettingsSO _expeditionSettings;

        [Header("Unit References")]
        [Tooltip("월드맵 위에서 원정대 위치를 표시할 마커 뷰")]
        [SerializeField] private ExpeditionMarkerView _expeditionMarker;
        #endregion

        #region Events
        /// <summary>원정대 이동 연출 시작(true) 및 종료(false) 시 발행됩니다.</summary>
        public event System.Action<bool> OnMovementStateChanged;
        #endregion

        #region Runtime State
        private HexGridModel _gridModel;
        private ExpeditionMovementSystem _movementSystem;
        private TurnResolutionManager _turnManager;
        private BaseCampSystem _baseCampSystem;

        private readonly Dictionary<HexCoordinates, HexTileRenderer> _renderers = new();
        private readonly List<HexCoordinates> _pathBuffer = new(DefaultPathBufferCapacity);

        private Coroutine _movementCoroutine;
        private HexCoordinates _currentExpeditionPos;
        private bool _isMoving;
        #endregion

        #region Properties
        /// <summary>현재 원정대 이동 연출 코루틴이 진행 중인지 여부.</summary>
        public bool IsMoving => _isMoving;
        #endregion

        #region Unity Lifecycle
        private void OnDisable()
        {
            StopMovementCoroutine();
        }

        private void OnDestroy()
        {
            UnbindEvents();
        }
        #endregion

        #region Public Methods
        /// <summary>
        /// 도메인 모델, 이동 시스템, 주차 결산 매니저를 뷰에 바인딩하고 타일 갱신 이벤트를 구독합니다.
        /// </summary>
        public void BindModel(
            HexGridModel gridModel,
            ExpeditionMovementSystem movementSystem,
            TurnResolutionManager turnManager,
            BaseCampSystem baseCampSystem)
        {
            StopMovementCoroutine();
            UnbindEvents();

            _gridModel = gridModel;
            _movementSystem = movementSystem;
            _turnManager = turnManager;
            _baseCampSystem = baseCampSystem;

            if (_turnManager != null)
            {
                _currentExpeditionPos = _turnManager.State.HqCoordinates;
                if (_expeditionMarker != null)
                {
                    _expeditionMarker.SnapTo(HexMetrics.CoordinatesToPosition(_currentExpeditionPos));
                }
            }

            if (_gridModel != null)
            {
                _gridModel.OnTilesBatchUpdated += HandleTilesBatchUpdated;
            }
        }

        /// <summary>
        /// 바인딩된 HexGridModel의 모든 타일을 시각적 프리팹으로 생성하고 초기 상태를 반영합니다.
        /// </summary>
        public void GenerateVisualMap()
        {
            if (_gridModel == null || _tilePrefab == null)
            {
                Debug.LogError($"[{nameof(WorldMapView)}] 모델 또는 타일 프리팹이 누락되었습니다.", this);
                return;
            }

            ClearVisualMap();

            Transform parent = _mapContainer != null ? _mapContainer : transform;

            foreach (var kvp in _gridModel.Tiles)
            {
                HexCoordinates coords = kvp.Key;
                HexTileData tileData = kvp.Value;

                HexTileRenderer tileRenderer = Instantiate(_tilePrefab, parent);
#if UNITY_EDITOR
                tileRenderer.name = $"HexTile_{coords.Q}_{coords.R}";
#endif
                tileRenderer.Initialize(coords, HexMetrics.CoordinatesToPosition(coords));
                tileRenderer.RefreshView(tileData);

                _renderers[coords] = tileRenderer;
            }
        }

        /// <summary>
        /// 플레이어가 특정 타일을 클릭했을 때 원정대 이동을 시도합니다.
        /// </summary>
        public void OnTileClicked(HexCoordinates targetCoords)
        {
            // 이동 연출 중, 미바인딩 상태, 또는 플레이어 행동 페이즈가 아닐 때 입력 차단
            if (_isMoving ||
                _gridModel == null ||
                _movementSystem == null ||
                _turnManager == null ||
                _turnManager.CurrentPhase != TurnPhase.PlayerAction)
            {
                return;
            }

            HexCoordinates currentPos = GetCurrentExpeditionPosition();
            ExpeditionMovementContext context = GetCurrentContext();

            var result = _movementSystem.TryMoveExpedition(
                currentPos, targetCoords, in context, _pathBuffer);

            if (result.IsSuccess)
            {
                _movementCoroutine = StartCoroutine(ExecuteMovementRoutine(currentPos, targetCoords, result));
            }
            else
            {
                ShowWarningUI(result.FailureReason);
            }
        }

        /// <summary>
        /// 현재 원정대가 위치한 타일에 임시 베이스캠프(2 AP) 설치를 시도합니다.
        /// </summary>
        public void TryBuildCampAtCurrentPosition()
        {
            if (_isMoving ||
                _baseCampSystem == null ||
                _turnManager == null ||
                _turnManager.CurrentPhase != TurnPhase.PlayerAction)
            {
                return;
            }

            var result = _baseCampSystem.TryBuildBaseCamp(_currentExpeditionPos, _turnManager.State);

            if (result == CampBuildFailureReason.None)
            {
                Debug.Log($"[WorldMapView] 베이스캠프 설치 완료: {_currentExpeditionPos} | 잔여 AP: {_turnManager.State.CurrentAP}/{_turnManager.State.BaseMaxAP}");
            }
            else
            {
                Debug.LogWarning($"[WorldMapView] 베이스캠프 설치 불가: {result}");
            }
        }
        #endregion

        #region Private Methods
        private void UnbindEvents()
        {
            if (_gridModel == null) return;

            _gridModel.OnTilesBatchUpdated -= HandleTilesBatchUpdated;
        }

        private void HandleTilesBatchUpdated(IReadOnlyList<HexCoordinates> dirtyCoords)
        {
            // 인터페이스에 foreach를 사용하면 IEnumerator 박싱(GC Alloc)이 발생하므로 반드시 for 루프 사용
            int count = dirtyCoords.Count;
            for (int i = 0; i < count; i++)
            {
                var coord = dirtyCoords[i];
                if (_gridModel.TryGetTile(coord, out var updatedTileData) &&
                    _renderers.TryGetValue(coord, out var renderer))
                {
                    renderer.RefreshView(updatedTileData);
                }
            }
        }

        private IEnumerator ExecuteMovementRoutine(
            HexCoordinates startPos,
            HexCoordinates targetPos,
            MovementExecutionResult result)
        {
            _isMoving = true;
            OnMovementStateChanged?.Invoke(true);

            int stepCount = _pathBuffer.Count;
            for (int i = 0; i < stepCount; i++)
            {
                Vector3 worldPos = HexMetrics.CoordinatesToPosition(_pathBuffer[i]);

                if (_expeditionMarker != null)
                {
                    while (!_expeditionMarker.StepTowards(worldPos, Time.deltaTime))
                    {
                        yield return null;
                    }
                }
                else
                {
                    yield return StepDelay;
                }
            }

            CommitMovement(startPos, targetPos, result);
            _gridModel.FlushDirtyTiles();

            _movementCoroutine = null;
            _isMoving = false;
            OnMovementStateChanged?.Invoke(false);

            if (result.IsAmbushed)
            {
                TriggerAmbushEncounter(targetPos);
            }
        }

        private void StopMovementCoroutine()
        {
            bool wasMoving = _isMoving;

            if (_movementCoroutine != null)
            {
                StopCoroutine(_movementCoroutine);
                _movementCoroutine = null;
            }

            _isMoving = false;

            if (wasMoving)
            {
                OnMovementStateChanged?.Invoke(false);
            }
        }

        private void ClearVisualMap()
        {
            foreach (var kvp in _renderers)
            {
                if (kvp.Value != null)
                {
                    Destroy(kvp.Value.gameObject);
                }
            }

            _renderers.Clear();
        }

        private HexCoordinates GetCurrentExpeditionPosition() => _currentExpeditionPos;

        private ExpeditionMovementContext GetCurrentContext()
        {
            int currentAP = _turnManager.State.CurrentAP;

            if (_expeditionSettings != null)
            {
                return _expeditionSettings.CreateContext(Faction.DemonKing, currentAP);
            }

            Debug.LogWarning($"[{nameof(WorldMapView)}] _expeditionSettings가 미연결되어 기본 컨텍스트를 사용합니다.", this);
            return new ExpeditionMovementContext(Faction.DemonKing, currentAP);
        }

        private void CommitMovement(HexCoordinates start, HexCoordinates target, MovementExecutionResult result)
        {
            _currentExpeditionPos = target;

            // AP 차감 확정
            WorldTurnState state = _turnManager.State;
            state.ConsumeAP(result.ConsumedAP);

            // 도착 타일 및 주변 1칸(인접 6방향) 시야 개방
            _gridModel.SetExplored(target, true);
            for (int i = 0; i < HexNeighborCount; i++)
            {
                _gridModel.SetExplored(target.GetNeighbor(i), true);
            }

            Debug.Log($"[WorldMapView] 이동 완료: {start} -> {target} | 잔여 AP: {state.CurrentAP}/{state.BaseMaxAP} | 기습: {result.IsAmbushed} (확률 {result.AmbushChance}%, 주사위 {result.AmbushRoll})");
        }

        private void ShowWarningUI(MovementFailureReason reason)
        {
            Debug.LogWarning($"[WorldMapView] 이동 불가: {reason}");
        }

        private void TriggerAmbushEncounter(HexCoordinates coords)
        {
            Debug.LogWarning($"[WorldMapView] {coords}에서 기습 조우 발생!");
        }
        #endregion
    }
}