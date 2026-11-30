using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Project.Core.Economy;
using Project.Core.TurnSystem;

namespace Project.WorldMap
{
    /// <summary>
    /// 현재 주차, 잔여 AP 표시 및 [주차 종료]/[캠프 설치] 버튼 입력을 제어하는 월드맵 HUD입니다.
    /// </summary>
    public sealed class WorldMapHudView : MonoBehaviour
    {
        #region Inspector Settings
        [Header("UI References")]
        [Tooltip("현재 주차와 최대 주차를 표시할 TextMeshProUGUI")]
        [SerializeField] private TMP_Text _weekText;

        [Tooltip("현재 잔여 AP와 최대 AP를 표시할 TextMeshProUGUI")]
        [SerializeField] private TMP_Text _apText;

        [Tooltip("주차 종료 파이프라인을 실행할 버튼")]
        [SerializeField] private Button _endWeekButton;

        [Tooltip("현재 원정대 위치에 임시 베이스캠프(2 AP)를 설치하는 버튼")]
        [SerializeField] private Button _buildCampButton;

        [Header("Resource UI References")]
        [Tooltip("보유 골드를 표시할 TextMeshProUGUI")]
        [SerializeField] private TMP_Text _goldText;

        [Tooltip("보유 식량을 표시할 TextMeshProUGUI")]
        [SerializeField] private TMP_Text _foodText;

        [Tooltip("보유 비전 정수를 표시할 TextMeshProUGUI")]
        [SerializeField] private TMP_Text _arcaneEssenceText;

        [Tooltip("보유 대지맥의 쐐기를 표시할 TextMeshProUGUI")]
        [SerializeField] private TMP_Text _leylineWedgeText;
        #endregion

        #region Runtime State
        private TurnResolutionManager _turnManager;
        private TurnResolutionDriver _turnDriver;
        private WorldMapView _worldMapView;
        private CampaignResourceWallet _resourceWallet;
        #endregion

        #region Unity Lifecycle
        private void OnDestroy()
        {
            UnbindEvents();
        }
        #endregion

        #region Public Methods
        /// <summary>
        /// Bootstrap에서 도메인 매니저, 드라이버, 맵 뷰, 자원 보관소를 주입받아 초기 UI를 동기화합니다.
        /// </summary>
        public void Initialize(
            TurnResolutionManager turnManager,
            TurnResolutionDriver turnDriver,
            WorldMapView worldMapView,
            CampaignResourceWallet resourceWallet)
        {
            UnbindEvents();

            _turnManager = turnManager;
            _turnDriver = turnDriver;
            _worldMapView = worldMapView;
            _resourceWallet = resourceWallet;

            BindEvents();
            RefreshAll();
        }
        #endregion

        #region Private Methods
        private void BindEvents()
        {
            if (_turnManager != null)
            {
                _turnManager.OnNewWeekStarted += HandleNewWeekStarted;
                _turnManager.OnTimeLimitGameOver += HandleTimeLimitGameOver;
                _turnManager.State.OnAPChanged += HandleAPChanged;
            }

            if (_turnDriver != null)
            {
                _turnDriver.OnResolutionStateChanged += HandleResolutionStateChanged;
                _turnDriver.OnPhaseExecuted += HandlePhaseExecuted;
                _turnDriver.OnCombatInterruptRequested += HandleCombatInterruptRequested;
            }

            if (_worldMapView != null)
            {
                _worldMapView.OnMovementStateChanged += HandleMovementStateChanged;
            }

            if (_endWeekButton != null)
            {
                _endWeekButton.onClick.AddListener(HandleEndWeekButtonClicked);
            }

            if (_buildCampButton != null)
            {
                _buildCampButton.onClick.AddListener(HandleBuildCampButtonClicked);
            }

            if (_resourceWallet != null)
            {
                _resourceWallet.OnResourceChanged += HandleResourceChanged;
            }
        }

        private void UnbindEvents()
        {
            if (_turnManager != null)
            {
                _turnManager.OnNewWeekStarted -= HandleNewWeekStarted;
                _turnManager.OnTimeLimitGameOver -= HandleTimeLimitGameOver;
                _turnManager.State.OnAPChanged -= HandleAPChanged;
            }

            if (_turnDriver != null)
            {
                _turnDriver.OnResolutionStateChanged -= HandleResolutionStateChanged;
                _turnDriver.OnPhaseExecuted -= HandlePhaseExecuted;
                _turnDriver.OnCombatInterruptRequested -= HandleCombatInterruptRequested;
            }

            if (_worldMapView != null)
            {
                _worldMapView.OnMovementStateChanged -= HandleMovementStateChanged;
            }

            if (_endWeekButton != null)
            {
                _endWeekButton.onClick.RemoveListener(HandleEndWeekButtonClicked);
            }

            if (_buildCampButton != null)
            {
                _buildCampButton.onClick.RemoveListener(HandleBuildCampButtonClicked);
            }

            if (_resourceWallet != null)
            {
                _resourceWallet.OnResourceChanged -= HandleResourceChanged;
            }
        }

