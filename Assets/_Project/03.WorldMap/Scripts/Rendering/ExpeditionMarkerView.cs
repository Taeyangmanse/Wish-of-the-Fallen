using UnityEngine;

namespace Project.WorldMap
{
    /// <summary>
    /// 월드맵 위에서 원정대 파티의 현재 위치와 이동을 시각화하는 마커 뷰입니다.
    /// </summary>
    public sealed class ExpeditionMarkerView : MonoBehaviour
    {
        #region Constants
        private const float ArrivalSqrThreshold = 0.0001f;
        #endregion

        #region Inspector Settings
        [Header("Movement Settings")]
        [Tooltip("원정대 마커의 초당 이동 속도 (단위: Unity Unit/sec)")]
        [Min(0.5f)]
        [SerializeField] private float _moveSpeed = 8f;
        #endregion

        #region Public Methods
        /// <summary>
        /// 마커를 지정된 월드 좌표로 즉시 배치합니다.
        /// </summary>
        public void SnapTo(Vector3 worldPosition)
        {
            transform.position = worldPosition;
        }

        /// <summary>
        /// 목표 좌표를 향해 한 프레임 전진합니다. 도착 시 true를 반환합니다.
        /// </summary>
        public bool StepTowards(Vector3 targetPosition, float deltaTime)
        {
            Vector3 nextPos = Vector3.MoveTowards(transform.position, targetPosition, _moveSpeed * deltaTime);
            transform.position = nextPos;

            if ((targetPosition - nextPos).sqrMagnitude <= ArrivalSqrThreshold)
            {
                transform.position = targetPosition;
                return true;
            }

            return false;
        }
        #endregion
    }
}