using UnityEngine;
using UnityEngine.Serialization;
using Project.Core.HexGrid;
using Project.Core.Common;

namespace Project.WorldMap.Data
{
    /// <summary>
    /// 원정대의 이동 비용, 보급 사거리, 기습 보정 등 월드맵 밸런스 규칙을 보관하는 ScriptableObject입니다.
    /// </summary>
    [CreateAssetMenu(fileName = "ExpeditionSettings", menuName = "WishOfTheFallen/Expedition Settings")]
    public class ExpeditionSettingsSO : ScriptableObject
    {
        #region Inspector Settings
        [Header("이동 및 보급 규칙")]
        [Tooltip("원정대 1회 이동 명령 시 소모되는 기본 행동력(AP)")]
        [Min(0)]
        [FormerlySerializedAs("BaseCostAP")]
        [SerializeField] private int _baseCostAP = 2;

        [Tooltip("보급선이 연결되지 않은 미개척지(야지)에서 한 번에 이동 가능한 최대 헥스 거리")]
        [Min(1)]
        [FormerlySerializedAs("MaxWildernessRange")]
        [SerializeField] private int _maxWildernessRange = 4;

        [Tooltip("보급선이 연결된 안전 구간에서 한 번에 이동 가능한 최대 헥스 거리")]
        [Min(1)]
        [FormerlySerializedAs("MaxSupplyRange")]
        [SerializeField] private int _maxSupplyRange = 16;

        [Header("정찰 및 기습")]
        [Tooltip("정찰 보정 등으로 감소하는 미개척지 기습 확률 (%)")]
        [Range(0, 50)]
        [FormerlySerializedAs("AmbushChanceReduction")]
        [SerializeField] private int _ambushChanceReduction = 0;
        #endregion

        #region Properties
        /// <summary>원정대 이동 시 소모되는 기본 AP.</summary>
        public int BaseCostAP => _baseCostAP;

        /// <summary>미개척지 최대 이동 거리(헥스).</summary>
        public int MaxWildernessRange => _maxWildernessRange;

        /// <summary>보급선 연결 구간 최대 이동 거리(헥스).</summary>
        public int MaxSupplyRange => _maxSupplyRange;

        /// <summary>기본 기습 확률 감소치(%).</summary>
        public int AmbushChanceReduction => _ambushChanceReduction;
        #endregion

        #region Public Methods
        /// <summary>
        /// Unity 엔진 데이터(SO)를 순수 C# Core 계층의 Context DTO로 변환하여 반환합니다.
        /// </summary>
        public ExpeditionMovementContext CreateContext(Faction currentFaction, int currentAP)
        {
            return new ExpeditionMovementContext(
                faction: currentFaction,
                currentAP: currentAP,
                costAP: _baseCostAP,
                maxWildernessRange: _maxWildernessRange,
                maxSupplyRange: _maxSupplyRange,
                ambushChanceReduction: _ambushChanceReduction
            );
        }
        #endregion
    }
}