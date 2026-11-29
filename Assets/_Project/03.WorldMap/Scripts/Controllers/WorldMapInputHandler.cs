using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using Project.Core.HexGrid;

namespace Project.WorldMap
{
    /// <summary>
    /// 마우스 클릭 좌표를 헥스 논리 좌표로 변환하여 WorldMapView에 전달하는 입력 컨트롤러입니다.
    /// </summary>
    public sealed class WorldMapInputHandler : MonoBehaviour
    {
        #region Inspector Settings
        [Header("Scene References")]
        [Tooltip("좌표 변환에 사용할 월드맵 메인 카메라 (비워두면 Camera.main 자동 캐싱)")]
        [SerializeField] private Camera _targetCamera;

        [Tooltip("클릭 이벤트를 전달할 WorldMapView")]
        [SerializeField] private WorldMapView _worldMapView;
        #endregion

        #region Unity Lifecycle
        private void Awake()
        {
            if (_targetCamera == null)
            {
                _targetCamera = Camera.main;
            }

            if (_targetCamera == null || _worldMapView == null)
            {
                Debug.LogError(
                    $"[{nameof(WorldMapInputHandler)}] 필수 참조(_targetCamera 또는 _worldMapView)가 누락되어 입력을 비활성화합니다.",
                    this);
                enabled = false;
            }
        }

        private void Update()
        {
            var mouse = Mouse.current;
            if (mouse == null || !mouse.leftButton.wasPressedThisFrame)
            {
                return;
            }

            // UI 버튼(주차 종료 등) 위를 클릭한 경우 맵 클릭 무시
            if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject())
            {
                return;
            }

            if (_targetCamera == null || _worldMapView == null)
            {
                return;
            }

            Vector2 screenPos = mouse.position.ReadValue();
            Vector3 worldPos = _targetCamera.ScreenToWorldPoint(new Vector3(screenPos.x, screenPos.y, -_targetCamera.transform.position.z));
            worldPos.z = 0f;

            HexCoordinates clickedCoords = HexMetrics.PositionToCoordinates(worldPos);
            _worldMapView.OnTileClicked(clickedCoords);
        }
        #endregion
    }
}