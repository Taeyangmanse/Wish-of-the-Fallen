using System;
using Project.Core.Common;
using Project.Core.HexGrid;

namespace Project.Core.Expedition
{
    /// <summary>
    /// 월드맵에서 활동하는 개별 원정대 파티(1군/2군/3군)의 도메인 상태를 보관하는 모델입니다.
    /// </summary>
    public sealed class ExpeditionParty
    {
        #region Constants
        public const int MaxMemberCount = 4;
        public const int DefaultSightRadius = 1;
        #endregion

        #region Properties
        /// <summary>파티 고유 식별자 (1: 제1원정대, 2: 제2원정대 등).</summary>
        public int PartyId { get; }

        /// <summary>파티 소속 진영.</summary>
        public Faction Faction { get; }

        /// <summary>현재 원정대가 위치한 헥스 타일 좌표.</summary>
        public HexCoordinates Position { get; private set; }

        /// <summary>현재 편성된 영웅 인원수 (최대 4인, 식량 유지비 계산 기준).</summary>
        public int MemberCount { get; private set; }

        /// <summary>보급 단절 시 자체 소비할 파티 휴대 식량 수량.</summary>
        public int CarriedRations { get; private set; }

        /// <summary>정찰 영웅·유물 등에 의한 미개척지 기습 확률 감소 보정치(%).</summary>
        public int AmbushChanceReduction { get; private set; }

        /// <summary>원정대 이동 및 주둔 시 개방되는 기본 시야 반경 (기본 1칸).</summary>
        public int SightRadius { get; private set; }
        #endregion

        #region Constructors
        public ExpeditionParty(
            int partyId,
            Faction faction,
            HexCoordinates initialPosition,
            int memberCount = MaxMemberCount,
            int initialRations = 0,
            int ambushChanceReduction = 0,
            int sightRadius = DefaultSightRadius)
        {
            if (partyId <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(partyId));
            }

            if (memberCount < 0 || memberCount > MaxMemberCount)
            {
                throw new ArgumentOutOfRangeException(nameof(memberCount));
            }

            PartyId = partyId;
            Faction = faction;
            Position = initialPosition;
            MemberCount = memberCount;
            CarriedRations = Math.Max(0, initialRations);
            AmbushChanceReduction = Math.Clamp(ambushChanceReduction, 0, 100);
            SightRadius = Math.Max(1, sightRadius);
        }
        #endregion

        #region Internal Methods
        internal void SetPosition(HexCoordinates newPosition)
        {
            Position = newPosition;
        }
        #endregion
    }
}