using UnityEngine;
using Project.Core.Common;
using Project.Core.HexGrid;

namespace Project.WorldMap
{
    /// <summary>
    /// 개별 헥스 타일의 점령 색상, 전장의 안개, 보급선, 임시 베이스캠프 마커 시각화 상태를 갱신하는 렌더러 뷰입니다.
    /// </summary>
    public sealed class HexTileRenderer : MonoBehaviour
    {
        #region Inspector Settings
        [Header("Sprite Renderers")]
        [Tooltip("타일의 기본 지형 및 진영 점령 색상을 표시할 메인 SpriteRenderer")]
        [SerializeField] private SpriteRenderer _baseRenderer;

        [Tooltip("미탐험 타일을 덮는 전장의 안개(Fog of War) 오버레이 SpriteRenderer")]
        [SerializeField] private SpriteRenderer _fogRenderer;

        [Tooltip("보급선 연결 시 활성화되는 시각화 오버레이 SpriteRenderer")]
        [SerializeField] private SpriteRenderer _supplyLineRenderer;

        [Tooltip("임시 베이스캠프가 설치된 타일에 표시할 마커 SpriteRenderer")]
        [SerializeField] private SpriteRenderer _campMarkerRenderer;

        [Header("Faction Colors")]
        [Tooltip("마왕군(DemonKing) 점령 타일에 적용할 색상")]
        [SerializeField] private Color _colorDemonKing = new Color(0.6f, 0f, 0.8f);

        [Tooltip("제국군(Empire) 점령 타일에 적용할 색상")]
        [SerializeField] private Color _colorEmpire = new Color(0.8f, 0.1f, 0.1f);

        [Tooltip("중립 또는 미점령 타일에 적용할 기본 색상")]
        [SerializeField] private Color _colorNeutral = Color.white;
        #endregion

        #region Runtime State
        private HexCoordinates _coordinates;
        #endregion

        #region Properties
        /// <summary>이 렌더러가 표현하는 타일의 헥스 논리 좌표.</summary>
        public HexCoordinates Coordinates => _coordinates;
        #endregion

        #region Public Methods
        /// <summary>
        /// 타일의 논리 좌표와 월드 배치 위치를 초기화합니다.
        /// </summary>
        public void Initialize(HexCoordinates coords, Vector3 worldPosition)
        {
            _coordinates = coords;
            transform.position = worldPosition;
        }

        /// <summary>
        /// Core 모델의 데이터를 읽어 타일의 시각적 상태를 갱신합니다.
        /// </summary>
        public void RefreshView(HexTileData tileData)
        {
            // 1. 확정된 Faction 열거형에 따른 타일 색상 갱신
            if (_baseRenderer != null)
            {
                _baseRenderer.color = GetFactionColor(tileData.Owner);
            }

            // 2. 전장의 안개(Fog of War) 처리
            if (_fogRenderer != null)
            {
                _fogRenderer.enabled = !tileData.IsExplored;
            }

            // 3. 비트 플래그 기반 보급선 활성화 시각화
            if (_supplyLineRenderer != null)
            {
                bool showSupply = (tileData.Owner == Faction.DemonKing) && tileData.HasSupply;
                _supplyLineRenderer.enabled = showSupply;
            }

            // 4. 임시 베이스캠프 마커 시각화
            if (_campMarkerRenderer != null)
            {
                _campMarkerRenderer.enabled = tileData.HasBaseCamp;
            }
        }
        #endregion

        #region Private Methods
        private Color GetFactionColor(Faction owner) => owner switch
        {
            Faction.DemonKing => _colorDemonKing,
            Faction.Empire => _colorEmpire,
            _ => _colorNeutral
        };
        #endregion
    }
}