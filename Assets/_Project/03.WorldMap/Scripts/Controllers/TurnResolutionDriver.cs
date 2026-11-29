using System;
using System.Collections;
using UnityEngine;
using Project.Core.TurnSystem;

namespace Project.WorldMap
{
    /// <summary>
    /// 01.Core의 TurnResolutionManager를 단계별로 구동하고,
    /// 연출 대기 및 전투 인터럽트 재개를 제어하는 프레젠테이션 드라이버입니다.
    /// </summary>
    public sealed class TurnResolutionDriver : MonoBehaviour
    {
        #region Inspector Settings
        [Header("Resolution Timing")]
        [Tooltip("결산 각 단계(1~6단계) 완료 후 다음 단계로 넘어가기 전 연출 대기 시간(초)")]
        [Min(0f)]
        [SerializeField] private float _phaseDelaySeconds = 0.25f;
        #endregion

        #region Runtime State
        private TurnResolutionManager _turnManager;
        private WaitForSeconds _phaseDelay;
        private Coroutine _resolutionCoroutine;

        private bool _isResolving;
        private bool _isWaitingForCombat;
        #endregion

        #region Properties
        /// <summary>현재 주차 결산 파이프라인이 진행 중인지 여부.</summary>
        public bool IsResolving => _isResolving;

        /// <summary>5단계 적 충돌로 인해 전투 종료를 대기 중인지 여부.</summary>
        public bool IsWaitingForCombat => _isWaitingForCombat;
        #endregion

        #region Events
        /// <summary>결산 파이프라인 진행 상태(true: 시작, false: 종료)가 변경될 때 발행됩니다.</summary>
        public event Action<bool> OnResolutionStateChanged;

        /// <summary>각 결산 단계가 실행된 직후 UI·연출 갱신용으로 발행됩니다.</summary>
        public event Action<PhaseExecutionResult> OnPhaseExecuted;

        /// <summary>5단계에서 적과 충돌해 4v4 전투 전환이 필요할 때 발행됩니다.</summary>
        public event Action<PhaseExecutionResult> OnCombatInterruptRequested;
        #endregion

        #region Unity Lifecycle
        private void Awake()
        {
            _phaseDelay = new WaitForSeconds(_phaseDelaySeconds);
        }

        private void OnDisable()
        {
            // 전투 대기(_isWaitingForCombat) 중 비활성화된 경우는 정상 흐름이므로 유지하고,
            // 코루틴이 실행 도중 강제 중단된 경우에만 상태를 해제합니다.
            if (_resolutionCoroutine != null)
            {
                StopActiveCoroutine();
                SetResolving(false);
            }
        }

        private void OnDestroy()
        {
            StopActiveCoroutine();
            UnbindEvents();
        }

#if UNITY_EDITOR
        private void OnValidate()
        {
            if (Application.isPlaying)
            {
                _phaseDelay = new WaitForSeconds(_phaseDelaySeconds);
            }
        }
#endif
        #endregion

        #region Public Methods
        /// <summary>
        /// Bootstrap에서 생성한 TurnResolutionManager를 주입합니다.
        /// </summary>
        public void Initialize(TurnResolutionManager turnManager)
        {
            StopActiveCoroutine();
            SetResolving(false);
            _isWaitingForCombat = false;

            UnbindEvents();
            _turnManager = turnManager ?? throw new ArgumentNullException(nameof(turnManager));

            _turnManager.OnNewWeekStarted += HandleNewWeekStarted;
            _turnManager.OnTimeLimitGameOver += HandleTimeLimitGameOver;
        }

        /// <summary>
        /// UI [주차 종료] 버튼의 OnClick에 직접 연결하거나 테스트용 컨텍스트 메뉴로 호출합니다.
        /// </summary>
        [ContextMenu("Test: Request End Week")]
        public void RequestEndWeek()
        {
            if (_turnManager == null || _isResolving || _isWaitingForCombat)
            {
                return;
            }

            if (!_turnManager.BeginWeekResolution())
            {
                return;
            }

            SetResolving(true);
            _resolutionCoroutine = StartCoroutine(ExecutePipelineRoutine());
        }

        /// <summary>
        /// 5단계 인터럽트로 진입한 전투가 종료되었을 때 외부(전투 매니저)에서 호출하여
        /// 남은 6단계 결산을 재개합니다.
        /// </summary>
        public void NotifyCombatCompleted()
        {
            if (!_isWaitingForCombat || _turnManager == null)
            {
                return;
            }

            _isWaitingForCombat = false;
            _resolutionCoroutine = StartCoroutine(ExecutePipelineRoutine());
        }
        #endregion

        #region Private Methods
        private IEnumerator ExecutePipelineRoutine()
        {
            while (_turnManager.CurrentPhase != TurnPhase.PlayerAction &&
                   _turnManager.CurrentPhase != TurnPhase.GameOver_TimeLimit)
            {
                PhaseExecutionResult result = _turnManager.StepNextPhase();
                OnPhaseExecuted?.Invoke(result);

                // TODO: 추후 단계별 수송대 이동·경고 팝업 등 연출 큐(Command Queue) 완료 대기로 교체
                if (_phaseDelaySeconds > 0f)
                {
                    yield return _phaseDelay;
                }

                // 5단계 전투 인터럽트 발생 시 파이프라인 일시 정지
                if (result.RequiresCombatInterrupt)
                {
                    _isWaitingForCombat = true;
                    _resolutionCoroutine = null;
                    OnCombatInterruptRequested?.Invoke(result);
                    yield break;
                }
            }

            _resolutionCoroutine = null;
            SetResolving(false);
        }

        private void HandleNewWeekStarted(int newWeek)
        {
            Debug.Log($"[TurnDriver] {newWeek}주차 개시 / 잔여 AP: {_turnManager.State.CurrentAP}");
        }

        private void HandleTimeLimitGameOver()
        {
            Debug.LogWarning("[TurnDriver] 208주차 초과 - 제126번째 소원 성취식 발동 (게임오버)");
        }

        private void UnbindEvents()
        {
            if (_turnManager == null) return;

            _turnManager.OnNewWeekStarted -= HandleNewWeekStarted;
            _turnManager.OnTimeLimitGameOver -= HandleTimeLimitGameOver;
        }

        private void StopActiveCoroutine()
        {
            if (_resolutionCoroutine != null)
            {
                StopCoroutine(_resolutionCoroutine);
                _resolutionCoroutine = null;
            }
        }

        private void SetResolving(bool isResolving)
        {
            if (_isResolving == isResolving) return;

            _isResolving = isResolving;
            OnResolutionStateChanged?.Invoke(_isResolving);
        }
        #endregion
    }
}