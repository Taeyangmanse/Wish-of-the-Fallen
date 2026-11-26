using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Project.Core.HexGrid;
using Project.Core.Common;

namespace Project.WorldMap
{
    /// <summary>
    /// 월드맵 타일 렌더링과 원정대 이동 연출 및 입력을 담당하는 프레젠테이션 뷰입니다.
    /// </summary>
    public class WorldMapView : MonoBehaviour
    {
        #region Constants
        private const int DefaultPathBufferCapacity = 32;
        private const float StepDelaySeconds = 0.15f;

        private static readonly WaitForSeconds StepDelay = new(StepDelaySeconds);
        #endregion

        #region Inspector Settings
        [Header("Map References")]
        [Tooltip("월드맵에 인스턴스화할 개별 헥스 타일 렌더러 프리팹")]
        [SerializeField] private HexTileRenderer _tilePrefab;

        [Tooltip("생성된 타일 오브젝트들이 배치될 부모 Transform")]
        [SerializeField] private Transform _mapContainer;
        #endregion

        #region Runtime State
        private HexGridModel _gridModel;
        private ExpeditionMovementSystem _movementSystem;

        private readonly Dictionary<HexCoordinates, HexTileRenderer> _renderers = new();
        private readonly List<HexCoordinates> _pathBuffer = new(DefaultPathBufferCapacity);

        private bool _isMoving;
        #endregion

        #region Unity Lifecycle
        private void OnDestroy()
        {
            if (_gridModel != null)
            {
                _gridModel.OnTilesBatchUpdated -= HandleTilesBatchUpdated;
            }
        }
        #endregion

        #region Public Methods
        /// <summary>
        /// 도메인 모델과 이동 시스템을 뷰에 바인딩하고 타일 갱신 이벤트를 구독합니다.
        /// </summary>
        public void BindModel(HexGridModel gridModel, ExpeditionMovementSystem movementSystem)
        {
            if (_gridModel != null)
            {
                _gridModel.OnTilesBatchUpdated -= HandleTilesBatchUpdated;
            }

            _gridModel = gridModel;
            _movementSystem = movementSystem;

            if (_gridModel != null)
            {
                _gridModel.OnTilesBatchUpdated += HandleTilesBatchUpdated;
            }
        }

        // ... GenerateVisualMap() 기존 로직 유지 ...

        /// <summary>
        /// 플레이어가 특정 타일을 클릭했을 때 원정대 이동을 시도합니다.
        /// </summary>
        public void OnTileClicked(HexCoordinates targetCoords)
        {
            if (_isMoving) return; // 이동 연출 중 버퍼 오염 및 중복 입력 방지

            HexCoordinates currentPos = GetCurrentExpeditionPosition();
            ExpeditionMovementContext context = GetCurrentContext();

            var result = _movementSystem.TryMoveExpedition(
                currentPos, targetCoords, in context, _pathBuffer);

            if (result.IsSuccess)
            {
                StartCoroutine(ExecuteMovementRoutine(currentPos, targetCoords, result));
            }
            else
            {
                ShowWarningUI(result.FailureReason);
            }
        }
        #endregion

        #region Private Methods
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

            // 1. 버퍼에 담긴 경로 타일을 순차적으로 순회하며 월드 좌표로 변환
            int stepCount = _pathBuffer.Count;
            for (int i = 0; i < stepCount; i++)
            {
                HexCoordinates stepCoords = _pathBuffer[i];
                Vector3 worldPos = HexMetrics.CoordinatesToPosition(stepCoords);

                // TODO: 추후 _unitAnimator.MoveTo(worldPos) 연출로 교체
                yield return StepDelay;
            }

            // 2. 연출 완료 후 이동 확정 및 시야 갱신 반영
            CommitMovement(startPos, targetPos, result);
            _gridModel.FlushDirtyTiles();

            _isMoving = false;

            if (result.IsAmbushed)
            {
                TriggerAmbushEncounter(targetPos);
            }
        }

        // ... 기타 임시 헬퍼 메서드 ...
        private HexCoordinates GetCurrentExpeditionPosition() => new HexCoordinates(0, 0);
        private ExpeditionMovementContext GetCurrentContext() => new ExpeditionMovementContext(Faction.DemonKing, 10);
        private void CommitMovement(HexCoordinates start, HexCoordinates target, MovementExecutionResult result) { /* 로직 */ }
        private void ShowWarningUI(MovementFailureReason reason) { /* 로직 */ }
        private void TriggerAmbushEncounter(HexCoordinates coords) { /* 로직 */ }
        #endregion
    }
}