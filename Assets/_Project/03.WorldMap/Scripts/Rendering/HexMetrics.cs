using System.Runtime.CompilerServices;
using UnityEngine;
using Project.Core.HexGrid;

namespace Project.WorldMap
{
    public static class HexMetrics
    {
        #region Constants
        /// <summary>타일 중심에서 꼭짓점까지의 거리.</summary>
        public const float OuterRadius = 1f;

        /// <summary>타일 중심에서 변까지의 거리 (OuterRadius * sqrt(3) / 2).</summary>
        public const float InnerRadius = OuterRadius * 0.866025404f;

        private const float DoubleInnerRadius = InnerRadius * 2f;
        private const float OneAndHalfOuterRadius = OuterRadius * 1.5f;

        private const float InvDoubleInnerRadius = 1f / DoubleInnerRadius;
        private const float InvOneAndHalfOuterRadius = 1f / OneAndHalfOuterRadius;
        #endregion

        #region Public Methods
        /// <summary>
        /// (Pointy-Top 육각 타일 기준) 논리 좌표를 유니티 World Position으로 변환합니다.
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static Vector3 CoordinatesToPosition(HexCoordinates coords)
        {
            float x = (coords.Q + coords.R * 0.5f) * DoubleInnerRadius;
            float y = coords.R * OneAndHalfOuterRadius;

            return new Vector3(x, y, 0f);
        }

        /// <summary>
        /// (Pointy-Top 육각 타일 기준) 유니티 World Position을 가장 가까운 헥스 논리 좌표로 역변환합니다.
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static HexCoordinates PositionToCoordinates(Vector3 worldPosition)
        {
            float fr = worldPosition.y * InvOneAndHalfOuterRadius;
            float fq = (worldPosition.x * InvDoubleInnerRadius) - (fr * 0.5f);
            float fs = -fq - fr;

            int rq = Mathf.RoundToInt(fq);
            int rr = Mathf.RoundToInt(fr);
            int rs = Mathf.RoundToInt(fs);

            float qDiff = Mathf.Abs(rq - fq);
            float rDiff = Mathf.Abs(rr - fr);
            float sDiff = Mathf.Abs(rs - fs);

            // 반올림 오차가 가장 큰 축을 나머지 두 축의 합으로 재계산해 Q + R + S = 0 보장
            if (qDiff > rDiff && qDiff > sDiff)
            {
                rq = -rr - rs;
            }
            else if (rDiff > sDiff)
            {
                rr = -rq - rs;
            }

            return new HexCoordinates(rq, rr);
        }
        #endregion
    }
}