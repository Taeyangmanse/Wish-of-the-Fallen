using System;
using Project.Core.HexGrid;

namespace Project.Core.TurnSystem
{
    /// <summary>
    /// 주차 결산 파이프라인 전체에서 공유하는 핵심 월드 상태 데이터입니다.
    /// </summary>
    public sealed class WorldTurnState
    {
        #region Events
        /// <summary>잔여 AP가 변경되었을 때 (현재 AP, 최대 AP)를 통지합니다.</summary>
        public event Action<int, int> OnAPChanged;
        #endregion

        #region Properties
        public int CurrentWeek { get; set; } = 1;
        public int MaxWeeks { get; }

        public int CurrentAP { get; private set; }
        public int BaseMaxAP { get; set; } = 3;

        public HexCoordinates HqCoordinates { get; set; }
        public bool IsRotPurged { get; set; }

        public bool IsTimeLimitExceeded => MaxWeeks > 0 && CurrentWeek > MaxWeeks;
        #endregion

        #region Constructors
        public WorldTurnState(HexCoordinates hqCoordinates, int maxWeeks = 208, int initialAP = 3)
        {
            HqCoordinates = hqCoordinates;
            MaxWeeks = maxWeeks;
            BaseMaxAP = initialAP;
            CurrentAP = initialAP;
        }
        #endregion

        #region Public Methods
        /// <summary>지정된 수치만큼 AP를 차감하고 변경 이벤트를 발행합니다.</summary>
        public void ConsumeAP(int amount)
        {
            if (amount <= 0) return;

            int nextAP = Math.Max(0, CurrentAP - amount);
            if (nextAP == CurrentAP) return;

            CurrentAP = nextAP;
            OnAPChanged?.Invoke(CurrentAP, BaseMaxAP);
        }

        /// <summary>새 주차 개시 시 기본 최대 AP로 재충전하고 변경 이벤트를 발행합니다.</summary>
        public void RefillAP()
        {
            CurrentAP = BaseMaxAP;
            OnAPChanged?.Invoke(CurrentAP, BaseMaxAP);
        }
        #endregion
    }
}