        private void RefreshAll()
        {
            if (_turnManager == null) return;

            WorldTurnState state = _turnManager.State;
            UpdateWeekDisplay(state.CurrentWeek, state.MaxWeeks);
            UpdateAPDisplay(state.CurrentAP, state.BaseMaxAP);
            UpdateActionButtonsState();

            if (_resourceWallet != null)
            {
                UpdateResourceDisplay(ResourceType.Gold, _resourceWallet.GetAmount(ResourceType.Gold));
                UpdateResourceDisplay(ResourceType.Food, _resourceWallet.GetAmount(ResourceType.Food));
                UpdateResourceDisplay(ResourceType.ArcaneEssence, _resourceWallet.GetAmount(ResourceType.ArcaneEssence));
                UpdateResourceDisplay(ResourceType.LeylineWedge, _resourceWallet.GetAmount(ResourceType.LeylineWedge));
            }
        }

        private void HandleEndWeekButtonClicked()
        {
            if (_turnDriver == null) return;
            if (_worldMapView != null && _worldMapView.IsMoving) return;

            _turnDriver.RequestEndWeek();
            UpdateActionButtonsState();
        }

        private void HandleNewWeekStarted(int newWeek)
        {
            UpdateWeekDisplay(newWeek, _turnManager.State.MaxWeeks);
            UpdateActionButtonsState();
        }

        private void HandleTimeLimitGameOver()
        {
            if (_weekText != null)
            {
                _weekText.SetText("GAME OVER");
            }

            UpdateActionButtonsState();
        }

        private void HandleAPChanged(int currentAP, int maxAP)
        {
            UpdateAPDisplay(currentAP, maxAP);
        }

        private void HandlePhaseExecuted(PhaseExecutionResult _)
        {
            UpdateActionButtonsState();
        }

        private void HandleCombatInterruptRequested(PhaseExecutionResult _)
        {
            UpdateActionButtonsState();
        }

        private void HandleMovementStateChanged(bool _)
        {
            UpdateActionButtonsState();
        }

        private void HandleResolutionStateChanged(bool _)
        {
            UpdateActionButtonsState();
        }

        private void HandleBuildCampButtonClicked()
        {
            if (_worldMapView == null || _worldMapView.IsMoving) return;

            _worldMapView.TryBuildCampAtCurrentPosition();
        }

        private void HandleResourceChanged(ResourceType type, int currentAmount, int _)
        {
            UpdateResourceDisplay(type, currentAmount);
        }

        private void UpdateWeekDisplay(int currentWeek, int maxWeeks)
        {
            if (_weekText == null) return;

            if (maxWeeks > 0)
            {
                _weekText.SetText("Week {0} / {1}", currentWeek, maxWeeks);
            }
            else
            {
                _weekText.SetText("Week {0}", currentWeek);
            }
        }

        private void UpdateAPDisplay(int currentAP, int maxAP)
        {
            if (_apText == null) return;

            _apText.SetText("AP {0} / {1}", currentAP, maxAP);
        }

        private void UpdateActionButtonsState()
        {
            if (_turnManager == null) return;

            bool isPlayerPhase = _turnManager.CurrentPhase == TurnPhase.PlayerAction;
            bool isDriverBusy = _turnDriver != null && (_turnDriver.IsResolving || _turnDriver.IsWaitingForCombat);
            bool isMoving = _worldMapView != null && _worldMapView.IsMoving;
            bool canAct = isPlayerPhase && !isDriverBusy && !isMoving;

            if (_endWeekButton != null)
            {
                _endWeekButton.interactable = canAct;
            }

            if (_buildCampButton != null)
            {
                _buildCampButton.interactable = canAct;
            }
        }

        private void UpdateResourceDisplay(ResourceType type, int amount)
        {
            switch (type)
            {
                case ResourceType.Gold:
                    if (_goldText != null) _goldText.SetText("Gold: {0}", amount);
                    break;
                case ResourceType.Food:
                    if (_foodText != null) _foodText.SetText("Food: {0}", amount);
                    break;
                case ResourceType.ArcaneEssence:
                    if (_arcaneEssenceText != null) _arcaneEssenceText.SetText("Essence: {0}", amount);
                    break;
                case ResourceType.LeylineWedge:
                    if (_leylineWedgeText != null) _leylineWedgeText.SetText("Wedge: {0}", amount);
                    break;
            }
        }
        #endregion
    }
}