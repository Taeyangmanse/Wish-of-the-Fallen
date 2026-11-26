using System;

namespace Project.Core.TurnSystem
{
    public sealed class TurnResolutionManager
    {
        private readonly WorldTurnState _state;
        // Enum 값(0~7)을 인덱스로 직접 참조 (Dictionary 룩업 및 GC 완전 배제)
        private readonly ITurnPhaseHandler[] _handlers = new ITurnPhaseHandler[8];

        public TurnPhase CurrentPhase { get; private set; } = TurnPhase.PlayerAction;
        public WorldTurnState State => _state;

        public event Action<PhaseExecutionResult> OnPhaseCompleted;
        public event Action<int> OnNewWeekStarted;
        public event Action OnTimeLimitGameOver;

        public TurnResolutionManager(WorldTurnState state)
        {
            _state = state ?? throw new ArgumentNullException(nameof(state));
        }

        public void RegisterHandler(ITurnPhaseHandler handler)
        {
            if (handler == null) throw new ArgumentNullException(nameof(handler));
            _handlers[(int)handler.TargetPhase] = handler;
        }

        /// <summary>
        /// 플레이어가 [주차 종료] 버튼을 눌렀을 때 호출
        /// </summary>
        public bool BeginWeekResolution()
        {
            if (CurrentPhase != TurnPhase.PlayerAction)
                return false;

            CurrentPhase = TurnPhase.Step1_LogisticsHazard;
            return true;
        }

        /// <summary>
        /// 현재 단계를 1회 실행하고 다음 상태로 전이합니다.
        /// View 계층에서 연출이 끝날 때마다 호출합니다.
        /// </summary>
        public PhaseExecutionResult StepNextPhase()
        {
            if (CurrentPhase == TurnPhase.PlayerAction || CurrentPhase == TurnPhase.GameOver_TimeLimit)
            {
                return new PhaseExecutionResult(CurrentPhase);
            }

            TurnPhase phaseToRun = CurrentPhase;
            var handler = _handlers[(int)phaseToRun];

            // 등록된 핸들러가 있으면 실행, 미구현 단계는 기본 결과 반환
            PhaseExecutionResult result = handler != null
                ? handler.Execute(_state)
                : new PhaseExecutionResult(phaseToRun);

            // 6단계(새 주차 개시) 기본 상태 갱신
            if (phaseToRun == TurnPhase.Step6_NewWeekDawn)
            {
                _state.CurrentWeek++;
                _state.CurrentAP = _state.BaseMaxAP;

                if (_state.IsTimeLimitExceeded)
                {
                    CurrentPhase = TurnPhase.GameOver_TimeLimit;
                    OnPhaseCompleted?.Invoke(result);
                    OnTimeLimitGameOver?.Invoke();
                    return result;
                }

                CurrentPhase = TurnPhase.PlayerAction;
                OnPhaseCompleted?.Invoke(result);
                OnNewWeekStarted?.Invoke(_state.CurrentWeek);
                return result;
            }

            // 다음 단계로 상태 전이 (전투 인터럽트 시 View가 전투 종료 후 다음 StepNextPhase를 호출)
            CurrentPhase = (TurnPhase)((byte)phaseToRun + 1);
            OnPhaseCompleted?.Invoke(result);
            return result;
        }
    }
}