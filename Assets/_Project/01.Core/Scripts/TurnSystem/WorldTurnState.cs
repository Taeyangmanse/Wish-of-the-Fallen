using Project.Core.HexGrid;

namespace Project.Core.TurnSystem
{
    /// <summary>
    /// 주차 결산 파이프라인 전체에서 공유하는 핵심 월드 상태 데이터
    /// </summary>
    public sealed class WorldTurnState
    {
        public int CurrentWeek { get; set; } = 1;
        public int MaxWeeks { get; } // 보통 208주, 어려움 104주, 지옥 52주, 쉬움 0(무제한)

        public int CurrentAP { get; set; }
        public int BaseMaxAP { get; set; } = 3; // 3 -> 4 -> 5 -> 최대 6 AP 성장

        public HexCoordinates HqCoordinates { get; set; }

        // 세계 변혁급 소원 플래그 (결산 1단계 오물 잡식귀 스킵 여부 등)
        public bool IsRotPurged { get; set; }

        public bool IsTimeLimitExceeded => MaxWeeks > 0 && CurrentWeek > MaxWeeks;

        public WorldTurnState(HexCoordinates hqCoordinates, int maxWeeks = 208, int initialAP = 3)
        {
            HqCoordinates = hqCoordinates;
            MaxWeeks = maxWeeks;
            BaseMaxAP = initialAP;
            CurrentAP = initialAP;
        }
    }
}