namespace Project.Core.TurnSystem
{
    /// <summary>
    /// 주차 진행 및 6단계 결산 파이프라인 상태
    /// </summary>
    public enum TurnPhase : byte
    {
        PlayerAction = 0,       // 플레이어 턴 (AP 소비 및 이동/내정)
        Step1_LogisticsHazard,  // 1단계: 보급로 안전 검사 & 환경 위험 판정
        Step2_ConvoyTransit,    // 2단계: 특수 수송대 및 후송 인원 고속 이동
        Step3_UpkeepAndSurvival,// 3단계: 식량 차감 및 기아 판정
        Step4_FacilityRecovery, // 4단계: 병영 갈망도 회복, 치료소, 마탑 연구
        Step5_EnemyResolution,  // 5단계: 적 순찰대 이동 및 아군 충돌(전투) 판정
        Step6_NewWeekDawn,      // 6단계: AP 재충전, 알현실 갱신, 주차 증가
        GameOver_TimeLimit      // 208주차 초과 (제126번째 소원 선포)
    }
}