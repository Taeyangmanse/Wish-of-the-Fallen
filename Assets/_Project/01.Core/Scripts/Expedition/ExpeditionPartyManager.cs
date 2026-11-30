using System;
using System.Collections.Generic;
using Project.Core.HexGrid;
using Project.Core.TurnSystem;

namespace Project.Core.Expedition
{
    /// <summary>
    /// 다중 원정대 파티(최대 3개)의 목록, 선택 상태, 이동 확정 로직을 총괄하는 도메인 매니저입니다.
    /// </summary>
    public sealed class ExpeditionPartyManager
    {
        #region Constants
        /// <summary>동시에 운용 가능한 최대 원정대 파티 수.</summary>
        public const int MaxPartyCount = 3;

        private const int HexNeighborCount = 6;
        #endregion

        #region Fields
        private readonly List<ExpeditionParty> _parties = new(MaxPartyCount);
        #endregion

        #region Properties
        /// <summary>현재 등록된 모든 원정대 파티의 읽기 전용 목록.</summary>
        public IReadOnlyList<ExpeditionParty> Parties => _parties;

        /// <summary>현재 플레이어가 조작 대상으로 선택한 활성 원정대 파티.</summary>
        public ExpeditionParty ActiveParty { get; private set; }
        #endregion

        #region Events
        /// <summary>원정대 이동이 확정되었을 때 (파티 ID, 출발 좌표, 도착 좌표)를 발행합니다.</summary>
        public event Action<int, HexCoordinates, HexCoordinates> OnPartyMoved;

        /// <summary>활성 선택 파티가 변경되었을 때 새 활성 파티를 발행합니다.</summary>
        public event Action<ExpeditionParty> OnActivePartyChanged;
        #endregion

        #region Public Methods
        /// <summary>
        /// 새 원정대 파티를 등록합니다. 첫 등록 파티는 자동으로 활성 파티로 선택됩니다.
        /// </summary>
        public bool TryRegisterParty(ExpeditionParty party)
        {
            if (party == null) throw new ArgumentNullException(nameof(party));
            if (_parties.Count >= MaxPartyCount) return false;
            if (TryGetParty(party.PartyId, out _)) return false;

            _parties.Add(party);

            if (ActiveParty == null)
            {
                ActiveParty = party;
                OnActivePartyChanged?.Invoke(ActiveParty);
            }

            return true;
        }

        /// <summary>
        /// 파티 ID로 등록된 원정대를 조회합니다.
        /// </summary>
        public bool TryGetParty(int partyId, out ExpeditionParty party)
        {
            int count = _parties.Count;
            for (int i = 0; i < count; i++)
            {
                if (_parties[i].PartyId == partyId)
                {
                    party = _parties[i];
                    return true;
                }
            }

            party = null;
            return false;
        }

        /// <summary>
        /// 지정 ID의 원정대 파티를 목록에서 제거합니다. 활성 파티가 제거되면 남은 첫 파티로 자동 전환됩니다.
        /// </summary>
        public bool TryRemoveParty(int partyId)
        {
            int count = _parties.Count;
            for (int i = 0; i < count; i++)
            {
                if (_parties[i].PartyId != partyId) continue;

                ExpeditionParty removedParty = _parties[i];
                _parties.RemoveAt(i);

                if (ActiveParty == removedParty)
                {
                    ActiveParty = _parties.Count > 0 ? _parties[0] : null;
                    OnActivePartyChanged?.Invoke(ActiveParty);
                }

                return true;
            }

            return false;
        }

        /// <summary>
        /// 지정 ID의 원정대를 현재 조작 대상(활성 파티)으로 전환합니다.
        /// </summary>
        public bool SelectParty(int partyId)
        {
            if (!TryGetParty(partyId, out var targetParty)) return false;
            if (ActiveParty == targetParty) return true;

            ActiveParty = targetParty;
            OnActivePartyChanged?.Invoke(ActiveParty);
            return true;
        }

        /// <summary>
        /// 원정대의 이동 결과를 도메인 상태에 확정 반영합니다. (위치 갱신, AP 차감, 시야 개방, 뷰 일괄 통지)
        /// </summary>
        public bool CommitPartyMove(
            int partyId,
            HexCoordinates targetCoords,
            int consumedAP,
            HexGridModel gridModel,
            WorldTurnState turnState)
        {
            if (gridModel == null) throw new ArgumentNullException(nameof(gridModel));
            if (turnState == null) throw new ArgumentNullException(nameof(turnState));
            if (!TryGetParty(partyId, out var party)) return false;

            HexCoordinates previousCoords = party.Position;

            // 1. 도메인 위치 갱신 및 AP 차감
            party.SetPosition(targetCoords);
            turnState.ConsumeAP(consumedAP);

            // 2. 도착 타일 및 주변 1칸 시야 개방
            gridModel.SetExplored(targetCoords, true);
            for (int i = 0; i < HexNeighborCount; i++)
            {
                gridModel.SetExplored(targetCoords.GetNeighbor(i), true);
            }

            // 3. 변경 타일 일괄 통지 및 이동 완료 이벤트 발행
            gridModel.FlushDirtyTiles();
            OnPartyMoved?.Invoke(partyId, previousCoords, targetCoords);
            return true;
        }
        #endregion
    }
}