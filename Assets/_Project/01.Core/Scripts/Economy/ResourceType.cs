namespace Project.Core.Economy
{
    /// <summary>
    /// 캠페인 전역에서 운용하는 4대 핵심 자원 종류입니다.
    /// </summary>
    public enum ResourceType : byte
    {
        /// <summary>영웅 고용, 시설 업그레이드, 장비 구매에 사용하는 기본 화폐.</summary>
        Gold = 0,

        /// <summary>주차 결산 3단계에서 필드 원정대 유지비로 소모되는 군량.</summary>
        Food = 1,

        /// <summary>마탑 연구 및 권능 강화에 사용하는 마력 자원.</summary>
        ArcaneEssence = 2,

        /// <summary>임시 베이스캠프를 전진 요새로 승급시킬 때 소모되는 핵심 촉매.</summary>
        LeylineWedge = 3
    }
}